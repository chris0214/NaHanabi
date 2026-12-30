using System;
using System.IO;
using UnityEngine;
using UnityEditor;

namespace Hanabi
{
    public sealed partial class HanabiWindow : EditorWindow
    {
        static readonly string[] Tabs={"花层","造型","光与烟","升空","整体","分裂"};
        static readonly string[] Angles={"近景","中景","侧面"};
        static readonly string[] Speeds={"0.1×","0.25×","0.5×","1×"};
        static readonly float[] Rates={.1f,.25f,.5f,1};
        [SerializeField] ShellPreset source;
        [SerializeField] HanabiTrigger trigger;
        [SerializeField] float time=6.48f;
        [SerializeField] int angle,tab,selected,rate=3;
        int route;
        bool running,dirty,hideSmoke,solo,advanced,unlock,isSample;
        double last,refreshAt;
        string error,actionError,observedKey,bakedPath;
        Vector2 scroll;
        SerializedObject so;
        PreviewRenderUtility preview;
        ShellBaker.Product model;
        PreviewLayers mask;
        float height,haze;
        int routes;
        bool competition;
        int Count=>source && source.layers!=null?source.layers.Length:0;
        bool Locked=>isSample && !unlock;
        partial void ObservePreview(Rect rect);
        partial void ObserveTracks(Rect rect);
        partial void ObserveWindow();

        [MenuItem("花火/单发设计器")]
        public static void Open()=>Standalone();
        static HanabiWindow Standalone()
        {
            // A workshop may already host a non-visible editor. Never dock that instance.
            foreach(var current in Resources.FindObjectsOfTypeAll<HanabiWindow>())
                if(!current.embedded) {
                    current.Show();current.Focus();return current;
                }
            var w=CreateInstance<HanabiWindow>();
            w.titleContent=new GUIContent("花火 · 单发设计器");
            w.minSize=new Vector2(420,620);
            w.Show();
            return w;
        }

        [MenuItem("Assets/用花火设计器打开",true)]
        static bool CanEdit()=>Selection.activeObject is ShellPreset;
        [MenuItem("Assets/用花火设计器打开")]
        static void EditSelection()
        {
            var preset=Selection.activeObject as ShellPreset;
            Standalone().Load(preset);
        }

