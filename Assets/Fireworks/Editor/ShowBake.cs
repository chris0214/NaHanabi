using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UdonSharpEditor;
using Object=UnityEngine.Object;

namespace Hanabi
{
    // Editing a cue only re-schedules shots. Rebuild a shell mesh only when its source changed.
    internal sealed class ShowModels : IDisposable
    {
        readonly Dictionary<ShellPreset,ShellBaker.Product> products=new Dictionary<ShellPreset,ShellBaker.Product>();
        readonly Dictionary<ShellPreset,string> keys=new Dictionary<ShellPreset,string>();
        public ShowPlan plan;
        public ShellBaker.Product this[ShellPreset p]=>products[p];
        public string Key(ShowScore score)
        {
            var text=new System.Text.StringBuilder("show1");
            foreach(var p in plan.slots)text.Append(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(p))).Append(keys[p]);
            foreach(var s in plan.shots)text.Append(JsonUtility.ToJson(new Timing{
                time=s.start,slot=s.slot,route=s.route,pad=s.pad,aim=s.aim}));
            return Hash128.Compute(text.Append(score.sky).ToString()).ToString();
        }
        [Serializable] struct Timing {public float time;public int slot,route;public Vector3 pad;public Vector4 aim;}
        public void Build(ShowScore score,bool refresh=false)
        {
            plan=null;
            var used=new HashSet<ShellPreset>();
            float Duration(ShellPreset shell) {
                if(used.Add(shell) && (refresh || !products.ContainsKey(shell))) {
                    string key=Deployment.Key(shell);
                    if(!keys.TryGetValue(shell,out var old) || key!=old) {
                        string issue=Authoring.Validate(shell);
                        if(issue!=null)throw new ArgumentException(shell.name+" · "+issue);
                        var product=ShellBaker.Generate(shell);
                        if(products.TryGetValue(shell,out var prior))prior.Dispose();
                        products[shell]=product;keys[shell]=key;
                    }
                }
                return products[shell].duration;
            }
            plan=ShowPlan.Make(score,Duration);
            foreach(var s in new List<ShellPreset>(products.Keys))if(!used.Contains(s)){
                products[s].Dispose();products.Remove(s);keys.Remove(s);
            }
        }
        public void Dispose(){foreach(var p in products.Values)p.Dispose();products.Clear();keys.Clear();plan=null;}
    }

    internal static class ShowBake
    {
        public static ShowScore Source(HanabiShowPlayer player)=>player?
            AssetDatabase.LoadAssetAtPath<ShowScore>(AssetDatabase.GUIDToAssetPath(player.scoreGuid)):null;

        static HanabiShowPlayer Create(Vector3 position) {
            var root=new GameObject("花火大会 · 播放按钮");
            Undo.RegisterCreatedObjectUndo(root,"放置演出按钮");
            root.transform.position=position;
            var marker=GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name="按钮外观";
            marker.transform.SetParent(root.transform,false);
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.transform.localScale=new Vector3(.54f,.17f,.42f);
            marker.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Examples.Folder+"/Markers.mat");
            root.AddComponent<BoxCollider>().size=marker.transform.localScale;
            return root.AddUdonSharpComponent<HanabiShowPlayer>();
        }

        public static HanabiShowPlayer Bake(ShowScore score,HanabiShowPlayer target,Vector3 button) {
            if(!score || !EditorUtility.IsPersistent(score) || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请先将节目单保存为工程资产，并退出播放模式。");
            if(target && (!target.gameObject.scene.IsValid() || PrefabUtility.IsPartOfPrefabInstance(target)))
                throw new InvalidOperationException("请选场景中的独立演出按钮。");
            using(var models=new ShowModels()) {
                models.Build(score,true);
                var plan=models.plan;
                if(plan.shots.Count==0)throw new ArgumentException("没有可播放片段。");
                var mats=new Dictionary<ShellPreset,Material>();
                var meshes=new Dictionary<ShellPreset,Mesh>();
                foreach(var s in plan.slots)if(!mats.ContainsKey(s)) {
                    if(!EditorUtility.IsPersistent(s))throw new ArgumentException("请先保存单发预设 "+s.name);
                    AssetDatabase.SaveAssetIfDirty(s);
                    mats[s]=Deployment.Store(s,models[s],out var mesh);
                    meshes[s]=mesh;
                }
                AssetDatabase.SaveAssetIfDirty(score);
                var key=models.Key(score);
                Undo.IncrementCurrentGroup();
                int undo=Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("烘焙花火大会");
                try {
                    if(!target)target=Create(button);
                    var udon=UdonSharpEditorUtility.GetBackingUdonBehaviour(target);
                    if(!udon)throw new InvalidOperationException("缺少演出 Udon 程序。");
                    Undo.RegisterCompleteObjectUndo(new Object[]{target,udon},"更新演出");
                    var old=target.pool;
                    int count=plan.shots.Count;
                    target.scoreGuid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(score));
                    target.duration=plan.duration;target.version=Convert.ToInt32(key.Substring(0,7),16)+1;
                    target.pool=new MeshRenderer[plan.slots.Count];
                    target.times=new float[count];target.ends=new float[count];target.slots=new int[count];
                    target.routes=new int[count];target.pads=new Vector3[count];target.aims=new Vector4[count];
                    target.sky=score.sky?plan.Light(s=>models[s].sky):Array.Empty<Color>();
                    var extent=new float[plan.slots.Count];
                    for(int n=0;n<count;n++) {
                        var shot=plan.shots[n];
                        target.times[n]=shot.start;target.ends[n]=shot.end;
                        target.slots[n]=shot.slot;target.routes[n]=shot.route;
                        target.pads[n]=shot.pad;target.aims[n]=shot.aim;
                        extent[shot.slot]=Mathf.Max(extent[shot.slot],shot.aim.magnitude);
                    }
                    for(int i=0;i<plan.slots.Count;i++){
                        var shell=plan.slots[i];
                        var go=new GameObject($"演出位 {i+1:00} · {shell.name}",typeof(MeshFilter),typeof(MeshRenderer));
                        Undo.RegisterCreatedObjectUndo(go,"分配演出位");
                        Undo.SetTransformParent(go.transform,target.transform,"挂接演出位");
                        go.transform.localPosition=Vector3.zero;
                        var mesh=meshes[shell];
                        // Shaders use translation only. Grow culling bounds in X/Z for angled rises.
                        float scale=1+extent[i]/Mathf.Max(1,mesh.bounds.extents.x);
                        go.transform.localScale=new Vector3(scale,1,scale);
                        go.GetComponent<MeshFilter>().sharedMesh=mesh;
                        var r=target.pool[i]=go.GetComponent<MeshRenderer>();
                        r.sharedMaterial=mats[shell];r.shadowCastingMode=ShadowCastingMode.Off;
                        r.receiveShadows=false;r.enabled=false;
                    }
                    UdonSharpEditorUtility.CopyProxyToUdon(target);
                    udon.InteractionText="花火大会 · Play";udon.proximity=3;
                    if(old!=null)foreach(var r in old)
                        if(r && r.transform.parent==target.transform && r.name.StartsWith("演出位 ",StringComparison.Ordinal))
                            Undo.DestroyObjectImmediate(r.gameObject);
                    EditorUtility.SetDirty(target);EditorUtility.SetDirty(udon);
                    EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
                    Undo.CollapseUndoOperations(undo);
                    return target;
                } catch {Undo.RevertAllDownToGroup(undo);throw;}
            }
        }
    }
}
