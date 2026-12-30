using System;
using UnityEditor;
using UnityEngine;

namespace Hanabi
{
    // The standalone editor and the workshop share one set of shape, flight and split tools.
    public sealed partial class HanabiWindow
    {
        internal ShellPreset Draft=>source;
        internal bool embedded;
        internal string Problem=>error;
        internal bool Updating=>dirty;
        internal int Panel;
        internal Rect quickColor,panelBar;
        internal int CurrentLayer=>selected;
        internal bool drawLayer;
        internal void SketchChanged(int layer) {
            so.Update();selected=layer;angle=0;Schedule();
            var l=source.layers[layer];
            Seek(source.ascent+l.form.delay+l.life*.48f);
        }
        Vector2 simpleScroll;
        static readonly string[] options={"常用","精细编辑","全部参数"};
        static readonly string[] looks={"暖金","樱红","冰蓝","青绿","紫藤","银白"};
        static readonly Color[] inks={new Color(1,.61f,.15f),new Color(1,.14f,.31f),new Color(.26f,.64f,1),
            new Color(.12f,.97f,.63f),new Color(.7f,.33f,1),new Color(1,.98f,.89f)};

        internal void PrepareDraft(ShellPreset original,int slot) {
            var previous=source;
            var next=Instantiate(original);
            next.name=original.name;
            Load(next);
            if(previous && !EditorUtility.IsPersistent(previous))DestroyImmediate(previous);
            trigger=null;Panel=0;simpleScroll=Vector2.zero;filter="";
            Rebuild();
            Seek(source.ascent+(slot>=0?StyleBook.Times[slot]:source.branches.Length>0?2.22f:1.34f));
        }
        internal bool StudioTick() {
            if(!source || !running && !dirty)return false;
            Update();return true;
        }
        internal void Audition() {Seek(0);last=EditorApplication.timeSinceStartup;running=true;}
        internal void PauseDraft(){running=false;}
        internal void StudioPreview(Rect r) {
            if(!source)return;
            float x=r.x;
            Rect Cell(float width){var a=new Rect(x,r.y,width,24);x+=width+4;return a;}
            angle=GUI.Toolbar(Cell(Math.Min(r.width*.55f,186)),angle,Angles);
            if(routes>1 && GUI.Button(Cell(86),"路线 "+(route+1)+" / "+routes))route=(route+1)%routes;
            if(r.xMax-x>58)hideSmoke=GUI.Toggle(Cell(56),hideSmoke,"关烟",EditorStyles.miniButton);
            DrawPreview(new Rect(r.x,r.y+30,r.width,r.height-103));
            float y=r.yMax-66;
            float end=model?.duration??12;
            EditorGUI.BeginChangeCheck();
            float at=GUI.HorizontalSlider(new Rect(r.x,y,r.width-105,18),time,0,end);
            if(EditorGUI.EndChangeCheck())Seek(at);
            GUI.Label(new Rect(r.xMax-101,y-3,101,20),$"{time:F2} / {end:F2} s",EditorStyles.miniLabel);
            x=r.x;
            Rect Key(float width){var a=new Rect(x,y+20,width,27);x+=width+3;return a;}
            float cell=(r.width-12)/5;
            if(GUI.Button(Key(cell),running?"暂停":"播放")){
                if(time>=end)time=0;
                running=!running;last=EditorApplication.timeSinceStartup;
            }
            if(GUI.Button(Key(cell),"从头播"))Audition();
            if(GUI.Button(Key(cell),"升空"))Seek(source.ascent*.62f);
            if(GUI.Button(Key(cell),"绽放"))Seek(source.ascent+(source.branches.Length>0?2.25f:1.3f));
            if(GUI.Button(Key(cell),"余火"))Seek(Mathf.Max(source.ascent+.1f,end-1.16f));
            if(model!=null)GUI.Label(new Rect(r.x,y+49,r.width,18),
                $"{Count} 个花层     ·     升空 {source.ascent:0.00} 秒     ·     高度 {source.height:0.#} 米",EditorStyles.centeredGreyMiniLabel);
        }

