using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Hanabi
{
    public sealed partial class ShowWindow
    {
        static readonly string[] Pages={"烟花样式","演出时间轴","发射位置","放入地图"};
        static readonly Color PanelColor=new Color(.107f,.129f,.162f),Muted=new Color(.69f,.755f,.825f);
        [SerializeField] int page;
        [SerializeField] ShellPreset pattern;
        HanabiWindow bench;
        readonly List<ShellPreset> library=new List<ShellPreset>();
        readonly Dictionary<ShellPreset,Texture2D> photos=new Dictionary<ShellPreset,Texture2D>();
        readonly Dictionary<ShellPreset,int> bookSlots=new Dictionary<ShellPreset,int>();
        Rect chinaTab,chinaShowButton,newTab;
        static readonly string[] CatalogTabs={"推荐","新作","国风","我的","全部"};
        static readonly int[] CatalogOrder={0,4,3,1,2};
        readonly List<int> visible=new List<int>();
        string lastFilter;
        int lastCatalog=-1;
        void FilterLibrary(){
            if(lastCatalog==catalog && lastFilter==search)return;
            visible.Clear();lastFilter=search;lastCatalog=catalog;
            for(int i=0;i<library.Count;i++) {
                var s=library[i];if(!s)continue;
                bool listed=bookSlots.TryGetValue(s,out int slot),china=listed && slot>=StyleBook.ChinaStart;
                bool recent=china && slot>=StyleBook.ChinaStart+ChinaStyles.NewStart;
                bool sample=listed || Authoring.IsSample(AssetDatabase.GetAssetPath(s));
                if(catalog==0 && !listed && !(sample && s.branches.Length>0) || catalog==3 && !china ||
                   catalog==4 && !recent || catalog==1 && sample)continue;
                var terms=china?s.name+" 国风 "+(recent?"新作 ":"")+ChinaStyles.Book[slot-StyleBook.ChinaStart].hint:s.name=="Hibana"?"三重芯菊 Hibana":s.name;
                if(terms.IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0)visible.Add(i);
            }
        }
        ShowScore chinaSample;
        readonly Dictionary<ShellPreset,Texture2D> localThumbs=new Dictionary<ShellPreset,Texture2D>();
        void ForgetThumbs(){
            foreach(var tex in localThumbs.Values)if(tex)DestroyImmediate(tex);
            localThumbs.Clear();
        }
        void CreateThumb(ShellPreset s) {
            localThumbs[s]=null;
            if(Authoring.Validate(s)!=null)return;
            try {
                using(var product=ShellBaker.Generate(s)) {
                    if(preview==null)preview=new PreviewRenderUtility();
                    preview.BeginPreview(new Rect(0,0,160,160),GUIStyle.none);
                    var cam=preview.camera;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Ink;
                    cam.nearClipPlane=.1f;cam.farClipPlane=2000;cam.fieldOfView=52;
                    var center=Vector3.up*(s.height-6);
                    if(product.show){
                        var point=product.show.GetPixel(300,72);
                        center+=new Vector3(point.r,0,point.b);
                    }
                    cam.transform.position=center+new Vector3(0,-82,-195);cam.transform.LookAt(center);
                    product.material.SetFloat("_Age",s.ascent+(s.branches.Length>0?2.22f:1.34f));
                    preview.DrawMesh(product.mesh,Matrix4x4.identity,product.material,0);
                    cam.Render();
                    var rendered=preview.EndPreview() as RenderTexture;
                    if(!rendered)return;
                    var old=RenderTexture.active;
                    try {
                        RenderTexture.active=rendered;
                        var t=new Texture2D(rendered.width,rendered.height,TextureFormat.RGB24,false){hideFlags=HideFlags.HideAndDontSave};
                        localThumbs[s]=t;t.ReadPixels(new Rect(0,0,t.width,t.height),0,0);t.Apply();
                    }finally{RenderTexture.active=old;}
                }
            }catch(ArgumentException){ /* A work in progress remains selectable for repair. */ }
        }
        Vector2 libraryOffset;
        string search="",styleMessage;
        int catalog;
        bool editingCue;
        float? insertTime;
        Rect useButton,copyButton,navMap,navTime,styleNav,goMap,primaryExample,changeButton,previewArea;
        Rect[] styleTiles;
        Rect formationBar,navPlace,deployButton;
        internal static void FromStyle(ShellPreset preset) {
            var w=GetWindow<ShowWindow>("花火工坊");
            w.StartStyle(false);w.Pick(preset);w.Focus();
        }
        string initial;
        void StartStudio() {
            titleContent=new GUIContent("花火工坊");
            Catalog();
            if(!bench)bench=CreateInstance<HanabiWindow>();
            bench.embedded=true;bench.hideFlags=HideFlags.HideAndDontSave;
            Pick(pattern?pattern:Selected?.shell?Selected.shell:ShowExample.Style(0));
        }
        void CloseStudio() {
            CloseBoard();
            ForgetThumbs();
            if(bench){
                var d=bench.Draft;
                DestroyImmediate(bench);bench=null;
                if(d && !EditorUtility.IsPersistent(d))DestroyImmediate(d);
            }
        }
        void Catalog() {
            lastCatalog=-1;
            library.Clear();photos.Clear();bookSlots.Clear();
            chinaSample=ChinaShow.Sample;
            for(int i=0;i<StyleBook.Names.Length;i++){
                var s=ShowExample.Style(i);if(!s)continue;
                library.Add(s);bookSlots[s]=i;
                var pic=AssetDatabase.LoadAssetAtPath<Texture2D>(StyleBook.Thumb(i));
                if(pic)photos[s]=pic;
            }
            foreach(var guid in AssetDatabase.FindAssets("t:ShellPreset",new[]{"Assets"})) {
                var p=AssetDatabase.LoadAssetAtPath<ShellPreset>(AssetDatabase.GUIDToAssetPath(guid));
                if(p && !library.Contains(p))library.Add(p);
            }
            styleTiles=new Rect[library.Count];
        }
        void Pick(ShellPreset s) {
            if(!s || !bench)return;
            pattern=s;initial=Deployment.Key(s);
            bench.PrepareDraft(s,bookSlots.TryGetValue(s,out var slot)?slot:-1);
            styleMessage=null;GUI.FocusControl(null);Repaint();
        }
        void Navigate(int tab) {
            if(tab==page)return;
            if(page==0 && bench)bench.PauseDraft();
            playing=false;handles=false;scroll=Vector2.zero;
            if(tab==0)Catalog();
            if(tab==2){view=3;heldFrame=null;}
            else if(view==3)view=0;
            page=tab;
            GUI.FocusControl(null);Repaint();SceneView.RepaintAll();
        }
        void StartStyle(bool replace,float? at=null){
            editingCue=replace && Selected!=null;insertTime=at;
            Navigate(0);
            if(editingCue && Selected.shell)Pick(Selected.shell);
        }
        void PersistDraft(string newName=null) {
            var d=bench.Draft;
            if(!d || EditorUtility.IsPersistent(d))return;
            const string dir="Assets/HanabiDesigns";
            if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder("Assets","HanabiDesigns");
            string stem=newName??(pattern.name=="Hibana"?"三重芯菊":pattern.name);
            int suffix=stem.LastIndexOf(" 设计",StringComparison.Ordinal);
            if(suffix>0 && (suffix+3==stem.Length || int.TryParse(stem.Substring(suffix+3),out _)))stem=stem.Substring(0,suffix);
            string path=AssetDatabase.GenerateUniqueAssetPath(dir+"/"+stem+" 设计.asset");
            d.name=System.IO.Path.GetFileNameWithoutExtension(path);
            d.hideFlags=HideFlags.None;
            AssetDatabase.CreateAsset(d,path);
            if(!EditorUtility.IsPersistent(d))throw new InvalidOperationException("保存未成功，请检查 Assets/HanabiDesigns。");
            pattern=d;styleMessage="新样式已保存  /  "+path;initial=Deployment.Key(d);
            Catalog();
        }
        void CommitStyle(bool replace){
            if(bench.Updating || bench.Problem!=null)return;
            if(!score || Locked && !replace)CreateScore(false);
            else if(Locked) {
                int current=index;CreateScore(true);Choose(current);
            }
            var d=bench.Draft;
            var item=EditorUtility.IsPersistent(d)?d:pattern;
            AssetDatabase.SaveAssetIfDirty(item);
            if(replace && Selected!=null) {
                Revise("应用到选中片段",()=>Selected.shell=item);
            } else {
                float start=insertTime??(Count==0?0:Mathf.Ceil(End*10f)*.1f);
                Add(item,start);
            }
            AssetDatabase.SaveAssetIfDirty(score);
            editingCue=false;insertTime=null;
            Pick(item);Navigate(1);Refresh(true);
            Seek(Selected.Burst+(item.branches.Length==0?1.26f:2.12f));
            Fit();message=replace?"已更新当前片段，其余片段保持原样。":"已加入演出。拖动下方色块改时间，或点「发射位置」移动它。";
        }

        static bool Button(Rect r,string title,bool primary=false,bool chosen=false) {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type==EventType.Repaint) {
                bool hover=r.Contains(Event.current.mousePosition);
                var bg=primary?Gold:chosen?new Color(.15f,.31f,.41f):new Color(.18f,.213f,.265f);
                if(hover && GUI.enabled)bg=Color.Lerp(bg,Color.white,.12f);
                EditorGUI.DrawRect(r,GUI.enabled?bg:Color.Lerp(PanelColor,bg,.25f));
                Text(r,title,!GUI.enabled?Muted:primary?Ink:chosen?Blue:Color.white,12,primary || chosen,TextAnchor.MiddleCenter);
                if(chosen)EditorGUI.DrawRect(new Rect(r.x,r.yMax-2,r.width,2),Blue);
            }
            return hit;
        }
        void Navigation(float w) {
            EditorGUI.DrawRect(new Rect(0,0,w,49),Ink);
            Text(new Rect(15,0,100,48),"花火工坊",Gold,16,true);
            float width=w>=1060?124:102;
            for(int i=0;i<Pages.Length;i++){
                var r=new Rect(108+i*(width+3),8,width,33);
                if(i==0)styleNav=r;if(i==1)navTime=r;if(i==2)navMap=r;if(i==3)navPlace=r;
                if(Button(r,(i+1)+"   "+Pages[i],false,page==i)){
                    if(i==0 && page!=0)StartStyle(false);else Navigate(i);
                    GUIUtility.ExitGUI();
                }
            }
            float x=w-316;
            if(Button(new Rect(x,10,81,29),"新建演出")){CreateScore(false);editingCue=false;insertTime=null;Navigate(0);GUIUtility.ExitGUI();}
            primaryExample=new Rect(x+85,10,87,29);
            if(Button(primaryExample,"看完整示例")){Load(ShowExample.Sample);Navigate(1);Seek(12.9f);GUIUtility.ExitGUI();}
            if(Button(new Rect(x+176,10,66,29),"打开")) {
                var menu=new GenericMenu();
                foreach(var id in AssetDatabase.FindAssets("t:ShowScore",new[]{"Assets"})){
                    var item=AssetDatabase.LoadAssetAtPath<ShowScore>(AssetDatabase.GUIDToAssetPath(id));
                    if(item)menu.AddItem(new GUIContent(item.name),item==score,()=>{Load(item);Navigate(1);});
                }
                menu.ShowAsContext();
            }
            using(new EditorGUI.DisabledScope(page==0?bench==null || bench.Updating || bench.Problem!=null:!score || Locked))
            if(Button(new Rect(x+246,10,60,29),page==0?"存样式":"存演出")) {
                if(page==0){
                    if(!EditorUtility.IsPersistent(bench.Draft))PersistDraft();
                    AssetDatabase.SaveAssetIfDirty(bench.Draft);Catalog();ShowNotification(new GUIContent("已保存 "+bench.Draft.name));return;
                }
                AssetDatabase.SaveAssetIfDirty(score);message="已保存节目单  /  "+score.name;
                ShowNotification(new GUIContent(message));
            }
        }

        void Cards(Rect r) {
            EditorGUI.DrawRect(r,PanelColor);
            Text(new Rect(r.x+10,r.y+6,r.width-20,25),"选一个样式",Color.white,14,true);
            if(GUI.Button(new Rect(r.xMax-51,r.y+7,42,22),"刷新")){ForgetThumbs();Catalog();}
            Rect tabs=new Rect(r.x+8,r.y+36,r.width-16,23);
            chinaTab=new Rect(tabs.x+tabs.width*.4f,tabs.y,tabs.width*.2f,tabs.height);
            newTab=new Rect(tabs.x+tabs.width*.2f,tabs.y,tabs.width*.2f,tabs.height);
            int next=CatalogOrder[GUI.Toolbar(tabs,Array.IndexOf(CatalogOrder,catalog),CatalogTabs)];
            if(next!=catalog){catalog=next;libraryOffset=Vector2.zero;search="";GUI.FocusControl(null);}
            string q=EditorGUI.TextField(new Rect(r.x+8,r.y+66,r.width-16,21),search,EditorStyles.toolbarSearchField);
            if(q!=search){search=q;libraryOffset=Vector2.zero;}
            FilterLibrary();
            drawButton=new Rect(r.x+8,r.y+94,r.width-16,30);
            if(catalog==3 && chinaSample) {
                chinaShowButton=drawButton;
                if(Button(chinaShowButton,"试看 · 花满湘江",true)){
                    Load(chinaSample);Navigate(1);Seek(0);Play();GUIUtility.ExitGUI();
                }
            } else if(Button(drawButton,"＋  自己画烟花",false,true)){OpenBoard(true);GUIUtility.ExitGUI();}
            var list=new Rect(r.x+5,r.y+132,r.width-10,r.height-138);
            int columns=r.width<169?1:2;
            float width=(list.width-16)/columns;
            float h=Mathf.Min(118,width+17);
            if(Event.current.type==EventType.Repaint && GUIUtility.hotControl==0){
                int first=Mathf.Max(0,(int)(libraryOffset.y/h))*columns;
                int end=Mathf.Min(visible.Count,first+columns*(1+Mathf.CeilToInt(list.height/h)));
                for(int k=first;k<end;k++){
                    var candidate=library[visible[k]];
                    if(!candidate || photos.ContainsKey(candidate) || localThumbs.ContainsKey(candidate))continue;
                    CreateThumb(candidate);Repaint();break;
                }
            }
            if(visible.Count==0)Text(new Rect(list.x+6,list.y,list.width-8,49),"暂无样式，试试「全部」",Muted,11);
            libraryOffset=GUI.BeginScrollView(list,libraryOffset,new Rect(0,0,list.width-16,h*((visible.Count+columns-1)/columns)));
            int choice=-1;
            int startRow=Math.Max(0,(int)(libraryOffset.y/h));
            int lastTile=Math.Min(visible.Count,(startRow+1+Mathf.CeilToInt(list.height/h))*columns);
            for(int k=startRow*columns;k<lastTile;k++){
                int i=visible[k];var s=library[i];
                if(!s){lastCatalog=-1;continue;}
                Rect tile=new Rect(k%columns*width+2,k/columns*h+2,width-4,h-4);
                if(GUI.Button(tile,new GUIContent("",s.name),GUIStyle.none))choice=i;
                if(Event.current.type!=EventType.Repaint)continue;
                styleTiles[i]=new Rect(list.position+tile.position-libraryOffset,tile.size);
                bool active=s==pattern;
                EditorGUI.DrawRect(tile,active?Gold:tile.Contains(Event.current.mousePosition)?Blue:Ink);
                var picture=new Rect(tile.x+2,tile.y+2,tile.width-4,tile.height-25);
                EditorGUI.DrawRect(picture,Ink);
                if((photos.TryGetValue(s,out var img) || localThumbs.TryGetValue(s,out img)) && img)GUI.DrawTexture(picture,img,ScaleMode.ScaleToFit);
                else Text(picture,s.branches.Length>0?"多级子花":s.layers.Length+" 层",Blue,12,true,TextAnchor.MiddleCenter);
                Text(new Rect(tile.x+2,picture.yMax,tile.width-4,22),s.name=="Hibana"?"三重芯菊":s.name,active?Ink:Color.white,11,active,TextAnchor.MiddleCenter);
            }
            GUI.EndScrollView();
            if(choice>=0){Pick(library[choice]);GUIUtility.ExitGUI();}
        }
        void StylePage(float w,float h) {
            if(!bench || !bench.Draft) {Text(new Rect(16,80,w-30,30),"找不到烟花样式，请检查样式资产。",Gold);return;}
            float side=Mathf.Clamp(w*.18f,198,252),right=Mathf.Clamp(w*.305f,345,460);
            float y=59,bottom=h-73;
            Cards(new Rect(9,y,side,bottom-y));
            var tools=new Rect(w-right-9,y,right,bottom-y);
            var stage=new Rect(18+side,y,tools.x-side-27,bottom-y);
            EditorGUI.DrawRect(stage,PanelColor);
            EditorGUI.DrawRect(tools,PanelColor);
            var d=bench.Draft;
            Text(new Rect(stage.x+13,stage.y+6,stage.width-25,28),d.name=="Hibana"?"三重芯菊":d.name,Color.white,15,true);
            string guide=bookSlots.TryGetValue(pattern,out int slot) && slot>=StyleBook.ChinaStart?
                ChinaStyles.Book[slot-StyleBook.ChinaStart].hint:"点击左侧换花，右侧改色。首次修改自动另存。";
            Text(new Rect(stage.x+13,stage.y+34,stage.width-24,23),EditorUtility.IsPersistent(d)?"已另存为独立样式，继续调整会自动保存。":guide,Muted,11);
            previewArea=new Rect(stage.x+10,stage.y+65,stage.width-20,stage.height-75);
            bench.hostOrigin=position.position;
            bench.StudioPreview(previewArea);
            bench.StudioControls(new Rect(tools.x+11,tools.y+11,tools.width-22,tools.height-19));
            if(bench.drawLayer){bench.drawLayer=false;OpenBoard(false);GUIUtility.ExitGUI();}
            if(!EditorUtility.IsPersistent(d) && bench.Updating && Deployment.Key(d)!=initial) {
                try {PersistDraft();}catch(Exception ex){styleMessage=ex.Message;}
            }
            if(EditorUtility.IsPersistent(d) && EditorUtility.IsDirty(d) && !bench.Updating && bench.Problem==null && Event.current.type==EventType.Repaint)
                AssetDatabase.SaveAssetIfDirty(d);
            EditorGUI.DrawRect(new Rect(0,h-63,w,63),Ink);
            bool replace=editingCue && Selected!=null;
            string title=replace?"替换当前片段":Count==0 || Locked?"加入演出并预览":insertTime.HasValue?"在播放头添加":"追加到演出末尾";
            useButton=new Rect(w-200,h-50,187,36);
            using(new EditorGUI.DisabledScope(bench.Problem!=null || bench.Updating)) {
                if(Button(useButton,title+"   ›",true)){CommitStyle(replace);GUIUtility.ExitGUI();}
                if(Button(new Rect(w-330,h-50,121,36),"单独保存样式")) {
                    if(!EditorUtility.IsPersistent(d))PersistDraft();
                    AssetDatabase.SaveAssetIfDirty(d);EditorGUIUtility.PingObject(d);
                    styleMessage="已保存  /  "+AssetDatabase.GetAssetPath(d);Catalog();
                }
            }
            Text(new Rect(14,h-55,w-356,22),replace?"正修改  /  "+Selected.Title:!score || Locked?"下一步   创建自己的演出，保留原样式":"目标演出   /   "+score.name,Gold,13,true);
            Text(new Rect(14,h-32,w-356,23),bench.Problem??styleMessage??"先看绽放效果，点「从头播」看完整升空。更细的设置都在右侧。",bench.Problem==null?Muted:new Color(1,.54f,.4f),11);
        }

        void OnGUI() {
            float w=position.width,h=position.height;
            if(board!=null){DrawBoard(w,h);return;}
            Navigation(w);
            if(page==0)StylePage(w,h);
            else if(!score || Count==0)EmptyShow(w,h);
            else Arrange(w,h);
            Observe();ObserveStudio();
        }
        partial void ObserveStudio();
        void EmptyShow(float w,float h){
            var mid=new Rect(12,61,w-24,h-74);
            EditorGUI.DrawRect(mid,PanelColor);
            float y=h*.38f;
            Text(new Rect(0,y,w,38),"从第一朵烟花开始",Color.white,22,true,TextAnchor.MiddleCenter);
            Text(new Rect(0,y+46,w,24),"选样式 → 加入演出 → 拖动时间和位置 → 放入地图",Muted,13,false,TextAnchor.MiddleCenter);
            if(Button(new Rect(w*.5f-174,y+91,170,37),"选择烟花样式",true)){StartStyle(false);GUIUtility.ExitGUI();}
            if(Button(new Rect(w*.5f+4,y+91,170,37),"看 25 秒完整示例")){Load(ShowExample.Sample);Navigate(1);Seek(12.9f);GUIUtility.ExitGUI();}
            if(bench && bench.Draft && !bench.Updating && bench.Problem==null &&
                Button(new Rect(w*.5f-174,y+136,348,35),"直接加入当前样式    /    "+bench.Draft.name)){
                CommitStyle(false);GUIUtility.ExitGUI();
            }
        }
        void Arrange(float w,float h) {
            var ev=Event.current;
            if(ev.type==EventType.KeyDown && !EditorGUIUtility.editingTextField) {
                if(ev.keyCode==KeyCode.Space){if(view==3)Navigate(1);Play();ev.Use();}
                if(!Locked && ev.keyCode==KeyCode.Delete){Remove();ev.Use();GUIUtility.ExitGUI();}
                if(!Locked && ev.control && ev.keyCode==KeyCode.D){Duplicate();ev.Use();GUIUtility.ExitGUI();}
            }
            Text(new Rect(15,56,w-530,31),score.name+(Locked?"    /    示例只读":EditorUtility.IsDirty(score)?"    *":""),Color.white,15,true);
            Text(new Rect(w-542,56,372,31),Plan==null?"调整下方参数后继续":$"{Count} 个片段      {Plan.shots.Count} 发      最多同时 {Plan.peak} 发      {Stamp(End)}",Blue,12,true,TextAnchor.MiddleRight);
            copyButton=new Rect(w-154,56,144,30);
            if(Button(copyButton,Locked?"用示例新建演出":"复制整场演出",Locked)) {
                int n=index;float t=time;CreateScore(true);Choose(n);Seek(t);GUIUtility.ExitGUI();
            }
            float timeline=page==3?0:Mathf.Clamp(h*.31f,177,327);
            float top=h-timeline-43;
            float right=Mathf.Clamp(w*.31f,332,425);
            var rightBox=new Rect(w-right-9,95,right,top-101);
            var stage=new Rect(9,95,w-right-27,top-134);
            Render(stage);
            Transport(new Rect(stage.x,top-31,stage.width,25));
            EditorGUI.DrawRect(rightBox,PanelColor);
            if(page==3)Place(rightBox);
            else {
                Settings(rightBox);
                Timeline(new Rect(9,top,w-18,timeline));
            }
            string hint=page==1?"拖动色块改点火时间，金色菱形是开花。拖动上方刻度可预览任意一秒。":
                page==2?"蓝点是发射中心，金点是飞行方向。点击下面的色块，可切换要摆放的片段。":
                "演出使用世界坐标。按钮只负责启动，移动按钮不会改变发射位置。";
            EditorGUI.DrawRect(new Rect(0,h-38,w,38),Ink);
            Text(new Rect(12,h-36,w-20,32),error??message??(Locked?"这是演示。先点右上角「用示例新建演出」，就可以直接修改。":hint),
                error!=null?new Color(1,.53f,.39f):message!=null?Gold:Muted,12);
        }

        void Settings(Rect r) {
            var c=Selected;if(c==null)return;
            float x=r.x+11,y=r.y+8,width=r.width-22;
            var pickNames=new string[Count];
            for(int i=0;i<Count;i++)pickNames[i]=$"{i+1:00}    {score.cues[i].Title}    ·    {Stamp(score.cues[i].time)}";
            int n=EditorGUI.Popup(new Rect(x,y+3,width,22),index,pickNames);
            if(n!=index){Choose(n);Seek(Selected.Burst+1);Reveal();GUIUtility.ExitGUI();}
            y+=30;
            changeButton=new Rect(x,y,width*.54f-3,26);
            if(Button(changeButton,"编辑这款烟花")){StartStyle(true);GUIUtility.ExitGUI();}
            using(new EditorGUI.DisabledScope(Locked)) {
                if(Button(new Rect(x+width*.54f,y,width*.46f,26),"换已有样式"))PresetMenu(time,true);
            }
            float old=EditorGUIUtility.labelWidth;
            GUILayout.BeginArea(new Rect(x,y+35,width,r.yMax-y-78));
            try {
                EditorGUIUtility.labelWidth=109;
                using(var sc=new EditorGUILayout.ScrollViewScope(scroll)) {
                    scroll=sc.scrollPosition;
                    var d=c.Copy();
                    using(new EditorGUI.DisabledScope(Locked)) {
                        EditorGUI.BeginChangeCheck();
                        if(page==1){
                            d.label=EditorGUILayout.TextField("片段名",d.label);
                            d.shell=(ShellPreset)EditorGUILayout.ObjectField("烟花样式",d.shell,typeof(ShellPreset),false);
                            GUILayout.Space(6);
                            GUILayout.Label("什么时候放",EditorStyles.boldLabel);
                            using(new EditorGUILayout.HorizontalScope()){
                                d.time=Mathf.Max(0,EditorGUILayout.FloatField("点火（秒）",d.time));
                                if(GUILayout.Button("移到播放头",GUILayout.Width(86)))d.time=time;
                            }
                            if(d.shell)using(new EditorGUILayout.HorizontalScope()){
                                EditorGUI.BeginChangeCheck();
                                float at=EditorGUILayout.FloatField("首发开花（秒）",d.Burst);
                                if(EditorGUI.EndChangeCheck())d.time=Mathf.Max(0,at-d.shell.ascent);
                                using(new EditorGUI.DisabledScope(time<d.shell.ascent))
                                    if(GUILayout.Button("此时开花",GUILayout.Width(86)))d.time=time-d.shell.ascent;
                            }
                        } else {
                            d.pad=EditorGUILayout.Vector3Field("发射中心 · 世界坐标（米）",d.pad);
                            var anchor=(Transform)EditorGUILayout.ObjectField(new GUIContent("取物体坐标","将场景物体拖到右边，复制一次坐标。"),null,typeof(Transform),true);
                            if(anchor && anchor.gameObject.scene.IsValid())d.pad=anchor.position;
                            float limit=60-(d.count>1?Mathf.Abs(d.fan)*.5f:0);
                            d.tilt=EditorGUILayout.Slider("倾角（°）",d.tilt,-limit,limit);
                            d.yaw=EditorGUILayout.Slider("朝向（°）",d.yaw,-180,180);
                            if(d.shell && d.shell.competition && d.shell.varyFlight)
                                d.route=EditorGUILayout.IntSlider("首发路线",d.route+1,1,Flight.Variants)-1;
                        }
                        GUILayout.Space(6);
                        GUILayout.Label("放几发",EditorStyles.boldLabel);
                        int action=GUILayout.SelectionGrid(-1,new[]{"单发","三发齐射","扇形追逐"},3,GUILayout.Height(26));
                        if(Event.current.type==EventType.Repaint) {
                            var bar=GUILayoutUtility.GetLastRect();
                            formationBar=new Rect(GUIUtility.GUIToScreenPoint(bar.position)-position.position,bar.size);
                        }
                        if(action>=0){
                            d.count=action==0?1:3;d.interval=action==2?.42f:0;
                            d.spacing=action==0?0:d.spacing>0?d.spacing:52;
                            d.fan=action==2?Mathf.Min(56,2*(60-Mathf.Abs(d.tilt))):0;
                        }
                        d.count=EditorGUILayout.IntSlider("发数",d.count,1,32);
                        if(d.count>1) {
                            d.interval=Mathf.Max(0,EditorGUILayout.FloatField("间隔（秒）",d.interval));
                            d.spacing=Mathf.Clamp(EditorGUILayout.FloatField("点间距（米）",d.spacing),0,1000);
                            float spread=2*(60-Mathf.Abs(d.tilt));
                            d.fan=EditorGUILayout.Slider("扇形开角（°）",d.fan,-spread,spread);
                            if(spread<120)EditorGUILayout.HelpBox("烟花最多倾斜 60°。想把扇形张得更开，可在「发射位置」减小倾角。",MessageType.None);
                            if(page==2)d.lineAngle=EditorGUILayout.Slider("阵列方向（°）",d.lineAngle,-180,180);
                        }
                        if(page==1)d.muted=EditorGUILayout.Toggle("暂时停用这组",d.muted);
                        if(EditorGUI.EndChangeCheck() || action>=0 || d.time!=c.time || d.pad!=c.pad)Revise("调整片段",()=>score.cues[index]=d);
                        using(new EditorGUILayout.HorizontalScope()){
                            if(GUILayout.Button("复制")){Duplicate();GUIUtility.ExitGUI();}
                            using(new EditorGUI.DisabledScope(c.count==1))
                                if(GUILayout.Button("拆成单发")){Split();GUIUtility.ExitGUI();}
                            if(GUILayout.Button("删除")){Remove();GUIUtility.ExitGUI();}
                        }
                    }
                    if(page==2){
                        using(new EditorGUI.DisabledScope(Locked)){
                            bool on=GUILayout.Toggle(handles,"在 Unity 场景中移动发射点");
                            if(on!=handles){handles=on;SceneView.RepaintAll();}
                        }
                        EditorGUILayout.HelpBox("倾角从竖直算起。朝向 0° 往右，90° 往前。阵列方向控制地面排列。",MessageType.None);
                    } else EditorGUILayout.HelpBox(d.shell && time<d.shell.ascent?
                        $"升空需要 {d.shell.ascent:0.##} 秒。把播放头拖到 {d.shell.ascent:0.##} 秒以后，就能点「此时开花」。":
                        "间隔填 0 就是齐射。需要某一拍开花，先拖动播放头再点「此时开花」。",MessageType.None);
                    if(d.count>1 && d.fan==0 && d.spacing==0 && d.interval==0)
                        EditorGUILayout.HelpBox("多发完全重合，可调大点间距或扇形开角。",MessageType.Warning);
                }
            } finally {EditorGUIUtility.labelWidth=old;GUILayout.EndArea();}
            goMap=new Rect(x+width*.50f,r.yMax-39,width*.5f,31);
            if(Button(new Rect(x,r.yMax-39,width*.5f-5,31),"看这组开花")){
                Navigate(1);Seek(c.Burst+(c.count-1)*c.interval*.5f+1.12f);Reveal();GUIUtility.ExitGUI();
            }
            if(Button(goMap,page==1?"摆放位置   ›":"放入地图   ›",true)){Navigate(page==1?2:3);GUIUtility.ExitGUI();}
        }

        void Place(Rect r) {
            float width=r.width-32;
            GUILayout.BeginArea(new Rect(r.x+16,r.y+12,width,r.height-20));
            float old=EditorGUIUtility.labelWidth;
            try {
                EditorGUIUtility.labelWidth=96;
                using(var sc=new EditorGUILayout.ScrollViewScope(scroll)){
                    scroll=sc.scrollPosition;
                    GUILayout.Label("1    确认要放进地图的演出",EditorStyles.boldLabel);
                    EditorGUILayout.LabelField(score.name);
                    if(Plan!=null)EditorGUILayout.LabelField($"{Plan.shots.Count} 发    /    共 {End:0.00} 秒    /    {Plan.slots.Count} 个播放位");
                    using(new EditorGUI.DisabledScope(Locked)){
                        bool sky=EditorGUILayout.Toggle("联动演示天空",score.sky);
                        if(sky!=score.sky)Revise("调整天空联动",()=>score.sky=sky);
                    }
                    if(Plan!=null && Plan.peak>=8)EditorGUILayout.HelpBox("同一时刻至少有 8 发在播放，请在目标头显检查帧率。",MessageType.Warning);
                    GUILayout.Space(12);
                    GUILayout.Label("2    玩家在哪里按按钮",EditorStyles.boldLabel);
                    var target=(HanabiShowPlayer)EditorGUILayout.ObjectField("已有按钮",player,typeof(HanabiShowPlayer),true);
                    if(target!=player){player=target;message=null;}
                    if(player) {
                        bool sync=Plan!=null && player.version==expectedVersion && ShowBake.Source(player)==score;
                        EditorGUILayout.HelpBox(sync?"按钮已经使用这版演出。":"待更新。原来的演出会保留到你点击更新为止。",MessageType.Info);
                        if(GUILayout.Button("在场景中选中按钮"))Selection.activeGameObject=player.gameObject;
                        if(GUILayout.Button("改用新按钮")){player=null;GUIUtility.ExitGUI();}
                    } else {
                        button=EditorGUILayout.Vector3Field("新按钮位置（米）",button);
                        if(GUILayout.Button("放到场景视图焦点") && SceneView.lastActiveSceneView)button=SceneView.lastActiveSceneView.pivot;
                        EditorGUILayout.HelpBox("把按钮放在玩家够得到的地方，例如出生点前方、高约 1 米。",MessageType.None);
                    }
                    GUILayout.Space(13);
                    GUILayout.Label("3    写入场景，再保存场景",EditorStyles.boldLabel);
                    EditorGUILayout.HelpBox("烘焙会保存节目单，把播放数据写到地图按钮。之后再改样式或时间，需要重新烘焙。",MessageType.None);
                    using(new EditorGUI.DisabledScope(Plan==null || End<=0 || EditorApplication.isPlaying)){
                        if(GUILayout.Button(player?"更新按钮上的演出":"创建播放按钮并烘焙",GUILayout.Height(34))) {
                            if(player && ShowBake.Source(player)!=score && !EditorUtility.DisplayDialog("更换演出","要将这个按钮改为播放当前节目单吗？","更换","取消"))return;
                            try {
                                player=ShowBake.Bake(score,player,button);
                                message="已写入 "+Plan.shots.Count+" 发。请保存场景，在播放模式按按钮试放。";
                                EditorGUIUtility.PingObject(player.gameObject);
                            } catch(Exception ex){message="烘焙失败  "+ex.Message;}
                        }
                        if(Event.current.type==EventType.Repaint){
                            var lastRect=GUILayoutUtility.GetLastRect();
                            deployButton=new Rect(GUIUtility.GUIToScreenPoint(lastRect.position)-position.position,lastRect.size);
                        }
                    }
                }
            } finally {EditorGUIUtility.labelWidth=old;GUILayout.EndArea();}
        }
    }
}
