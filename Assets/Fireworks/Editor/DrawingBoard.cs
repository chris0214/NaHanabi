using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Hanabi
{
    public sealed partial class ShowWindow
    {
        // A drawing is transient until Apply. History snapshots share immutable polylines.
        sealed class Drawing
        {
            public HanabiWindow preview;
            public bool fresh,mirror,erase;
            public int layer;
            public string name,tip,autoName;
            public List<Vector2[]> lines=new List<Vector2[]>();
            public readonly List<Vector2> pen=new List<Vector2>();
            public readonly Stack<List<Vector2[]>> undo=new Stack<List<Vector2[]>>(),redo=new Stack<List<Vector2[]>>();
            public ShellPreset.Layer Flower=>preview.Draft.layers[layer];
            public const int Limit=64;
            public void Set(List<Vector2[]> next) {
                undo.Push(lines);redo.Clear();lines=next;RefreshDrawing();
            }
            public void Step(bool forward) {
                var stack=forward?redo:undo;if(stack.Count==0)return;
                (forward?undo:redo).Push(lines);lines=stack.Pop();RefreshDrawing();
            }
            public void RefreshDrawing() {
                tip=null;
                if(lines.Count==0){preview.PauseDraft();return;}
                var f=Flower.form;
                var points=new List<Vector2>();
                f.strokeStarts=new int[lines.Count-1];
                for(int i=0;i<lines.Count;i++) {
                    if(i>0)f.strokeStarts[i-1]=points.Count;
                    points.AddRange(lines[i]);
                }
                f.shape=ShellPreset.Shape.Sketch;f.closed=false;f.outline=points.ToArray();
                Flower.count=Mathf.Max(Flower.count,lines.Count*2);
                if(fresh) {
                    float length=0;
                    foreach(var path in lines)for(int i=1;i<path.Length;i++)length+=Vector2.Distance(path[i-1],path[i]);
                    Flower.count=Mathf.Clamp(Mathf.RoundToInt(19*length),Math.Max(40,lines.Count*2),600);
                }
                preview.SketchChanged(layer);
            }
            public void LoadOutline() {
                var f=Flower.form;
                if(f.shape!=ShellPreset.Shape.Sketch || f.outline==null)return;
                int start=0,n=f.strokeStarts?.Length??0;
                for(int i=0;i<=n;i++) {
                    int end=i<n?f.strokeStarts[i]:f.outline.Length;if(end<start+2 || end>f.outline.Length)break;
                    var line=new Vector2[end-start+(f.closed?1:0)];
                    Array.Copy(f.outline,start,line,0,end-start);
                    if(f.closed)line[line.Length-1]=line[0];
                    lines.Add(line);start=end;
                }
            }
            public void FinishStroke() {
                if(pen.Count<2){tip="按住鼠标左键拖动，才能画出一笔。";return;}
                if(lines.Count+(mirror?2:1)>Limit){tip="最多 64 笔，可以撤回或换一层继续画。";return;}
                var next=new List<Vector2[]>(lines);
                var line=pen.ToArray();
                for(int i=1;i<line.Length-1;i++)line[i]=(pen[i-1]+pen[i]*2+pen[i+1])*.25f;
                next.Add(line);
                if(mirror)next.Add(Array.ConvertAll(line,v=>new Vector2(-v.x,v.y)));
                Set(next);
            }
            public void Erase(Vector2 point,float threshold) {
                int chosen=-1;
                for(int i=0;i<lines.Count;i++) {
                    var path=lines[i];
                    for(int j=1;j<path.Length;j++){
                        var a=path[j-1];var v=path[j]-a;
                        float t=Mathf.Clamp01(Vector2.Dot(point-a,v)/Mathf.Max(v.sqrMagnitude,.000001f));
                        float distance=Vector2.Distance(point,a+v*t);
                        if(distance<=threshold){threshold=distance;chosen=i;}
                    }
                }
                if(chosen<0){tip="点击想擦掉的那条线。";return;}
                var next=new List<Vector2[]>(lines);next.RemoveAt(chosen);Set(next);
            }
            public void Center() {
                var lo=Vector2.positiveInfinity;var hi=Vector2.negativeInfinity;
                foreach(var path in lines)foreach(var v in path){lo=Vector2.Min(lo,v);hi=Vector2.Max(hi,v);}
                var mid=(hi+lo)*.5f;float scale=1.74f/Mathf.Max(.001f,hi.x-lo.x,hi.y-lo.y);
                Set(lines.ConvertAll(path=>Array.ConvertAll(path,v=>(v-mid)*scale)));
            }
            public static List<Vector2[]> Example(int style) {
                var paths=new List<Vector2[]>();
                void Curve(Func<float,Vector2> fn,int n=48) {
                    var line=new Vector2[n+1];for(int i=0;i<=n;i++)line[i]=fn(i/(float)n);
                    paths.Add(line);
                }
                Vector2 Ring(float angle)=>new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                if(style==0) {
                    // Cat ears, cheeks and chin form one continuous outline.
                    var face=new List<Vector2>{new Vector2(-.76f,.76f),new Vector2(-.25f,.48f),new Vector2(0,.51f),
                        new Vector2(.25f,.48f),new Vector2(.76f,.76f),new Vector2(.76f,.13f)};
                    for(int i=0;i<=48;i++){
                        var p=Ring(.42f-i*(Mathf.PI+.84f)/48);
                        face.Add(new Vector2(.83f*p.x,.59f*p.y-.11f));
                    }
                    face.Add(face[0]);paths.Add(face.ToArray());
                    for(int side=-1;side<=1;side+=2) {
                        Curve(t=>new Vector2(.35f*side+.12f*(t*2-1),.105f*Mathf.Sin(Mathf.PI*t)-.03f),14);
                        Curve(t=>new Vector2(side*.22f*t,-.22f-.10f*Mathf.Sin(Mathf.PI*t)),14);
                        for(int j=0;j<2;j++)paths.Add(new[]{new Vector2(.55f*side,-.18f-.12f*j),new Vector2(.96f*side,-.12f-.28f*j)});
                    }
                } else if(style==1) {
                    Curve(t=>.82f*Ring(1.35f+t*3.5831853f)+Vector2.left*.06f,68);
                    Curve(t=>new Vector2(.12f-.54f*Mathf.Sin(t*Mathf.PI),.8f*Mathf.Cos(t*Mathf.PI)));
                    Curve(t=>(Mathf.RoundToInt(t*10)%2==0?.38f:.17f)*Ring(Mathf.PI*(.5f+2*t))+new Vector2(.46f,.1f),10);
                } else {
                    Curve(t=>Ring(2*Mathf.PI*t)*.86f,96);
                    foreach(int side in new[]{-1,1})Curve(t=>new Vector2(.31f*side+.12f*(t*2-1),.10f+.16f*Mathf.Sin(Mathf.PI*t)),16);
                    Curve(t=>new Vector2(.47f*(t*2-1),-.16f-.28f*Mathf.Sin(Mathf.PI*t)));
                }
                return paths;
            }
        }

        Drawing board;
        Rect drawButton,paper,applyDrawing,cancelDrawing,catButton,undoDrawing,redoDrawing,mirrorDrawing,centerDrawing,eraseDrawing;
        void OpenBoard(bool fresh) {
            bench.PauseDraft();GUI.FocusControl(null);
            var p=CreateInstance<HanabiWindow>();p.embedded=true;p.hideFlags=HideFlags.HideAndDontSave;
            board=new Drawing{preview=p,fresh=fresh,layer=fresh?0:bench.CurrentLayer,name=fresh?"手绘烟花":pattern.name};
            board.autoName=board.name;
            p.PrepareDraft(fresh?ShowExample.Style(1):bench.Draft,-1);
            if(fresh) {
                var d=p.Draft;var l=board.Flower;
                d.layers=new[]{l};d.scatter=.0035f;d.haze=.22f;d.breakup=.02f;d.dust=5;
                l.form.gravity=.65f;l.radius=81;l.energy=1.42f;l.tail=.087f;l.glint=.17f;
                l.start=new Color(1,.80f,.42f);l.reveal=new Color(1,.58f,.16f);
                l.end=new Color(1,.28f,.08f);l.finale=new Color(1,.47f,.16f);
            } else board.LoadOutline();
            Repaint();
        }
        void CloseBoard() {
            if(board==null)return;
            if(board.preview){
                var draft=board.preview.Draft;DestroyImmediate(board.preview);
                if(draft && !EditorUtility.IsPersistent(draft))DestroyImmediate(draft);
            }
            board=null;
        }
        void AcceptDrawing() {
            string name=board.name.Trim().TrimEnd('.');
            if(name.Length==0 || name.Length>60 || name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars())>=0) {
                board.tip="换一个简短的名字，不要含斜杠等文件名符号。";return;
            }
            try {
                bench.PrepareDraft(board.preview.Draft,-1);
                PersistDraft(name);
                bench.SketchChanged(board.layer);
                styleMessage="已保存到「我的」。可以继续改色，或直接加入演出。";
                catalog=1;search="";libraryOffset=Vector2.zero;
            } catch(Exception ex){board.tip=ex.Message;return;}
            CloseBoard();GUI.FocusControl(null);Repaint();GUIUtility.ExitGUI();
        }
        void PadInput() {
            var e=Event.current;var b=board;
            int id=GUIUtility.GetControlID(FocusType.Passive,paper);
            Vector3 Pixel(Vector2 v)=>paper.center+new Vector2(v.x,-v.y)*(paper.width*.5f);
            if(e.type==EventType.Repaint){
                HanabiWindow.Grid(paper);
                foreach(var path in b.lines)HanabiWindow.Line(Array.ConvertAll(path,Pixel),Gold);
                if(b.pen.Count>0) {
                    HanabiWindow.Line(b.pen.ConvertAll(Pixel).ToArray(),Blue);
                    if(b.mirror)HanabiWindow.Line(b.pen.ConvertAll(v=>Pixel(new Vector2(-v.x,v.y))).ToArray(),Blue);
                } else if(b.lines.Count==0) {
                    Text(new Rect(paper.x,paper.center.y-42,paper.width,28),"按住鼠标左键，画出第一笔",Color.white,16,true,TextAnchor.MiddleCenter);
                    Text(new Rect(paper.x,paper.center.y+13,paper.width,24),"松开后继续画，或从上面选一个图案",Muted,12,false,TextAnchor.MiddleCenter);
                }
            }
            EditorGUIUtility.AddCursorRect(paper,b.erase?MouseCursor.ArrowMinus:MouseCursor.ArrowPlus);
            if(e.type==EventType.MouseDown && e.button==0 && paper.Contains(e.mousePosition)){
                if(b.erase){
                    var q=(e.mousePosition-paper.center)*(2/paper.width);
                    b.Erase(new Vector2(q.x,-q.y),22/paper.width);
                    if(b.lines.Count==0)b.erase=false;
                    e.Use();Repaint();return;
                }
                GUI.FocusControl(null);GUIUtility.hotControl=id;b.pen.Clear();
            }
            if(GUIUtility.hotControl==id){
                if(e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape){
                    GUIUtility.hotControl=0;b.pen.Clear();e.Use();Repaint();return;
                }
                if(e.type==EventType.MouseDown || e.type==EventType.MouseDrag || e.rawType==EventType.MouseUp){
                    var p=(e.mousePosition-paper.center)*(2/paper.width);
                    p=new Vector2(Mathf.Clamp(p.x,-1,1),Mathf.Clamp(-p.y,-1,1));
                    int n=b.pen.Count;
                    if(n==0 || Vector2.Distance(p,b.pen[n-1])>.012f) {
                        if(n==512){for(int j=1;j<256;j++)b.pen[j]=b.pen[j*2];b.pen.RemoveRange(256,256);}
                        b.pen.Add(p);
                    }
                    if(e.rawType==EventType.MouseUp){GUIUtility.hotControl=0;b.FinishStroke();b.pen.Clear();}
                    e.Use();Repaint();
                }
            }
            if(!EditorGUIUtility.editingTextField && e.type==EventType.KeyDown && e.control && (e.keyCode==KeyCode.Z || e.keyCode==KeyCode.Y)){
                b.Step(e.keyCode==KeyCode.Y || e.shift);e.Use();Repaint();
            }
        }
        void DrawBoard(float w,float h) {
            var b=board;
            EditorGUI.DrawRect(new Rect(0,0,w,h),Ink);
            float split=Mathf.Min(w*.53f,h-98);
            Text(new Rect(17,8,154,32),b.fresh?"自己画烟花":"画这一层的轮廓",Gold,17,true);
            Text(new Rect(182,9,w-194,30),b.fresh?"每一笔都会变成星点。右边看效果，完成后还能换颜色。":"仅更改 "+Authoring.LayerName(b.layer)+" 的轮廓，其余花层和升空路线保留。",Muted,12);
            var leftPane=new Rect(9,52,split-14,h-121);
            var rightPane=new Rect(split+4,52,w-split-13,h-121);
            EditorGUI.DrawRect(leftPane,PanelColor);EditorGUI.DrawRect(rightPane,PanelColor);
            float x=leftPane.x+10;
            Rect Next(float width){var r=new Rect(x,62,width,29);x+=width+5;return r;}
            Text(Next(66),"试试图案",Muted,12);
            string[] templates={"猫咪","星月","笑脸"};
            for(int i=0;i<3;i++) {
                var r=Next(62);if(i==0)catButton=r;
                if(Button(r,templates[i])){
                    b.Set(Drawing.Example(i));b.erase=false;
                    if(b.fresh && b.name==b.autoName)b.autoName=b.name=templates[i];
                }
            }
            mirrorDrawing=new Rect(leftPane.xMax-112,62,102,29);
            if(Button(mirrorDrawing,b.mirror?"左右对称  开":"左右对称  关",false,b.mirror))b.mirror=!b.mirror;
            float side=Mathf.Min(leftPane.width-20,leftPane.height-97);
            paper=new Rect(leftPane.center.x-side*.5f,leftPane.center.y-side*.5f,side,side);
            PadInput();
            float cell=(leftPane.width-40)/5;
            Rect Tool(int i)=>new Rect(leftPane.x+10+(cell+5)*i,leftPane.yMax-39,cell,29);
            undoDrawing=Tool(0);redoDrawing=Tool(1);eraseDrawing=Tool(2);centerDrawing=Tool(3);
            using(new EditorGUI.DisabledScope(b.undo.Count==0))if(Button(undoDrawing,"撤回"))b.Step(false);
            using(new EditorGUI.DisabledScope(b.redo.Count==0))if(Button(redoDrawing,"恢复"))b.Step(true);
            using(new EditorGUI.DisabledScope(b.lines.Count==0)){
                if(Button(eraseDrawing,b.erase?"回到画笔":"擦掉一笔",false,b.erase)){b.erase=!b.erase;b.tip=null;}
                if(Button(centerDrawing,"居中放大"))b.Center();
                if(Button(Tool(4),"清空画板"))b.Set(new List<Vector2[]>());
            }
            if(b.lines.Count==0)b.erase=false;
            var stage=new Rect(rightPane.x+12,rightPane.y+12,rightPane.width-24,rightPane.height-24);
            if(b.lines.Count>0)b.preview.StudioPreview(stage);
            else Text(stage,"画完一笔，这里就能试放",Muted,15,false,TextAnchor.MiddleCenter);
            var nameBox=new Rect(91,h-48,Mathf.Min(205,w*.19f),25);
            Text(new Rect(17,h-49,76,26),"样式名字",Muted,12);b.name=EditorGUI.TextField(nameBox,b.name);
            string status=b.tip??b.preview.Problem??(b.erase?"点击一笔擦除，点「回到画笔」继续画。":b.lines.Count==0?"完成后另存一款新烟花":b.preview.Updating?"正在更新预览…":b.lines.Count+" 笔    /    "+b.Flower.count+" 颗星    ·    保存为独立样式");
            Text(new Rect(nameBox.xMax+12,h-60,w-nameBox.xMax-288,53),status,b.tip!=null || b.preview.Problem!=null?Gold:Muted,12);
            cancelDrawing=new Rect(w-266,h-52,94,35);applyDrawing=new Rect(w-163,h-52,150,35);
            if(Button(cancelDrawing,"取消返回")){CloseBoard();GUIUtility.ExitGUI();}
            using(new EditorGUI.DisabledScope(b.lines.Count==0 || b.preview.Updating || b.preview.Problem!=null))
                if(Button(applyDrawing,"保存并使用图案   ›",true))AcceptDrawing();
        }
    }
}