        void OnEnable()
        {
            if(!trigger) {
                var targets=FindObjectsOfType<HanabiTrigger>();
                if(targets.Length==1)trigger=targets[0];
            }
            Undo.undoRedoPerformed+=OnUndo;
            if(!source)source=Deployment.SourceFor(trigger);
            Load(source?source:AssetDatabase.LoadAssetAtPath<ShellPreset>(Examples.Sample));
        }
        void OnDisable()
        {
            Undo.undoRedoPerformed-=OnUndo;
            so?.Dispose();so=null;
            DisposeModel();
            preview?.Cleanup();preview=null;
        }
        void DisposeModel()
        {
            model?.Dispose();model=null;mask=null;
        }
        void Load(ShellPreset preset)
        {
            bool changed=source!=preset;
            so?.Dispose();
            DisposeModel();
            source=preset;
            so=source?new SerializedObject(source):null;
            isSample=source && Authoring.IsSample(AssetDatabase.GetAssetPath(source));
            unlock=false;solo=false;running=false;hideSmoke=false;route=0;scroll=Vector2.zero;
            gallery=false;node=0;advanced=false;
            if(changed && source) {selected=0;tab=0;time=source.ascent+1.93f;group=instance=section=0;}
            Schedule();
        }
        void OnUndo()
        {
            if(!source)return;
            if(so==null || so.targetObject!=source)Load(source);
            else Schedule();
        }
        void Schedule()
        {
            selected=Mathf.Clamp(selected,0,Math.Max(0,Count-1));
            if(Count<2)solo=false;
            observedKey=source?Deployment.Key(source):null;
            bakedPath=source?Deployment.PathFor(source):null;
            actionError=error=null;
            dirty=source;
            refreshAt=EditorApplication.timeSinceStartup+.14;
            Repaint();
        }
        void OnFocus()
        {
            if(source && observedKey!=Deployment.Key(source))Schedule();
        }
        void OnInspectorUpdate()
        {
            if(source && !dirty && observedKey!=Deployment.Key(source))Schedule();
        }
        void Rebuild()
        {
            dirty=false;
            error=Authoring.Validate(source);
            if(error==null) {
                try {
                    var next=ShellBaker.Generate(source);
                    DisposeModel();
                    model=next;
                    mask=new PreviewLayers(model.mesh,source.competition);
                    height=source.height;haze=source.haze;
                    competition=source.competition;
                    routes=competition?Flight.Count(source):1;
                    route%=routes;
                    mask.Show(solo?selected:-1);
                    time=Mathf.Clamp(time,0,model.duration);
                } catch(Exception ex) {error=ex.Message;}
            }
            if(error!=null)running=false;
            Repaint();
        }
        void Update()
        {
            double now=EditorApplication.timeSinceStartup;
            if(dirty && now>=refreshAt && source)Rebuild();
            if(running && source && model!=null) {
                float next=time+(float)(now-last)*Rates[rate];
                if(next>=model.duration)route=(route+1)%routes;
                time=next%model.duration;
                Repaint();
            }
            last=now;
        }
        void Seek(float value)
        {
            running=false;
            time=Mathf.Clamp(value,0,model?.duration??12);
            Repaint();
        }
        void DrawPreview(Rect rect)
        {
            if(Event.current.type!=EventType.Repaint || rect.width<2 || rect.height<2)return;
            if(model==null) {EditorGUI.DrawRect(rect,new Color(.02f,.03f,.06f));return;}
            if(preview==null)preview=new PreviewRenderUtility();
            preview.BeginPreview(rect,GUIStyle.none);
            Camera c=preview.camera;
            c.clearFlags=CameraClearFlags.SolidColor;
            c.backgroundColor=new Color(.009f,.014f,.032f);
            c.nearClipPlane=.1f;c.farClipPlane=1800;c.fieldOfView=54;
            c.transform.position=angle==2?new Vector3(-260,1.6f,0):new Vector3(0,1.6f,angle==1?-416:-224);
            c.transform.LookAt(Vector3.up*(height*.78f));
            model.material.SetFloat("_Age",time);
            if(competition)model.material.SetFloat("_Route",route);
            model.material.SetFloat("_Haze",hideSmoke?0:haze);
            preview.DrawMesh(model.mesh,Matrix4x4.identity,model.material,0);
            c.Render();
            GUI.DrawTexture(rect,preview.EndPreview(),ScaleMode.StretchToFill,false);
            ObservePreview(rect);
            string mode=error!=null?"上次有效预览":dirty?"正在更新":solo?"独显  ·  "+Authoring.LayerName(selected):"全部花层";
            var label=new GUIStyle(EditorStyles.whiteMiniLabel){fontSize=12};
            GUI.Label(new Rect(rect.x+10,rect.y+7,rect.width-16,20),mode+(hideSmoke?"   /   已关雾":""),label);
            float t=time-model.material.GetFloat("_Ascent");
            GUI.Label(new Rect(rect.x+10,rect.yMax-25,rect.width-16,20),
                (t<0?"距开花  ":"开花后  ")+Mathf.Abs(t).ToString("0.00")+" s",label);
        }

