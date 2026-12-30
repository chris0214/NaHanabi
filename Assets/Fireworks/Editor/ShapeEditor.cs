using System;
using UnityEngine;
using UnityEditor;
using Shape=Hanabi.ShellPreset.Shape;

namespace Hanabi
{
    public sealed partial class HanabiWindow
    {
        bool gallery,depthView;
        int node;
        Vector2 libraryScroll;
        Texture2D[] thumbs;
        static readonly Color Amber=new Color(1,.73f,.38f);
        static readonly Color Aqua=new Color(.33f,.87f,.89f);
        Rect graph;
        readonly System.Collections.Generic.List<Vector2> stroke=new System.Collections.Generic.List<Vector2>(512);
        void Gallery()
        {
            GUILayout.Space(7);
            EditorGUILayout.LabelField("  花型图鉴     /     选择一发预览，再点「用此样例新建」开始修改",EditorStyles.boldLabel);
            GUILayout.Space(5);
            if(thumbs==null) {
                thumbs=new Texture2D[StyleBook.Names.Length];
                for(int j=0;j<thumbs.Length;j++)thumbs[j]=AssetDatabase.LoadAssetAtPath<Texture2D>(StyleBook.Thumb(j));
            }
            int columns=position.width<800?3:5;
            float size=Mathf.Floor(Mathf.Min((position.width-34)/columns,Mathf.Max(138,(position.height-64)/3-31)));
            using(var view=new EditorGUILayout.ScrollViewScope(libraryScroll)) {
                libraryScroll=view.scrollPosition;
                for(int first=0;first<thumbs.Length;first+=columns){
                    using(new EditorGUILayout.HorizontalScope()){
                        GUILayout.FlexibleSpace();
                        for(int j=first;j<Math.Min(thumbs.Length,first+columns);j++){
                            Rect rect=GUILayoutUtility.GetRect(size,size+27);
                            if(GUI.Button(rect,GUIContent.none,GUIStyle.none)){
                                var item=AssetDatabase.LoadAssetAtPath<ShellPreset>(StyleBook.Path(j));
                                if(item) {
                                    Load(item);time=item.ascent+StyleBook.Times[j];tab=0;angle=0;
                                    GUIUtility.ExitGUI();
                                }
                                ShowNotification(new GUIContent("找不到样例 "+StyleBook.Path(j)));
                            }
                            if(Event.current.type!=EventType.Repaint)continue;
                            var pic=new Rect(rect.x+3,rect.y+3,size-6,size-6);
                            bool over=rect.Contains(Event.current.mousePosition);
                            EditorGUI.DrawRect(new Rect(rect.x+2,rect.y+2,size-4,size+22),over?new Color(.37f,.25f,.15f):new Color(.06f,.08f,.115f));
                            if(thumbs[j])GUI.DrawTexture(pic,thumbs[j]);
                            var font=new GUIStyle(EditorStyles.whiteLabel){alignment=TextAnchor.MiddleCenter};
                            GUI.Label(new Rect(rect.x,pic.yMax,size,24),StyleBook.Names[j],font);
                        }
                        GUILayout.FlexibleSpace();
                    }
                }
            }
        }

        void ShapeEditor()
        {
            if(!source.competition) {EditorGUILayout.HelpBox("在整体页打开竞技菊即可使用造型。",MessageType.Info);return;}
            if(Count<1)return;
            var names=new string[Count];
            for(int i=0;i<Count;i++)names[i]=Authoring.LayerName(i)+"  ·  "+Patterns.Names[(int)source.layers[i].form.shape];
            using(new EditorGUILayout.HorizontalScope()){
                int pick=EditorGUILayout.Popup(selected,names);
                bool alone=GUILayout.Toggle(solo,"仅看选中层",EditorStyles.miniButton,GUILayout.Width(95));
                if(pick!=selected || alone!=solo){solo=alone;SelectLayer(pick);}
            }
            var l=so.FindProperty("layers").GetArrayElementAtIndex(selected);
            ShapeFields(l,false);
        }
        void ShapeFields(SerializedProperty l,bool child)
        {
            var form=l.FindPropertyRelative("form");
            SerializedProperty P(string key)=>form.FindPropertyRelative(key);
            void Draw(string key,string label,string tip="")=>EditorGUILayout.PropertyField(P(key),new GUIContent(label,tip));
            using(new EditorGUI.DisabledScope(Locked)) {
                GUILayout.Space(5);
                var shape=P("shape");
                int next=GUILayout.SelectionGrid(shape.enumValueIndex,Patterns.Names,5,GUILayout.Height(48));
                if(next!=shape.enumValueIndex)shape.enumValueIndex=next;
                var kind=(Shape)next;
                if(kind==Shape.Sketch)Sketch(P("outline"),P("closed"),P("strokeStarts"));
                if(kind==Shape.Fan)Draw("arc","扇面角度（度）");
                if(kind==Shape.Palm || kind==Shape.Star || kind==Shape.Petals || kind==Shape.Spiral)
                    Draw("branches","枝条 / 尖角数量");
                if(kind!=Shape.Shell)Draw("thickness","轮廓松散度","越高，星点离线条越远。");
                Draw("aspect","纵向拉伸");
                if(!child) {
                    EditorGUILayout.PropertyField(l.FindPropertyRelative("radius"));
                    EditorGUILayout.PropertyField(l.FindPropertyRelative("count"));
                }
                GUILayout.Space(6);
                EditorGUILayout.LabelField("运动与位置",EditorStyles.boldLabel);
                if(!child)Draw("delay","延迟开花（秒）","从主爆算起，独立推迟这一层的颜色、火线和碎星。");
                Draw("gravity","下坠倍率","0 悬停，1 沿原轨迹下坠。");
                Draw("spin","旋转（度/秒）","绕世界 Z 轴旋转。正负数对应相反方向。");
                Draw("angles","朝向（XYZ 度）","零度正对前方镜头，侧面观众可以调整 Y 角。");
                if(!child)Draw("offset","花心偏移（米）","相对主花的 XYZ 位置。叠加多个不同位置的花层可以做千轮。");
            }
            if(!child)EditorGUILayout.HelpBox("图形有固定朝向。请用侧面机位检查厚度。多个笔画可以分别放在不同花层。",MessageType.None);
        }

