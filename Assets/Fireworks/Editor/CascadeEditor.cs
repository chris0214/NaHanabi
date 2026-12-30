using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Branch=Hanabi.ShellPreset.Branch;
using Layout=Hanabi.ShellPreset.Layout;

namespace Hanabi
{
    public sealed partial class HanabiWindow
    {
        int group,instance,section,plane,dragIndex;
        bool childAdvanced;
        Vector2 dragOrigin;
        Vector3 dragValue;
        float dragScale;
        readonly Vector2[] handles=new Vector2[3];
        static readonly string[] Arrangement={"单朵","圆环","球面","扇面","排线"};
        static readonly string[] Sections={"时间与位置","飞行轨迹","开花样式"};
        Rect followButton,sectionBar,planeBar,cascadeRows;
        Rect WindowRect() {
            var r=GUILayoutUtility.GetLastRect();
            return new Rect(GUIUtility.GUIToScreenPoint(r.position)-position.position,r.size);
        }

        [MenuItem("花火/示例/长冈金千轮")]
        static void ShowCascade()
        {
            var p=AssetDatabase.LoadAssetAtPath<ShellPreset>(Examples.Cascade);
            if(!p){Debug.LogWarning("未安装长冈金千轮示例。");return;}
            var w=Standalone();
            w.Load(p);w.gallery=false;w.tab=5;w.section=1;
            w.Rebuild();w.Seek(p.ascent+2.11f);
        }

        void ChangeTree(string title,Action change)
        {
            so.ApplyModifiedProperties();
            Undo.RegisterCompleteObjectUndo(source,title);
            change();
            EditorUtility.SetDirty(source);
            so.Update();
            instance=section=0;
            GUI.FocusControl(null);
            Schedule();
        }

        void AppendBranch(bool duplicate,bool child)
        {
            ChangeTree("添加子花",()=>{
                var list=source.branches;
                var b=duplicate?JsonUtility.FromJson<Branch>(JsonUtility.ToJson(list[group])):
                    new Branch{parent=child?group:-1};
                if(duplicate)b.title+=" 副本";
                if(!duplicate && list.Length==0) {
                    b.layout=Layout.Ring;b.target=Vector3.zero;b.scatterTime=.14f;
                }
                if(child) {
                    b.travel=.68f;b.title="枝梢小花";b.flower.radius=8;b.flower.count=32;
                    b.target=new Vector3(14,5,0);
                }
                group=list.Length;
                Array.Resize(ref list,group+1);list[group]=b;
                source.branches=list;
            });
        }

        void RemoveBranch()
        {
            ChangeTree("移除分组",()=>{
                var list=new List<Branch>(source.branches);
                list.RemoveAt(group);
                foreach(var b in list)if(b.parent>group)b.parent--;
                source.branches=list.ToArray();
                group=Math.Max(0,group-1);
            });
        }

        List<Cascade.Bloom> CurrentPlan()
        {
            if(source.branches.Length==0 || Count<1)return null;
            try{return Cascade.Plan(source);}
            catch(ArgumentException){return null;}
        }