        void Transport(bool wide)
        {
            using(new EditorGUILayout.HorizontalScope()) {
                angle=GUILayout.Toolbar(angle,Angles,GUILayout.MaxWidth(194));
                GUILayout.FlexibleSpace();
                if(source.competition && source.varyFlight && GUILayout.Button("路线 "+(route+1)+" / "+Flight.Variants+" ›",EditorStyles.miniButton))
                    route=(route+1)%Flight.Variants;
                hideSmoke=GUILayout.Toggle(hideSmoke,"预览关雾",EditorStyles.miniButton);
            }
            var plan=CurrentPlan();
            bool expanded=tab==5 && plan!=null;
            float trackHeight=20+18*Mathf.Min(8,expanded?1+source.branches.Length:Count);
            float maxHeight=wide?Mathf.Min(position.height-213-trackHeight,(position.width-430)*.94f):Mathf.Clamp(position.height*.265f,142,320);
            DrawPreview(GUILayoutUtility.GetRect(10,Mathf.Max(130,maxHeight),GUILayout.ExpandWidth(true)));
            using(new EditorGUILayout.HorizontalScope()) {
                float end=model?.duration??12;
                EditorGUI.BeginChangeCheck();
                var next=GUILayout.HorizontalSlider(time,0,end);
                if(EditorGUI.EndChangeCheck())Seek(next);
                GUILayout.Label($"{time:0.00} / {end:0.00} s",EditorStyles.miniLabel,GUILayout.Width(99));
            }
            using(new EditorGUILayout.HorizontalScope()) {
                if(GUILayout.Button(running?"暂停":"播放",GUILayout.Width(59))) {
                    running=!running;last=EditorApplication.timeSinceStartup;
                    if(running && time>=(model?.duration??12))time=0;
                }
                if(GUILayout.Button("重置")){Seek(0);route=0;}
                if(GUILayout.Button("前一帧"))Seek(time-1f/60);
                if(GUILayout.Button("后一帧"))Seek(time+1f/60);
                rate=EditorGUILayout.Popup(rate,Speeds,GUILayout.Width(72));
            }
            using(new EditorGUILayout.HorizontalScope()) {
                void Jump(string name,float offset) {
                    if(GUILayout.Button(name,EditorStyles.miniButton))Seek(source.ascent+offset);
                }
                Jump("开花",.08f);Jump("展开",1.13f);Jump("分层",1.93f);
                var l=Count>0?source.layers[selected]:null;
                if(expanded) {
                    var child=plan.Find(e=>e.group==group && e.number==instance+1)??plan[Count];
                    Jump("组内变色",child.open+child.layer.life*child.layer.second);
                } else Jump("变色",l==null?1:l.form.delay+l.life*(source.competition?l.second:l.change));
                float fade=l==null?3:l.form.delay+l.life*.94f;
                if(plan!=null)foreach(var item in plan)fade=Mathf.Max(fade,item.open+item.layer.life*.94f);
                Jump("收光",fade);
            }
            if(wide) {
                GUILayout.Space(4);
                if(Count>=1 && Count<=8) {
                    var box=EditorGUILayout.GetControlRect(false,trackHeight);
                    if(expanded)CascadeTracks(box,plan);
                    else DrawTracks(box);
                }
                int total=0;
                if(plan!=null)foreach(var item in plan)total+=item.layer.count;
                else if(source.layers!=null)foreach(var layer in source.layers)total+=layer?.count??0;
                string label=plan!=null?$"主花 {Count} 层  +  {plan.Count-Count} 朵子花":$"{Count} 层";
                EditorGUILayout.LabelField($"{label}    /    {total:N0} 颗主星    /    {source.height:0.#} 米    /    升空 {source.ascent:0.00} 秒",EditorStyles.centeredGreyMiniLabel);
            }
        }
        // Secondary scale starts at the break. Each row uses its own lifetime.
        void DrawTracks(Rect box)
        {
            float end=.5f;
            foreach(var l in source.layers)if(l!=null)end=Mathf.Max(end,l.life+l.form.delay);
            var tracks=new Rect(box.x+59,box.y+20,box.width-70,box.height-20);
            ObserveTracks(tracks);
            var e=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive,box);
            if(e.type==EventType.MouseDown && e.button==0 && tracks.Contains(e.mousePosition)) {
                GUIUtility.hotControl=id;
                SelectLayer(Mathf.Clamp((int)((e.mousePosition.y-tracks.y)/18),0,Count-1));
            }
            if(GUIUtility.hotControl==id) {
                if(e.type==EventType.MouseDown || e.type==EventType.MouseDrag) {
                    Seek(source.ascent+end*Mathf.InverseLerp(tracks.x,tracks.xMax,e.mousePosition.x));
                    e.Use();
                } else if(e.type==EventType.MouseUp) {GUIUtility.hotControl=0;e.Use();}
            }
            EditorGUIUtility.AddCursorRect(tracks,MouseCursor.SlideArrow);
            if(e.type!=EventType.Repaint)return;
            GUI.Label(new Rect(box.x+3,box.y,56,18),"开花后",EditorStyles.miniBoldLabel);
            float X(float age)=>tracks.x+tracks.width*age/end;
            for(int tick=0;tick<end-.28f;tick++)
                GUI.Label(new Rect(X(tick),box.y,38,18),tick+" s",EditorStyles.miniLabel);
            GUI.Label(new Rect(tracks.xMax-38,box.y,47,18),end.ToString("0.00")+" s",EditorStyles.miniLabel);
            for(int i=0;i<Count;i++) {
                var layer=source.layers[i];
                if(layer==null)continue;
                float y=tracks.y+18*i;
                GUI.Label(new Rect(box.x+3,y-2,56,18),Authoring.LayerName(i),i==selected?EditorStyles.miniBoldLabel:EditorStyles.miniLabel);
                EditorGUI.DrawRect(new Rect(tracks.x,y,tracks.width,14),new Color(0,0,0,.32f));
                void Span(float a,float b,Color color) {
                    if(b<=a)return;
                    color.a=i==selected?1:.7f;
                    EditorGUI.DrawRect(new Rect(X(layer.form.delay+a*layer.life),y+1,
                        Mathf.Max(0,tracks.width*(b-a)*layer.life/end-1),12),color);
                }
                Span(0,layer.change,layer.start);
                if(source.competition) {
                    Span(layer.change,layer.second,layer.reveal);
                    Span(layer.second,layer.third,layer.end);
                    Span(layer.third,1,layer.finale);
                } else Span(layer.change,1,layer.end);
            }
            float t=time-source.ascent;
            if(t>=0 && t<=end) {
                EditorGUI.DrawRect(new Rect(X(t)-2,tracks.y-2,4,tracks.height),new Color(0,0,0,.55f));
                EditorGUI.DrawRect(new Rect(X(t)-1,tracks.y-2,2,tracks.height),Color.white);
            }
        }
        void Library()
        {
            var menu=new GenericMenu();
            var paths=Array.ConvertAll(AssetDatabase.FindAssets("t:ShellPreset",new[]{"Assets"}),AssetDatabase.GUIDToAssetPath);
            Array.Sort(paths,StringComparer.OrdinalIgnoreCase);
            foreach(string path in paths) {
                var preset=AssetDatabase.LoadAssetAtPath<ShellPreset>(path);
                if(!preset)continue;
                string label=Authoring.IsSample(path)?
                    "样例/"+preset.name:"我的预设/"+Path.ChangeExtension(path.Substring(7),null);
                menu.AddItem(new GUIContent(label),source==preset,()=>Load(preset));
            }
            if(paths.Length==0)menu.AddDisabledItem(new GUIContent("未找到花火预设"));
            menu.ShowAsContext();
        }