        internal void StudioControls(Rect rect) {
            GUILayout.BeginArea(rect);
            float old=EditorGUIUtility.labelWidth;
            try {
                EditorGUIUtility.labelWidth=113;
                int next=GUILayout.Toolbar(Panel,options,GUILayout.Height(28));
                if(Event.current.type==EventType.Repaint){
                    var bar=GUILayoutUtility.GetLastRect();
                    panelBar=new Rect(GUIUtility.GUIToScreenPoint(bar.position)-hostOrigin,bar.size);
                }
                if(next!=Panel){
                    Panel=next;simpleScroll=Vector2.zero;GUI.FocusControl(null);
                    solo=false;SelectLayer(selected);
                }
                GUILayout.Space(6);
                if(Panel==1){Inspector();return;}
                so.Update();
                if(Panel==2)AllFields();
                else using(var sc=new EditorGUILayout.ScrollViewScope(simpleScroll)){
                    simpleScroll=sc.scrollPosition;CommonFields();
                }
                if(so.ApplyModifiedProperties())Schedule();
            } finally {EditorGUIUtility.labelWidth=old;GUILayout.EndArea();}
        }
        void CommonFields() {
            if(Count==0) {
                EditorGUILayout.HelpBox("在精细编辑的花层页添加第一层。",MessageType.Info);return;
            }
            string[] layers=new string[Count];
            for(int i=0;i<Count;i++)layers[i]=Authoring.LayerName(i)+"    /    "+Patterns.Names[(int)source.layers[i].form.shape];
            GUILayout.Label("先调一层的样子",EditorStyles.boldLabel);
            int pick=EditorGUILayout.Popup("当前花层",selected,layers);
            if(pick!=selected){SelectLayer(pick);Seek(source.ascent+source.layers[pick].form.delay+source.layers[pick].life*.52f);}
            var layer=so.FindProperty("layers").GetArrayElementAtIndex(selected);
            if(Count>1) {
                using(new EditorGUILayout.HorizontalScope()) {
                    var alone=GUILayout.Toggle(solo,"只看这一层",EditorStyles.miniButton);
                    if(alone!=solo){solo=alone;SelectLayer(selected);}
                    if(GUILayout.Button("看全部花层",EditorStyles.miniButton)){solo=false;SelectLayer(selected);}
                }
            }
            SerializedProperty L(string key)=>layer.FindPropertyRelative(key);
            void Field(SerializedProperty p,string label,string tip="")=>EditorGUILayout.PropertyField(p,new GUIContent(label,tip));
            var shape=L("form").FindPropertyRelative("shape");
            if(source.competition) {
                int style=EditorGUILayout.Popup("轮廓",shape.enumValueIndex,Patterns.Names);
                if(style!=shape.enumValueIndex) {
                    if(style==(int)ShellPreset.Shape.Sketch)drawLayer=true;
                    else shape.enumValueIndex=style;
                }
                if(GUILayout.Button(shape.enumValueIndex==(int)ShellPreset.Shape.Sketch?"继续画这一层":"自己画这一层的轮廓",GUILayout.Height(24)))drawLayer=true;
            }
            Field(L("radius"),"大小（米）","从花心到外沿的目标距离。过大时可延长发光时间。");
            Field(L("count"),"星点数量");
            Field(L("life"),"发光时长（秒）");
            Field(L("tail"),"拖尾时长（秒）");
            GUILayout.Space(8);
            GUILayout.Label("一键配色   ·   只影响这一层",EditorStyles.boldLabel);
            var strip=EditorGUILayout.GetControlRect(false,43);
            for(int i=0;i<looks.Length;i++) {
                var r=new Rect(strip.x+strip.width*i/6,strip.y,strip.width/6-3,40);
                if(GUI.Button(r,new GUIContent("",looks[i]))) {
                    var col=inks[i];
                    L("start").colorValue=Color.Lerp(col,Color.white,.32f);
                    L("reveal").colorValue=col;L("end").colorValue=col;
                    L("finale").colorValue=Color.Lerp(col,new Color(1,.6f,.22f),.45f);
                    Seek(source.ascent+source.layers[selected].form.delay+source.layers[selected].life*.55f);
                }
                if(Event.current.type==EventType.Repaint) {
                    EditorGUI.DrawRect(new Rect(r.x+4,r.y+5,r.width-8,11),inks[i]);
                    GUI.Label(new Rect(r.x,r.y+18,r.width,18),looks[i],new GUIStyle(EditorStyles.whiteMiniLabel){alignment=TextAnchor.MiddleCenter});
                    if(i==2)quickColor=new Rect(GUIUtility.GUIToScreenPoint(r.position)-hostOrigin,r.size);
                }
            }
            var row=EditorGUILayout.GetControlRect(false,41);
            string[] colors=source.competition?new[]{"start","reveal","end","finale"}:new[]{"start","end"};
            for(int i=0;i<colors.Length;i++){
                string key=colors[i];
                var rect=new Rect(row.x+i*row.width/colors.Length,row.y,row.width/colors.Length-4,18);
                GUI.Label(rect,key=="start"?"初色":key=="reveal"?"展色":key=="end"?"末色":"收尾",EditorStyles.miniLabel);
                rect.y+=19;
                var prop=L(key);
                EditorGUI.BeginChangeCheck();
                var col=EditorGUI.ColorField(rect,GUIContent.none,prop.colorValue,true,false,true);
                if(EditorGUI.EndChangeCheck())prop.colorValue=col;
            }
            GUILayout.Space(9);
            GUILayout.Label("整发烟花",EditorStyles.boldLabel);
            Field(so.FindProperty("height"),"开花高度（米）");
            Field(so.FindProperty("ascent"),"升空时长（秒）");
            Field(so.FindProperty("gain"),"整体亮度");
            Field(so.FindProperty("haze"),"烟雾浓度");
            GUILayout.Space(7);
            using(new EditorGUILayout.HorizontalScope()) {
                if(GUILayout.Button("画升空路线")){Panel=1;tab=3;scroll=Vector2.zero;Seek(source.ascent*.5f);}
                if(GUILayout.Button("多级子花")){solo=false;SelectLayer(selected);Panel=1;tab=5;scroll=Vector2.zero;Seek(source.ascent+2);}
            }
            if(source.competition && Count>1)
                EditorGUILayout.HelpBox("外轮是最外面的一圈，内芯是里面的小花。可以逐层选颜色，也可以在精细编辑里复制花层。",MessageType.None);
            if(source.branches.Length>0)EditorGUILayout.HelpBox("这款含子花。常用配色只改主花，点「多级子花 → 开花样式」调整各组子花。",MessageType.None);
        }
        internal Vector2 hostOrigin;
    }
}