        internal static void Grid(Rect rect)
        {
            EditorGUI.DrawRect(rect,new Color(.042f,.061f,.093f));
            for(int i=1;i<8;i++) {
                var color=new Color(.58f,.72f,.87f,i==4?.34f:.105f);
                EditorGUI.DrawRect(new Rect(rect.x+rect.width*i/8,rect.y,1,rect.height),color);
                EditorGUI.DrawRect(new Rect(rect.x,rect.y+rect.height*i/8,rect.width,1),color);
            }
        }
        internal static void Line(Vector3[] line,Color color)
        {
            if(line.Length<2)return;
            var old=Handles.color;
            Handles.color=color;Handles.DrawAAPolyLine(2.3f,line);Handles.color=old;
        }
        void Sketch(SerializedProperty points,SerializedProperty closed,SerializedProperty starts)
        {
            GUILayout.Label("拖动画轮廓，松开替换本层。Esc 取消，可撤销。",EditorStyles.miniLabel);
            var r=EditorGUILayout.GetControlRect(false,216);
            r.x+=.5f*(r.width-216);r.width=216;
            graph=new Rect(GUIUtility.GUIToScreenPoint(r.position)-position.position,r.size);
            var e=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive,r);
            Vector2 Local(Vector2 v)=>new Vector2(Mathf.Clamp((v.x-r.center.x)/108,-1,1),Mathf.Clamp((r.center.y-v.y)/108,-1,1));
            Vector3 Map(Vector2 p)=>r.center+new Vector2(p.x,-p.y)*108;
            if(e.type==EventType.Repaint){
                Grid(r);
                bool drawing=GUIUtility.hotControl==id;
                int a=0;
                for(int j=0;j<=starts.arraySize;j++){
                    int b=j==starts.arraySize?points.arraySize:starts.GetArrayElementAtIndex(j).intValue;
                    if(b<=a || b>points.arraySize)break;
                    var line=new Vector3[b-a+(closed.boolValue?1:0)];
                    for(int i=0;i<line.Length;i++)line[i]=Map(points.GetArrayElementAtIndex(a+i%(b-a)).vector2Value);
                    Line(line,drawing?Color.gray:Amber);a=b;
                }
                if(drawing)Line(stroke.ConvertAll(Map).ToArray(),Amber);
            }
            if(GUI.enabled && e.type==EventType.MouseDown && e.button==0 && r.Contains(e.mousePosition)) {
                GUIUtility.hotControl=id;stroke.Clear();
            }
            if(GUIUtility.hotControl==id) {
                if(e.type==EventType.MouseDown || e.type==EventType.MouseDrag) {
                    int n=stroke.Count;
                    var v=Local(e.mousePosition);
                    if(n==0 || Vector2.Distance(v,stroke[n-1])>.019f){
                        if(n==512) {
                            for(int j=1;j<256;j++)stroke[j]=stroke[j*2];
                            stroke.RemoveRange(256,256);
                        }
                        stroke.Add(v);
                    }
                    Repaint();e.Use();
                } else if(e.type==EventType.MouseUp || (e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape)) {
                    if(e.type==EventType.MouseUp && stroke.Count>1) {
                        starts.arraySize=0;
                        points.arraySize=stroke.Count;
                        for(int j=0;j<stroke.Count;j++)points.GetArrayElementAtIndex(j).vector2Value=stroke[j];
                    }
                    stroke.Clear();GUIUtility.hotControl=0;Repaint();e.Use();
                }
            }
            EditorGUILayout.PropertyField(closed,new GUIContent("首尾相连"));
        }
        void RouteEditor()
        {
            if(!source.competition){
                using(new EditorGUI.DisabledScope(Locked))HanabiFields.Globals(so,2);
                EditorGUILayout.HelpBox("自定义路线需要先在整体页启用竞技菊。",MessageType.Info);
                return;
            }
            var launch=so.FindProperty("launch");
            SerializedProperty P(string key)=>launch.FindPropertyRelative(key);
            var custom=P("custom");var path=P("points");
            using(new EditorGUILayout.HorizontalScope()){
                if(GUILayout.Button("从点火试放")) {Seek(0);last=EditorApplication.timeSinceStartup;running=true;}
                if(GUILayout.Button("看升空中段"))Seek(source.ascent*.5f);
                if(GUILayout.Button("看爆点"))Seek(source.ascent+.08f);
            }
            using(new EditorGUI.DisabledScope(Locked)){
                EditorGUILayout.PropertyField(custom,new GUIContent("自定义路线"));
                void SetPath(int kind){
                    var points=StyleBook.Route(kind);
                    P("arrival").ClearArray();
                    path.arraySize=points.Length;
                    for(int j=0;j<points.Length;j++)path.GetArrayElementAtIndex(j).vector3Value=points[j];
                    node=points.Length/2;
                    Seek(source.ascent*.5f);
                }
                if(custom.boolValue) {
                    if(path.arraySize<2 && GUI.enabled)SetPath(0);
                    int chosen=GUILayout.SelectionGrid(-1,StyleBook.Paths,6,GUILayout.Height(24));
                    if(chosen>=0)SetPath(chosen);
                }
            }
            if(custom.boolValue && path.arraySize>=2) {
                depthView=GUILayout.Toolbar(depthView?1:0,new[]{"正面  X / 高度","侧面  Z / 高度"})==1;
                FlightGraph(path,P("arrival"));
                using(new EditorGUI.DisabledScope(Locked))
                    EditorGUILayout.PropertyField(P("drift"),new GUIContent("叠加风与偏角","0 严格沿曲线，1 叠加完整的自然横向漂移。爆开后仍受风。"));
                GUILayout.Label("橙线是手调路线，青线是风偏后的路线。白点表示当前时间。",EditorStyles.miniLabel);
            }
            using(new EditorGUI.DisabledScope(Locked)) {
                EditorGUILayout.PropertyField(P("tint"),new GUIContent("自定义升空尾火"));
                if(P("tint").boolValue){
                    EditorGUILayout.PropertyField(P("color"),new GUIContent("尾火颜色"));
                    EditorGUILayout.PropertyField(P("tail"),new GUIContent("拖尾亮度"));
                }
                HanabiFields.Globals(so,2);
            }
        }
        void FlightGraph(SerializedProperty path,SerializedProperty arrival)
        {
            int lastPoint=path.arraySize-1;
            node=Mathf.Clamp(node,1,lastPoint);
            float At(int j)=>arrival.arraySize==path.arraySize?arrival.GetArrayElementAtIndex(j).floatValue:j/(path.arraySize-1f);
            void InitTime(){
                if(arrival.arraySize==path.arraySize)return;
                arrival.arraySize=path.arraySize;
                for(int j=0;j<path.arraySize;j++)arrival.GetArrayElementAtIndex(j).floatValue=j/(path.arraySize-1f);
            }
            Rect r=EditorGUILayout.GetControlRect(false,188);
            r.xMin+=6;r.xMax-=6;r.yMin+=6;r.yMax-=6;
            graph=new Rect(GUIUtility.GUIToScreenPoint(r.position)-position.position,r.size);
            Vector3 Get(int i)=>path.GetArrayElementAtIndex(i).vector3Value;
            Vector2 Map(Vector3 v)=>new Vector2(r.center.x+(depthView?v.z:v.x)*r.width/240,r.yMax-r.height*v.y);
            var e=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive,r);
            if(e.type==EventType.Repaint){
                Grid(r);
                var pts=new Vector3[path.arraySize];
                for(int i=0;i<=lastPoint;i++)pts[i]=Get(i);
                var line=new Vector3[121];
                for(int i=0;i<line.Length;i++)line[i]=Map(Flight.Curve(pts,i/120f,source.launch.arrival));
                Line(line,Amber);
                if(!dirty && error==null && model!=null && model.show && source.launch.custom) {
                    for(int i=0;i<line.Length;i++){
                        var v=model.show.GetPixel(Mathf.RoundToInt(i*2.5f),72+Flight.Rows*route);
                        line[i]=Map(new Vector3(v.r,v.g/source.height,v.b));
                    }
                    Line(line,Aqua);
                    var at=line[Mathf.RoundToInt(120*Mathf.Clamp01(time/source.ascent))];
                    EditorGUI.DrawRect(new Rect(at.x-4,at.y-4,8,8),Color.white);
                }
                for(int i=0;i<pts.Length;i++){
                    var p=Map(pts[i]);
                    float n=i==node?11:7;
                    EditorGUI.DrawRect(new Rect(p.x-n/2,p.y-n/2,n,n),i==0?Color.gray:i==node?Amber:Color.white);
                }
                GUI.Label(new Rect(r.x+5,r.y+4,140,20),"爆点高度 "+source.height.ToString("0.#")+" m",EditorStyles.whiteMiniLabel);
                GUI.Label(new Rect(r.x+5,r.yMax-22,130,20),"水平 ±120 m",EditorStyles.whiteMiniLabel);
            }
            if(e.type==EventType.MouseDown && e.button==0 && !Locked) {
                float best=14;
                for(int j=1;j<=lastPoint;j++){
                    float d=Vector2.Distance(Map(Get(j)),e.mousePosition);
                    if(d<best){node=j;best=d;GUIUtility.hotControl=id;}
                }
                if(GUIUtility.hotControl==id){Seek(source.ascent*At(node));e.Use();}
            }
            if(GUIUtility.hotControl==id) {
                if(e.type==EventType.MouseDrag) {
                    var v=Get(node);
                    v[depthView?2:0]=Mathf.Clamp((e.mousePosition.x-r.center.x)*240/r.width,-120,120);
                    v.y=node==lastPoint?1:Mathf.Clamp01((r.yMax-e.mousePosition.y)/r.height);
                    path.GetArrayElementAtIndex(node).vector3Value=v;
                    e.Use();
                } else if(e.type==EventType.MouseUp){GUIUtility.hotControl=0;e.Use();}
            }
            using(new EditorGUILayout.HorizontalScope()) {
                if(GUILayout.Button("‹",GUILayout.Width(30))){node=Math.Max(1,node-1);Seek(source.ascent*At(node));}
                GUILayout.Label($"点 {node} / {lastPoint}   ·   {source.ascent*At(node):0.00} s",EditorStyles.miniLabel);
                if(GUILayout.Button("›",GUILayout.Width(30))){node=Math.Min(lastPoint,node+1);Seek(source.ascent*At(node));}
                using(new EditorGUI.DisabledScope(Locked || lastPoint>=23 || At(node)-At(node-1)<.021f))
                    if(GUILayout.Button("前插点")) {
                        var point=.5f*(Get(node-1)+Get(node));
                        float mid=.5f*(At(node-1)+At(node));
                        InitTime();
                        arrival.InsertArrayElementAtIndex(node);
                        arrival.GetArrayElementAtIndex(node).floatValue=mid;
                        path.InsertArrayElementAtIndex(node);
                        path.GetArrayElementAtIndex(node).vector3Value=point;
                        Seek(mid*source.ascent);
                    }
                using(new EditorGUI.DisabledScope(Locked || node>=lastPoint))
                    if(GUILayout.Button("删点")){
                        InitTime();arrival.DeleteArrayElementAtIndex(node);path.DeleteArrayElementAtIndex(node);
                        Seek(At(node)*source.ascent);
                    }
            }
            using(new EditorGUI.DisabledScope(Locked)) {
                using(new EditorGUILayout.HorizontalScope()){
                    using(new EditorGUI.DisabledScope(node==path.arraySize-1)){
                        EditorGUI.BeginChangeCheck();
                        float seconds=EditorGUILayout.Slider("到达时间（秒）",At(node)*source.ascent,
                            (At(node-1)+.01f)*source.ascent,node==path.arraySize-1?source.ascent:(At(node+1)-.01f)*source.ascent);
                        if(EditorGUI.EndChangeCheck()){
                            InitTime();arrival.GetArrayElementAtIndex(node).floatValue=seconds/source.ascent;
                            Seek(seconds);
                        }
                    }
                    if(GUILayout.Button("等时分配",GUILayout.Width(76))){arrival.ClearArray();Seek(At(node)*source.ascent);}
                }
                var point=path.GetArrayElementAtIndex(node);
                var v=point.vector3Value;
                EditorGUI.BeginChangeCheck();
                v.x=EditorGUILayout.Slider("横移 X（米）",v.x,-120,120);
                v.z=EditorGUILayout.Slider("纵深 Z（米）",v.z,-120,120);
                if(node!=path.arraySize-1)v.y=EditorGUILayout.Slider("高度比例",v.y,0,1);
                if(EditorGUI.EndChangeCheck())point.vector3Value=v;
            }
        }
    }
}