        // One block per group, with precise opening ticks for its individual flowers.
        void CascadeTracks(Rect box,List<Cascade.Bloom> plan)
        {
            float end=.1f;
            foreach(var e in plan)end=Mathf.Max(end,e.open+e.layer.life);
            int rows=Math.Min(8,source.branches.Length+1);
            int first=Mathf.Clamp(group-3,0,source.branches.Length-rows+1);
            var r=new Rect(box.x+101,box.y+20,box.width-112,box.height-20);
            if(Event.current.type==EventType.Repaint)cascadeRows=new Rect(GUIUtility.GUIToScreenPoint(r.position)-position.position,r.size);
            float X(float t)=>r.x+Mathf.Clamp01(t/end)*r.width;
            var ev=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive,box);
            if(ev.type==EventType.MouseDown && ev.button==0 && r.Contains(ev.mousePosition)) {
                GUIUtility.hotControl=id;
                int row=(int)((ev.mousePosition.y-r.y)/18);
                if(row>0){group=first+row-1;instance=0;scroll=Vector2.zero;GUI.FocusControl(null);}
            }
            if(GUIUtility.hotControl==id) {
                if(ev.type==EventType.MouseDown || ev.type==EventType.MouseDrag) {
                    Seek(source.ascent+end*Mathf.InverseLerp(r.x,r.xMax,ev.mousePosition.x));
                    ev.Use();
                } else if(ev.type==EventType.MouseUp){GUIUtility.hotControl=0;ev.Use();}
            }
            EditorGUIUtility.AddCursorRect(r,MouseCursor.SlideArrow);
            if(ev.type!=EventType.Repaint)return;
            GUI.Label(new Rect(box.x+4,box.y,96,18),"蓝 飞行  /  金 开花",EditorStyles.miniBoldLabel);
            for(int j=0;j<end-.46f;j+=r.width/end<43?2:1)
                GUI.Label(new Rect(X(j),box.y,33,18),j+" s",EditorStyles.miniLabel);
            GUI.Label(new Rect(r.xMax-35,box.y,46,18),end.ToString("F2")+" s",EditorStyles.miniLabel);
            for(int row=0;row<rows;row++) {
                int index=row==0?-1:first+row-1;
                float y=r.y+18*row;
                string label=index<0?"主花":(index+1)+"  "+source.branches[index].title;
                GUI.Label(new Rect(box.x+4,y-2,94,18),label,index==group?EditorStyles.miniBoldLabel:EditorStyles.miniLabel);
                EditorGUI.DrawRect(new Rect(r.x,y,r.width,14),new Color(0,0,0,.36f));
                float begin=end,finish=0,lo=end,hi=0;
                foreach(var e in plan)if(e.group==index){
                    begin=Mathf.Min(begin,e.depart);finish=Mathf.Max(finish,e.open+e.layer.life);
                    lo=Mathf.Min(lo,e.open);hi=Mathf.Max(hi,e.open);
                }
                float a=index==group?1:.57f;
                if(index>=0)EditorGUI.DrawRect(new Rect(X(begin),y+1,X(hi)-X(begin),5),new Color(.26f,.72f,.98f,a));
                EditorGUI.DrawRect(new Rect(X(lo),y+7,X(finish)-X(lo),6),new Color(1,.60f,.19f,a));
                foreach(var e in plan)if(e.group==index)
                    EditorGUI.DrawRect(new Rect(X(e.open),y+1,1,12),new Color(1,.85f,.49f,a));
            }
            float mark=time-source.ascent;
            if(mark>=0 && mark<=end)EditorGUI.DrawRect(new Rect(X(mark)-1,r.y-2,2,r.height),Color.white);
        }

