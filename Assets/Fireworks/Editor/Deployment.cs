using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UdonSharpEditor;
using Object=UnityEngine.Object;

namespace Hanabi
{
    internal static class Deployment
    {
        const string Generated="Assets/HanabiBaked";
        public static string Key(ShellPreset source)
        {
            // Empty stroke boundaries are legacy single lines. Keep their existing baked keys.
            string json=EditorJsonUtility.ToJson(source).Replace("\"strokeStarts\":[],","");
            if(source.branches.Length!=0)return Hash128.Compute("cascade1|"+json).ToString();
            json=json.Replace("\"branches\":[],","");
            bool styled=source.launch.custom || source.launch.tint;
            if(source.layers!=null)foreach(var layer in source.layers)
                if(layer!=null && layer.form.Active)styled=true;
            if(styled)return Hash128.Compute("patterns1|"+json.Replace("\"arrival\":[],","")).ToString();
            // Preserve the published Hibana material key for legacy presets.
            // Form and launch are serialized immediately before id and competition.
            string Omit(string text,string first,string next) {
                int pos=0;
                while((pos=text.IndexOf(first,pos,StringComparison.Ordinal))>=0) {
                    int end=text.IndexOf(next,pos+first.Length,StringComparison.Ordinal);
                    if(end<0)break;
                    text=text.Remove(pos,end-pos);
                }
                return text;
            }
            json=Omit(json,"\"launch\":","\"competition\":");
            json=Omit(json,"\"form\":","\"id\":");
            return Hash128.Compute("hibana6.0|"+json).ToString();
        }
        public static string PathFor(ShellPreset source) =>
            Generated+"/"+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source))+"_"+Key(source)+".mat";

        public static ShellPreset SourceFor(HanabiTrigger trigger)
        {
            if(!trigger || !trigger.firework)return null;
            string path=AssetDatabase.GetAssetPath(trigger.firework.sharedMaterial);
            if(!path.StartsWith(Generated+"/",StringComparison.Ordinal))return null;
            var id=Path.GetFileNameWithoutExtension(path).Split('_')[0];
            return id.Length==32?AssetDatabase.LoadAssetAtPath<ShellPreset>(AssetDatabase.GUIDToAssetPath(id)):null;
        }

        public static void Bake(ShellPreset source,HanabiTrigger trigger)
        {
            if(!trigger || !trigger.firework || !trigger.firework.GetComponent<MeshFilter>())
                throw new ArgumentException("请选择带有花火网格的触发器");
            if(!source || !EditorUtility.IsPersistent(source)) throw new ArgumentException("请先将预设另存为资产");
            using(var product=ShellBaker.Generate(source)) {
                var mat=Store(source,product,out var mesh);
                Bind(source,trigger,product,mat,mesh);
            }
        }

        internal static Material Store(ShellPreset source,ShellBaker.Product product,out Mesh mesh)
        {
            string path=PathFor(source);
            if(!AssetDatabase.IsValidFolder(Generated)) AssetDatabase.CreateFolder("Assets","HanabiBaked");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat) {
                string staging=AssetDatabase.GenerateUniqueAssetPath(Generated+"/Pending.mat");
                product.material.SetTexture("_Paths",null);
                product.BindLighting(false);
                AssetDatabase.CreateAsset(product.material,staging);
                try {
                    AssetDatabase.AddObjectToAsset(product.mesh,product.material);
                    AssetDatabase.AddObjectToAsset(product.paths,product.material);
                    if(product.show)AssetDatabase.AddObjectToAsset(product.show,product.material);
                    if(product.smoke)AssetDatabase.AddObjectToAsset(product.smoke,product.material);
                    product.BindLighting(true);
                    product.material.SetTexture("_Paths",product.paths);
                    EditorUtility.SetDirty(product.material);
                    AssetDatabase.SaveAssetIfDirty(product.material);
                    AssetDatabase.ImportAsset(staging,ImportAssetOptions.ForceSynchronousImport);
                    Check(staging);
                    var reason=AssetDatabase.MoveAsset(staging,path);
                    if(!string.IsNullOrEmpty(reason)) throw new IOException(reason);
                } catch {
                    if(AssetDatabase.GetAssetPath(product.material)==staging)AssetDatabase.DeleteAsset(staging);
                    throw;
                }
            }
            mesh=Check(path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }
        static void Bind(ShellPreset source,HanabiTrigger trigger,ShellBaker.Product product,Material mat,Mesh mesh)
        {
            var filter=trigger.firework.GetComponent<MeshFilter>();
            var udon=UdonSharpEditorUtility.GetBackingUdonBehaviour(trigger);
            if(!udon) throw new InvalidOperationException("缺少 Udon 程序");
            Undo.RecordObjects(new Object[]{trigger,filter,trigger.firework,udon},"烘焙花火");
            filter.sharedMesh=mesh;
            trigger.firework.sharedMaterial=mat;
            trigger.firework.enabled=false;
            trigger.duration=product.duration;
            trigger.ascent=source.ascent;
            trigger.flightCount=source.competition?Flight.Count(source):0;
            trigger.skyCurve=product.sky??Array.Empty<Color>();
            trigger.version=Convert.ToInt32(Key(source).Substring(0,7),16)+1;
            UdonSharpEditorUtility.CopyProxyToUdon(trigger);
            udon.InteractionText="花火 · Launch";
            udon.proximity=3;
            foreach(var obj in new Object[]{trigger,filter,trigger.firework,udon}){
                EditorUtility.SetDirty(obj);
                if(PrefabUtility.IsPartOfPrefabInstance(obj))PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            }
            EditorSceneManager.MarkSceneDirty(trigger.gameObject.scene);
        }
        static Mesh Check(string path)
        {
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mat || !mesh || mesh.vertexCount<4 || !(mat.GetTexture("_Paths") is Texture2D t) ||
               t.width!=Orbit.Width || t.height%Orbit.Height!=0 || t.format!=TextureFormat.RGHalf)
                throw new IOException("烘焙结果不完整，保留原引用 "+path);
            if(mat.shader.name=="Fireworks/Competition" &&
               (!(mat.GetTexture("_Show") is Texture2D) || (mat.GetFloat("_Haze")>0 &&
                  mat.GetVector("_Volume").y>0 && !(mat.GetTexture("_Cloud") is Texture3D))))
                throw new IOException("缺失燃烧或体积烟数据 "+path);
            return mesh;
        }

        public static HanabiTrigger Create(Vector3 pad,Vector3 origin)
        {
            var fire=new GameObject("花火发射点",typeof(MeshFilter),typeof(MeshRenderer));
            fire.transform.position=origin;
            var render=fire.GetComponent<MeshRenderer>();
            render.shadowCastingMode=ShadowCastingMode.Off;
            render.receiveShadows=false;
            render.enabled=false;
            var button=GameObject.CreatePrimitive(PrimitiveType.Cube);
            button.name="花火触发器";
            button.transform.position=pad;
            button.transform.localScale=new Vector3(.42f,.16f,.42f);
            button.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Examples.Folder+"/Markers.mat");
            var trigger=button.AddUdonSharpComponent<HanabiTrigger>();
            trigger.firework=render;
            Undo.RegisterCreatedObjectUndo(fire,"放置花火");
            Undo.RegisterCreatedObjectUndo(button,"放置按钮");
            return trigger;
        }
    }
}