        void Header()
        {
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar)) {
                if(GUILayout.Button(gallery?"返回":"花型图鉴",EditorStyles.toolbarButton,GUILayout.Width(68))) {
                    gallery=!gallery;running=false;GUIUtility.ExitGUI();
                }
                if(GUILayout.Button("预设库",EditorStyles.toolbarDropDown,GUILayout.Width(76)))Library();
                var next=(ShellPreset)EditorGUILayout.ObjectField(source,typeof(ShellPreset),false,GUILayout.MinWidth(90));
                if(next!=source) {Load(next);GUIUtility.ExitGUI();}
                if(!source)return;
                if(position.width>525 && GUILayout.Button("定位",EditorStyles.toolbarButton,GUILayout.Width(43)))EditorGUIUtility.PingObject(source);
                if(GUILayout.Button("另存副本",EditorStyles.toolbarButton,GUILayout.Width(72))) {
                    var path=EditorUtility.SaveFilePanelInProject("另存花火预设",source.name+" 副本","asset","请选择新文件名");
                    if(!string.IsNullOrEmpty(path)) {
                        try {
                            var copy=Authoring.Copy(source,path);
                            Load(copy);
                            EditorGUIUtility.PingObject(copy);
                        } catch(IOException ex) {actionError=ex.Message;}
                        GUIUtility.ExitGUI();
                    }
                }
                using(new EditorGUI.DisabledScope(Locked)) {
                    if(GUILayout.Button(EditorUtility.IsDirty(source)?"保存 *":"保存",EditorStyles.toolbarButton,GUILayout.Width(53))) {
                        AssetDatabase.SaveAssetIfDirty(source);
                        ShowNotification(new GUIContent("已保存预设"));
                    }
                }
                if(position.width>760 && GUILayout.Button("进入花火工坊",EditorStyles.toolbarButton,GUILayout.Width(89))) {
                    ShowWindow.FromStyle(source);GUIUtility.ExitGUI();
                }
            }
        }

        void SelectLayer(int index)
        {
            selected=index;
            if(!dirty && error==null)mask?.Show(solo?selected:-1);
            Repaint();
        }
        void LayerRow(int index,ShellPreset.Layer l)
        {
            var rect=EditorGUILayout.GetControlRect(false,25);
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none))SelectLayer(index);
            if(Event.current.type!=EventType.Repaint)return;
            bool active=selected==index;
            var ink=EditorGUIUtility.isProSkin?new Color(.97f,.73f,.43f):new Color(.6f,.33f,.08f);
            if(active) {
                EditorGUI.DrawRect(rect,new Color(ink.r,ink.g,ink.b,.14f));
                EditorGUI.DrawRect(new Rect(rect.x,rect.y,3,rect.height),ink);
            }
            GUI.Label(new Rect(rect.x+9,rect.y+3,61,19),Authoring.LayerName(index),active?EditorStyles.boldLabel:EditorStyles.label);
            if(l==null)return;
            int n=source.competition?4:2;
            float w=Mathf.Clamp((rect.width-233)/n,12,32);
            for(int k=0;k<n;k++){
                Color c=k==0?l.start:n==2?l.end:k==1?l.reveal:k==2?l.end:l.finale;
                c.a=1;
                EditorGUI.DrawRect(new Rect(rect.x+73+k*w,rect.y+7,w-2,11),c);
            }
            GUI.Label(new Rect(rect.xMax-150,rect.y+3,149,19),
                $"{l.radius:0.#} m    /    {l.life:0.00} s    /    {l.count} 星",EditorStyles.miniLabel);
        }

        void Layers()
        {
            var array=so.FindProperty("layers");
            using(new EditorGUILayout.HorizontalScope()) {
                GUILayout.Label("从外到内    "+Count+" / 8",EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                using(new EditorGUI.DisabledScope(Count<2 || error!=null)) {
                    bool toggle=GUILayout.Toggle(solo,"仅看选中层",EditorStyles.miniButton);
                    if(toggle!=solo){solo=toggle;SelectLayer(selected);}
                }
            }
            for(int i=0;i<Count;i++)LayerRow(i,source.layers[i]);
            using(new EditorGUI.DisabledScope(Locked)) {
                if(Count==0) {
                    if(GUILayout.Button("添加外轮")) {
                        Undo.RecordObject(source,"添加外轮");
                        source.layers=new[]{new ShellPreset.Layer(1,320,76,.48f,Color.white,Color.red)};
                        EditorUtility.SetDirty(source);
                        so.Update();Schedule();
                    }
                    return;
                }
                using(new EditorGUILayout.HorizontalScope()) {
                    using(new EditorGUI.DisabledScope(Count>=8))
                        if(GUILayout.Button("复制一层"))selected=Authoring.Duplicate(array,selected);
                    using(new EditorGUI.DisabledScope(selected<1))
                        if(GUILayout.Button("上移")) {array.MoveArrayElement(selected,selected-1);selected--;}
                    using(new EditorGUI.DisabledScope(selected>=array.arraySize-1))
                        if(GUILayout.Button("下移")) {array.MoveArrayElement(selected,selected+1);selected++;}
                    using(new EditorGUI.DisabledScope(array.arraySize<=1))
                        if(GUILayout.Button("删除层") && EditorUtility.DisplayDialog("删除花层","删除"+Authoring.LayerName(selected)+"？可用撤销恢复。","删除","取消")) {
                            array.DeleteArrayElementAtIndex(selected);
                            selected=Mathf.Min(selected,array.arraySize-1);
                            if(array.arraySize==1)solo=false;
                        }
                }
            }
            if(source.competition && source.layers[selected]!=null) {
                string pattern=Patterns.Names[(int)source.layers[selected].form.shape];
                if(GUILayout.Button("本层造型   ·   "+pattern+"     ›     更改形状与运动")) {tab=1;scroll=Vector2.zero;}
            }
            HanabiFields.Layer(array.GetArrayElementAtIndex(selected),source,t=>Seek(source.ascent+source.layers[selected].form.delay+t),ref advanced,Locked);
        }
        void Inspector()
        {
            int next=GUILayout.Toolbar(tab,Tabs,GUILayout.Height(25));
            if(tab!=next){
                if(tab==3 && (next==0 || next==1) && time<source.ascent && Count>0)
                    Seek(source.ascent+source.layers[selected].form.delay+source.layers[selected].life*.46f);
                tab=next;scroll=Vector2.zero;GUI.FocusControl(null);
                if(tab==5 && solo){solo=false;SelectLayer(selected);}
            }
            if(isSample) {
                using(new EditorGUILayout.HorizontalScope()) {
                    if(Locked && GUILayout.Button("用此样例新建",GUILayout.Width(120))) {
                        float at=time;
                        Load(Authoring.StartDesign(source));
                        time=at;tab=next;
                        ShowNotification(new GUIContent("已新建至 Assets/HanabiDesigns"));
                        GUIUtility.ExitGUI();
                    }
                    GUILayout.Label(Locked?"样例只读":"正在编辑样例原件",EditorStyles.miniLabel);
                    GUILayout.FlexibleSpace();
                    unlock=GUILayout.Toggle(unlock,"编辑原件",EditorStyles.miniButton);
                }
            }
            using(var view=new EditorGUILayout.ScrollViewScope(scroll)) {
                scroll=view.scrollPosition;
                float old=EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth=123;
                try {
                    so.Update();
                    if(tab==0)Layers();
                    else if(tab==1)ShapeEditor();
                    else if(tab==3)RouteEditor();
                    else if(tab==5)CascadeEditor();
                    else using(new EditorGUI.DisabledScope(Locked))HanabiFields.Globals(so,tab-1);
                    if(so.ApplyModifiedProperties())Schedule();
                } finally {EditorGUIUtility.labelWidth=old;}
            }
        }

        void DeploymentBar()
        {
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox)) {
                using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode)) {
                    using(new EditorGUILayout.HorizontalScope()) {
                        GUILayout.Label("场景触发器",GUILayout.Width(78));
                        var next=(HanabiTrigger)EditorGUILayout.ObjectField(trigger,typeof(HanabiTrigger),true);
                        if(next!=trigger) {trigger=next;actionError=null;}
                        if(trigger && GUILayout.Button("载入场景预设",GUILayout.Width(112))) {
                            var bound=Deployment.SourceFor(trigger);
                            if(bound){Load(bound);GUIUtility.ExitGUI();}
                            else ShowNotification(new GUIContent("未找到场景绑定的源预设"));
                        }
                        if(!trigger && GUILayout.Button("放到世界原点",GUILayout.Width(113))) {
                            trigger=Deployment.Create(new Vector3(0,1,-2),Vector3.zero);
                            Selection.activeObject=trigger.gameObject;
                        }
                    }
                    bool valid=trigger && !EditorUtility.IsPersistent(trigger) && trigger.firework &&
                        trigger.gameObject.scene==trigger.firework.gameObject.scene &&
                        trigger.firework.GetComponent<MeshFilter>();
                    bool baked=valid && AssetDatabase.GetAssetPath(trigger.firework.sharedMaterial)==bakedPath;
                    string state=!trigger?"未选择场景目标":!valid?"请检查场景与发射点":dirty?"正在刷新预览":
                        error!=null?"请先修复参数":baked?"已烘焙到场景":"待烘焙 · 保留旧结果";
                    using(new EditorGUILayout.HorizontalScope()) {
                        GUILayout.Label(state,EditorStyles.miniLabel);
                        GUILayout.FlexibleSpace();
                        using(new EditorGUI.DisabledScope(!valid || dirty || model==null || error!=null)) {
                            if(GUILayout.Button("烘焙全部花层并更新场景",GUILayout.Width(198),GUILayout.Height(25))) {
                                if(observedKey!=Deployment.Key(source)){Schedule();return;}
                                try {
                                    AssetDatabase.SaveAssetIfDirty(source);
                                    Deployment.Bake(source,trigger);
                                    actionError=null;
                                    ShowNotification(new GUIContent("已更新全部花层，请保存场景"));
                                } catch(Exception ex) {actionError=ex.Message;}
                            }
                        }
                    }
                }
                if(!string.IsNullOrEmpty(error??actionError))
                    EditorGUILayout.HelpBox(error??actionError,MessageType.Error);
            }
        }

        void OnGUI()
        {
            Header();
            if(gallery){Gallery();return;}
            if(!source) {
                EditorGUILayout.HelpBox("从预设库选择一发花火，或从项目窗口拖入预设。",MessageType.Info);
                if(GUILayout.Button("载入三重芯变色菊"))Load(ShowExample.Style(0));
                return;
            }
            if(so==null || so.targetObject!=source)Load(source);
            using(new EditorGUILayout.VerticalScope(GUILayout.ExpandHeight(true))) {
                if(position.width>=855) {
                    using(new EditorGUILayout.HorizontalScope(GUILayout.ExpandHeight(true))) {
                        float right=Mathf.Clamp(position.width*.41f,392,500);
                        using(new EditorGUILayout.VerticalScope(GUILayout.Width(position.width-right-14))) {
                            Transport(true);
                            GUILayout.FlexibleSpace();
                        }
                        using(new EditorGUILayout.VerticalScope(GUILayout.Width(right)))Inspector();
                    }
                } else {
                    Transport(false);
                    Inspector();
                }
                DeploymentBar();
                ObserveWindow();


            }
        }
    }
}
