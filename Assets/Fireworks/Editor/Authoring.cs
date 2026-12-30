using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Hanabi
{
    internal static class Authoring
    {
        public static string LayerName(int i)=>i==0?"外轮":"内芯 "+i;

        public static bool IsSample(string path)
        {
            if(string.IsNullOrEmpty(path))return false;
            if(path==Examples.Cascade || path=="Assets/HanabiDesigns/千轮接力.asset")return true;
            if(path.StartsWith(StyleBook.Folder+"/",StringComparison.Ordinal))
                for(int i=1;i<StyleBook.Names.Length;i++)if(path==StyleBook.Path(i))return true;
            if(Path.GetDirectoryName(path)?.Replace('\\','/')!=Examples.Folder)return false;
            switch(Path.GetFileNameWithoutExtension(path)) {
                case "Hibana": case "Kasumi": case "ShinSolo": case "Shin": case "Kogane": case "Kiku":
                    return true;
                default:return false;
            }
        }

        public static ShellPreset Copy(ShellPreset source,string path)
        {
            if(string.IsNullOrEmpty(path))return null;
            if(!path.StartsWith("Assets/",StringComparison.Ordinal) || File.Exists(path) ||
                AssetDatabase.LoadMainAssetAtPath(path))
                throw new IOException("请选择 Assets 下的新文件名，已有文件会保留。");
            var copy=Object.Instantiate(source);
            try {
                copy.name=Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(copy,path);
                if(!EditorUtility.IsPersistent(copy))throw new IOException("无法写入 "+path);
                return copy;
            } finally {
                if(!EditorUtility.IsPersistent(copy))Object.DestroyImmediate(copy);
            }
        }

        public static ShellPreset StartDesign(ShellPreset template)
        {
            const string dir="Assets/HanabiDesigns";
            if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder("Assets","HanabiDesigns");
            return Copy(template,AssetDatabase.GenerateUniqueAssetPath(dir+"/"+template.name+" 副本.asset"));
        }

        // Apply once so duplicating a layer and fixing its id share one Undo.
        public static int Duplicate(SerializedProperty layers,int index)
        {
            if(layers.arraySize>=8)return index;
            var ids=new HashSet<int>();
            for(int i=0;i<layers.arraySize;i++)
                ids.Add(layers.GetArrayElementAtIndex(i).FindPropertyRelative("id").intValue);
            int id=1;
            while(ids.Contains(id))id++;
            layers.InsertArrayElementAtIndex(index);
            layers.MoveArrayElement(index,index+1);
            layers.GetArrayElementAtIndex(index+1).FindPropertyRelative("id").intValue=id;
            return index+1;
        }

        public static string Validate(ShellPreset p)
        {
            if(!p || p.layers==null || p.layers.Length<1 || p.layers.Length>8)
                return "花层数量应为 1 至 8 层。";
            if(p.wind.magnitude>20)return "升空与风 · 合成风速不能超过 20 米/秒。";
            if(p.competition && p.shear.magnitude>6)return "升空与风 · 风切变合量不能超过 6。";
            var ids=new HashSet<int>();
            for(int i=0;i<p.layers.Length;i++) {
                var layer=p.layers[i];
                if(layer==null)return LayerName(i)+" 缺少数据。";
                if(!ids.Add(layer.id))return LayerName(i)+" · 编号重复，请展开高级参数修改。";
                if(p.competition && !(layer.change<layer.second && layer.second<layer.third && layer.third<=1))
                    return LayerName(i)+" · 换色进度应依次增加，收尾不超过 1。";
            }
            var issue=Patterns.Error(p);
            if(issue!=null)return issue;
            try {Cascade.Plan(p);}
            catch(System.ArgumentException ex){return ex.Message;}
            return null;
        }
    }

    // Filter only a transient preview mesh. Keep the full motion pages, lighting,
    // wind, duration and all shared geometry, including the rising shell.
    internal sealed class PreviewLayers
    {
        readonly Mesh mesh;
        readonly bool competition;
        int[] all;
        readonly List<Vector4> type=new List<Vector4>(),dir=new List<Vector4>();
        readonly List<int> visible=new List<int>();
        int showing=-1;
        public PreviewLayers(Mesh mesh,bool competition) { this.mesh=mesh;this.competition=competition; }
        public void Show(int layer)
        {
            if(layer==showing)return;
            if(all==null) {
                all=mesh.triangles;
                mesh.GetUVs(0,type);
                mesh.GetUVs(1,dir);
            }
            if(layer<0)mesh.SetTriangles(all,0,false);
            else {
                visible.Clear();
                for(int t=0;t<all.Length;t+=3) {
                    int v=all[t];
                    float k=type[v].z;
                    bool belongs=k<3 || k==8 || (!competition && k==5);
                    if(k==9 || belongs && dir[v].w!=layer)continue;
                    visible.Add(v);visible.Add(all[t+1]);visible.Add(all[t+2]);
                }
                mesh.SetTriangles(visible,0,false);
            }
            showing=layer;
        }
    }
}