        void CascadeEditor()
        {
            if(!source.competition) {
                EditorGUILayout.HelpBox("多级分裂需要竞技菊，开启后请检查原有花层的换色。",MessageType.Info);
                using(new EditorGUI.DisabledScope(Locked))
                    if(GUILayout.Button("启用竞技菊"))so.FindProperty("competition").boolValue=true;
                return;
            }
            var list=source.branches;
            if(list.Length==0) {
                EditorGUILayout.HelpBox("从主花发出一圈金色小菊试试。再点「接下一级」，就能从这些小菊继续分裂。",MessageType.Info);
                using(new EditorGUI.DisabledScope(Locked))
                    if(GUILayout.Button("＋   添加第一组子花",GUILayout.Height(30)))AppendBranch(false,false);
                return;
            }
            group=Mathf.Clamp(group,0,list.Length-1);
            var names=new string[list.Length];
            for(int j=0;j<list.Length;j++) {
                var b=list[j];
                names[j]=$"{j+1}   {b.title}     ·    来自{(b.parent<0?"主花":Cascade.Label(b.parent))}   × {Cascade.Copies(b)}";
            }
            int next=EditorGUILayout.Popup(group,names);
            if(next!=group){group=next;instance=0;GUI.FocusControl(null);}
            bool used=Array.Exists(list,b=>b.parent==group);
            using(new EditorGUI.DisabledScope(Locked))
            using(new EditorGUILayout.HorizontalScope()) {
                using(new EditorGUI.DisabledScope(list.Length>=Cascade.Groups)) {
                    if(GUILayout.Button("＋ 主花分支")){AppendBranch(false,false);return;}
                    if(GUILayout.Button("接下一级")){AppendBranch(false,true);return;}
                    if(Event.current.type==EventType.Repaint)followButton=WindowRect();
                    if(GUILayout.Button("复制本组")){AppendBranch(true,false);return;}
                }
                using(new EditorGUI.DisabledScope(used))
                    if(GUILayout.Button(new GUIContent("删除",used?"先移除或改接下一级，再删除本组。":"可撤销"))){RemoveBranch();return;}
            }
            var branch=list[group];
            var data=so.FindProperty("branches").GetArrayElementAtIndex(group);
            SerializedProperty P(string key)=>data.FindPropertyRelative(key);
            void Field(string key,string label,string tip="")=>EditorGUILayout.PropertyField(P(key),new GUIContent(label,tip));
            List<Cascade.Bloom> all=null;
            try {all=Cascade.Plan(source);}
            catch(ArgumentException ex){EditorGUILayout.HelpBox(ex.Message,MessageType.Warning);}
            var items=all?.FindAll(e=>e.group==group);
            Cascade.Bloom current=null;
            if(items!=null && items.Count!=0) {
                instance=Mathf.Clamp(instance,0,items.Count-1);
                var lo=items[0].open;var hi=lo;
                foreach(var e in items){lo=Mathf.Min(lo,e.open);hi=Mathf.Max(hi,e.open);}
                EditorGUILayout.LabelField($"第 {items[0].depth} 次分裂    ·    主花后 {lo:F2} – {hi:F2} 秒    ·    全部 {all.Count-Count}/{Cascade.Limit} 朵",EditorStyles.boldLabel);
                using(new EditorGUILayout.HorizontalScope()) {
                    instance=EditorGUILayout.IntSlider(new GUIContent("查看第几朵","只选择定位对象。下方参数会修改整组。"),instance+1,1,items.Count)-1;
                    current=items[instance];
                    float at=source.ascent+current.open;
                    if(GUILayout.Button("起飞",GUILayout.Width(46)))Seek(source.ascent+current.depart+.04f);
                    if(GUILayout.Button("途中",GUILayout.Width(46)))Seek(source.ascent+(current.open+current.depart)*.5f);
                    if(GUILayout.Button("开花",GUILayout.Width(46)))Seek(at+.25f);
                }
            }
            section=GUILayout.Toolbar(section,Sections,GUILayout.Height(24));
            if(Event.current.type==EventType.Repaint)sectionBar=WindowRect();
            float opened=current?.open??0;
            using(new EditorGUI.DisabledScope(Locked)) {
                if(section==0) {
                    Field("title","分组名称");
                    var parents=new string[group+1];parents[0]="主花";
                    Array.Copy(names,0,parents,1,group);
                    int parent=EditorGUILayout.Popup("从哪里发出",branch.parent+1,parents)-1;
                    if(parent!=branch.parent) {P("parent").intValue=parent;P("from").intValue=0;}
                    if(parent>=0) {
                        int count=all?.FindAll(e=>e.group==parent).Count??Cascade.Limit;
                        var from=P("from");
                        int pick=EditorGUILayout.IntSlider("母花编号（0 全部）",from.intValue,0,Math.Max(1,count));
                        if(pick!=from.intValue && !Locked)from.intValue=pick;
                        if(used)EditorGUILayout.LabelField("本组还有下一级，删除前请先改接或移除下一级。",EditorStyles.miniLabel);
                    }
                    GUILayout.Space(6);
                    EditorGUILayout.LabelField("时间    ·    从母花绽放算起",EditorStyles.boldLabel);
                    Field("wait","起飞前等待（秒）");
                    Field("travel","飞行时长（秒）");
                    int layout=GUILayout.SelectionGrid(P("layout").enumValueIndex,Arrangement,5,GUILayout.Height(24));
                    if(layout!=P("layout").enumValueIndex)P("layout").enumValueIndex=layout;
                    if(layout!=0) {
                        Field("copies","每朵发出数量");
                        Field("stagger","逐朵间隔（秒）","每一朵比前一朵晚出发的时间。");
                        Field("spread","分布半径（米）");
                        if(layout==(int)Layout.Fan)Field("arc","扇面角度");
                        Field("angles","分布旋转（度）");
                    }
                    Field("target",layout==0?"开花位置（米）":"分布中心（米）");
                    EditorGUILayout.HelpBox("相对母花，X 左右、Y 高低、Z 前后。等待加飞行就是开花时间。精确定位时把两项随机都设为 0。",MessageType.None);
                    Field("scatterTime","随机延后（秒）","给每朵额外增加 0 到设定值之间的飞行时间。");
                    Field("scatterSpace","随机偏移比例");
                }
                if(section==1) {
                    if(current!=null)TransferGraph(current,items,P("target"),P("first"),P("second"));
                    Field("target",branch.layout==Layout.Single?"开花位置（米）":"分布中心（米）");
                    Field("first","起段弯曲（米）");
                    Field("second","末段弯曲（米）");
                    using(new EditorGUILayout.HorizontalScope()) {
                        if(GUILayout.Button("直飞"))P("first").vector3Value=P("second").vector3Value=Vector3.zero;
                        if(GUILayout.Button("上拱")){P("first").vector3Value=Vector3.up*12;P("second").vector3Value=Vector3.up*8;}
                        if(GUILayout.Button("S 形")){P("first").vector3Value=new Vector3(-12,10,0);P("second").vector3Value=new Vector3(12,-10,0);}
                    }
                    Field("travel","飞行时长（秒）");
                    Field("tint","飞行颜色");
                    Field("light","飞行亮度","设为 0 时暗飞，保留开花。");
                    Field("trail","留痕时长（秒）");
                }
            }
            if(section==2) {
                var layer=P("flower");
                ShapeFields(layer,true);
                HanabiFields.Layer(layer,source,t=>Seek(source.ascent+opened+t),ref childAdvanced,Locked);
            }
        }

        void TransferGraph(Cascade.Bloom e,List<Cascade.Bloom> items,params SerializedProperty[] fields)
        {
            using(new EditorGUILayout.HorizontalScope()) {
                plane=GUILayout.Toolbar(plane,new[]{"正面 XY","侧面 ZY"},GUILayout.Width(150));
                if(Event.current.type==EventType.Repaint)planeBar=WindowRect();
                EditorGUILayout.LabelField($"起飞 +{e.depart:F2} s     开花 +{e.open:F2} s",EditorStyles.miniLabel);
            }
            var r=EditorGUILayout.GetControlRect(false,218);
            var ev=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive,r);
            int axis=plane==0?0:2;
            float extent=12;
            void Include(Vector3 v)=>extent=Mathf.Max(extent,Mathf.Abs(v[axis])*r.height/r.width,Mathf.Abs(v.y));
            foreach(var item in items) {
                Include(item.at-item.start); Include(item.a-item.start); Include(item.b-item.start);
            }
            float scale=GUIUtility.hotControl==id?dragScale:(r.height*.5f-15)/extent;
            Vector2 Map(Vector3 v)=>r.center+new Vector2(v[axis],-v.y)*scale;
            Vector2 ScreenPoint(Vector2 v)=>GUIUtility.GUIToScreenPoint(v)-position.position;
            Vector2[] points={Map(e.at-e.start),Map(e.a-e.start),Map(e.b-e.start)};
            if(ev.type==EventType.Repaint) {
                Grid(r);
                var gold=new Color(1,.72f,.32f);var blue=new Color(.29f,.81f,1);
                var faint=new Color(.51f,.69f,.91f,.21f);
                var path=new Vector3[33];
                void Draw(Cascade.Bloom v,Color color) {
                    for(int i=0;i<path.Length;i++)path[i]=Map(v.Point(i/32f)-v.start);
                    Line(path,color);
                }
                foreach(var item in items)if(item!=e)Draw(item,faint);
                Line(new Vector3[]{r.center,points[1],points[2],points[0]},new Color(.52f,.87f,1,.42f));
                Draw(e,gold);
                void Dot(Vector2 q,Color color,float size)=>EditorGUI.DrawRect(new Rect(q.x-size,q.y-size,2*size,2*size),color);
                Dot(r.center,Color.white,3);
                for(int j=2;j>=0;j--) {
                    handles[j]=ScreenPoint(points[j]);
                    Dot(points[j],Color.black,6);Dot(points[j],j==0?gold:blue,4);
                }
                if(time>=source.ascent+e.depart && time<=source.ascent+e.open)
                    Dot(Map(e.Point(Mathf.InverseLerp(e.depart,e.open,time-source.ascent))-e.start),Color.white,3);
                GUI.Label(new Rect(r.x+6,r.y+2,r.width-6,18),$"第 {e.number} 朵    ·    每格 {r.height/(8*scale):F1} m 高",EditorStyles.whiteMiniLabel);
            }
            if(GUI.enabled && ev.type==EventType.MouseDown && ev.button==0 && r.Contains(ev.mousePosition)) {
                float near=13;
                int best=-1;
                for(int j=0;j<3;j++){
                    float d=Vector2.Distance(ev.mousePosition,points[j]);
                    if(d<near){near=d;best=j;}
                }
                if(best>=0){
                    dragIndex=best;dragOrigin=ev.mousePosition;dragScale=scale;
                    dragValue=fields[best].vector3Value;GUIUtility.hotControl=id;
                    GUI.FocusControl(null);ev.Use();
                }
            }
            if(GUIUtility.hotControl==id) {
                if(ev.type==EventType.MouseDrag) {
                    var delta=(ev.mousePosition-dragOrigin)/dragScale;
                    var value=dragValue;value[axis]+=delta.x;value.y-=delta.y;
                    fields[dragIndex].vector3Value=Vector3.ClampMagnitude(value,150);ev.Use();
                }
                if(ev.type==EventType.MouseUp || ev.type==EventType.KeyDown && ev.keyCode==KeyCode.Escape) {
                    if(ev.type==EventType.KeyDown)fields[dragIndex].vector3Value=dragValue;
                    GUIUtility.hotControl=0;ev.Use();
                }
            }
            EditorGUILayout.HelpBox("拖蓝点弯曲路线，拖金点平移整组终点。白点为母花，图中省略风漂。",MessageType.None);
        }
    }
}
