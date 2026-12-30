using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Cue=Hanabi.ShowScore.Cue;

namespace Hanabi
{
    public sealed partial class ShowWindow : EditorWindow
    {
        [SerializeField] ShowScore score;
        [SerializeField] HanabiShowPlayer player;
        [SerializeField] int index;
        [SerializeField] float time;
        [SerializeField] Vector3 button;
        ShowModels models;
        PreviewRenderUtility preview;
        readonly List<Material> copies=new List<Material>();
        Vector2 scroll;
        bool playing,handles;
        float viewSize=1;
        int view,rate=2;
        double last;
        string error,message;
        int expectedVersion;
        int Count=>score?score.cues.Count:0;
        Cue Selected=>index>=0 && index<Count?score.cues[index]:null;
        bool Locked=>score && (AssetDatabase.GetAssetPath(score)==ShowExample.Path || AssetDatabase.GetAssetPath(score)==ChinaShow.Path);
        ShowPlan Plan=>models?.plan;
        float End=>Plan?.duration??0;
        static readonly Color Ink=new Color(.052f,.069f,.099f),Blue=new Color(.41f,.83f,1),Gold=new Color(1,.76f,.38f);
        static readonly float[] Rates={.25f,.5f,1,2};
        static string Stamp(float t)=>$"{(int)(t/60):00}:{t%60:00.00}";
        static void Text(Rect r,string s,Color color,int size=12,bool bold=false,TextAnchor anchor=TextAnchor.MiddleLeft) {
            var style=new GUIStyle(EditorStyles.label){alignment=anchor,fontSize=size,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,clipping=TextClipping.Clip};
            style.normal.textColor=color;GUI.Label(r,s,style);
        }
        [MenuItem("花火/花火工坊",false,1)]
        static void Workshop()=>Open();
        [MenuItem("花火/演出编排器")]
        public static void Open() {
            var w=GetWindow<ShowWindow>("花火工坊");w.Show();
        }
        void OnEnable() {
            minSize=new Vector2(870,618);
            Undo.undoRedoPerformed+=UndoChanged;SceneView.duringSceneGui+=SceneTools;
            if(!score) {
                var list=FindObjectsOfType<HanabiShowPlayer>();
                if(list.Length==1)player=list[0];
                var source=ShowBake.Source(player);
                Load(source);
            } else Refresh(true);
            StartStudio();
        }
        void OnDisable() {
            CloseStudio();
            SceneView.duringSceneGui-=SceneTools;Undo.undoRedoPerformed-=UndoChanged;
            ClearCopies();models?.Dispose();models=null;preview?.Cleanup();preview=null;
        }
        void ClearCopies(){foreach(var m in copies)if(m)DestroyImmediate(m);copies.Clear();}
        void Load(ShowScore next) {
            score=next;index=0;time=0;playing=false;handles=false;scroll=Vector2.zero;viewSize=1;
            if(player && ShowBake.Source(player)!=score)player=null;
            if(!player)foreach(var item in FindObjectsOfType<HanabiShowPlayer>())if(ShowBake.Source(item)==score){player=item;break;}
            if(player)button=player.transform.position;
            else if(SceneView.lastActiveSceneView)button=SceneView.lastActiveSceneView.pivot;
            Refresh(true);
            if(Count>0){index=Locked?Mathf.Min(2,Count-1):0;time=Mathf.Min(End,Selected.Burst+1.55f);}
            Fit();
        }
        void UndoChanged(){playing=false;Refresh(true);}
        void OnFocus(){if(score && models!=null)Refresh(true);}
        void Refresh(bool full=false) {
            lanesDirty=true;
            error=message=null;
            index=Mathf.Clamp(index,0,Mathf.Max(0,Count-1));
            if(models==null)models=new ShowModels();
            if(full)ClearCopies();
            try {
                if(score) {
                    models.Build(score,full);
                    expectedVersion=Convert.ToInt32(models.Key(score).Substring(0,7),16)+1;
                }
                else models.Dispose();
            } catch(Exception e){error=e.Message;playing=false;}
            Repaint();if(handles)SceneView.RepaintAll();
        }
        void Revise(string label,Action change) {
            if(!score || Locked)return;
            Undo.RecordObject(score,label);change();EditorUtility.SetDirty(score);
            playing=false;Refresh();
        }
        void Choose(int n) {
            index=n;GUI.FocusControl(null);scroll=Vector2.zero;Repaint();if(handles)SceneView.RepaintAll();
        }
        void Seek(float at) {time=Mathf.Max(0,at);playing=false;Repaint();}
        void Play() {
            if(End<=0)return;
            if(time>=End)time=0;
            playing=!playing;last=EditorApplication.timeSinceStartup;
        }
        void Update() {
            if(board!=null){if(board.preview.StudioTick())Repaint();return;}
            if(page==0 && bench && bench.StudioTick())Repaint();
            if(!playing)return;
            double now=EditorApplication.timeSinceStartup;
            time=Mathf.Min(End,time+(float)(now-last)*Rates[rate]);last=now;
            if(time>=End)playing=false;
            if(time>left+span || time<left)left=Mathf.Max(0,time-span*.12f);
            Repaint();
        }
        void CreateScore(bool copy) {
            const string dir="Assets/HanabiDesigns";
            if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder("Assets","HanabiDesigns");
            string path=AssetDatabase.GenerateUniqueAssetPath(dir+"/"+(copy?score.name+" 副本":"新演出")+".asset");
            var asset=copy?Instantiate(score):CreateInstance<ShowScore>();
            AssetDatabase.CreateAsset(asset,path);
            Load(asset);message="已创建 "+path;
        }
        void Add(ShellPreset shell,float at,int count=1) {
            if(!shell || Locked)return;
            var c=new Cue{time=at,shell=shell,pad=Selected?.pad??Vector3.zero,count=count,
                spacing=count==1?0:40,fan=count==1?0:60};
            Revise("添加演出片段",()=>score.cues.Add(c));Choose(Count-1);
            Seek(at);Reveal();
        }
        void PresetMenu(float at,bool replace=false) {
            var menu=new GenericMenu();
            foreach(var id in AssetDatabase.FindAssets("t:ShellPreset",new[]{"Assets"})) {
                var path=AssetDatabase.GUIDToAssetPath(id);
                var s=AssetDatabase.LoadAssetAtPath<ShellPreset>(path);
                if(!s)continue;
                menu.AddItem(new GUIContent((Authoring.IsSample(path)?"样例/":"我的烟花/")+s.name),replace && Selected?.shell==s,()=>{
                    if(replace && Selected!=null)Revise("更换烟花",()=>Selected.shell=s);
                    else Add(s,at);
                });
            }
            menu.ShowAsContext();
        }
        void Duplicate() {
            if(Selected==null)return;
            var c=Selected.Copy();c.time=Snap(c.time+Mathf.Max(1,c.interval*(c.count-1)+1));
            Revise("复制演出片段",()=>score.cues.Add(c));Choose(Count-1);Seek(c.time);Reveal();
        }
        void Remove() {
            if(Selected!=null)Revise("删除演出片段",()=>score.cues.RemoveAt(index));
            GUI.FocusControl(null);
        }
        void Split() {
            var c=Selected;if(c==null || c.count<2)return;
            Revise("拆成独立单发",()=>{
                score.cues.RemoveAt(index);
                for(int n=0;n<c.count;n++)score.cues.Insert(index+n,c.Single(n));
            });
        }
        void Render(Rect r) {
            EditorGUI.DrawRect(r,Ink);
            if(view==3){Map(r);return;}
            if(Plan==null || Plan.shots.Count==0) {
                Text(r,error==null?"双击时间轴添加第一发，或将单发预设拖到时间轴":"请修正底部提示的片段",Color.white,14,true,TextAnchor.MiddleCenter);
                return;
            }
            if(Event.current.type!=EventType.Repaint)return;
            if(preview==null)preview=new PreviewRenderUtility();
            preview.BeginPreview(r,GUIStyle.none);
            var cam=preview.camera;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.012f,.022f,.049f);
            cam.nearClipPlane=.1f;cam.farClipPlane=40000;cam.fieldOfView=48;
            var focus=Plan.shots[0].pad;
            Bounds b=new Bounds(focus,Vector3.zero);
            foreach(var s in Plan.shots) {
                var h=s.shell.height;
                var apex=s.pad+new Vector3(s.aim.x,h,s.aim.y);
                b.Encapsulate(s.pad);b.Encapsulate(apex+Vector3.one*92);b.Encapsulate(apex-Vector3.one*92);
            }
            float dist=Mathf.Max(100,Mathf.Max(b.extents.y,b.extents.x*r.height/r.width)*2.34f+b.extents.z*.38f)*viewSize;
            var target=b.center;
            if(view==2 && Selected!=null) {
                target=Selected.pad+Vector3.up*(Selected.shell?Selected.shell.height*.81f:100);
                dist=285*viewSize;
            }
            cam.transform.position=new Vector3(target.x,focus.y+1.6f,target.z)+(view==1?Vector3.left:Vector3.back)*dist;
            cam.transform.LookAt(target);
            int active=0;
            foreach(var s in Plan.shots) {
                if(s.start>time)break;
                if(s.end<=time)continue;
                var product=models[s.shell];
                while(copies.Count<=s.slot)copies.Add(null);
                var mat=copies[s.slot];
                if(!mat || mat.GetTexture("_Paths")!=product.paths) {
                    if(mat)DestroyImmediate(mat);
                    mat=copies[s.slot]=new Material(product.material){hideFlags=HideFlags.HideAndDontSave};
                }
                mat.SetFloat("_Age",time-s.start);mat.SetVector("_Aim",s.aim);
                if(s.route>=0)mat.SetFloat("_Route",s.route);
                float scale=1+s.aim.magnitude/Mathf.Max(1,product.mesh.bounds.extents.x);
                preview.DrawMesh(product.mesh,Matrix4x4.TRS(s.pad,Quaternion.identity,new Vector3(scale,1,scale)),mat,0);
                active++;
            }
            cam.Render();GUI.DrawTexture(r,preview.EndPreview(),ScaleMode.StretchToFill,false);
            Text(new Rect(r.x+14,r.y+8,220,22),"全场预览    /    "+active+" 发播放中",Blue,12,true);
            if(Locked)Text(new Rect(r.xMax-150,r.y+8,134,22),"示例只读",Gold,12,true,TextAnchor.MiddleRight);
        }
        void Transport(Rect r) {
            float x=r.x;
            Rect Cell(float w){var box=new Rect(x,r.y,w,23);x+=w+3;return box;}
            using(new EditorGUI.DisabledScope(End<=0)){
                if(GUI.Button(Cell(52),playing?"暂停":"播放"))Play();
                if(GUI.Button(Cell(49),"回到头")){Seek(0);left=0;}
            }
            rate=EditorGUI.Popup(Cell(57),rate,new[]{"¼ ×","½ ×","1 ×","2 ×"});
            Text(Cell(86),Stamp(time),Gold,14,true,TextAnchor.MiddleCenter);
            viewCells=Cell(196);
            int camera=GUI.Toolbar(viewCells,view,new[]{"正面","侧面","近看","布阵"});
            if(camera!=view){view=camera;Navigate(camera==3?2:1);}
            if(x+56<r.xMax){
                if(x+112<r.xMax)Text(Cell(36),"远近",Color.white);
                viewSize=GUI.HorizontalSlider(new Rect(x,r.y+4,r.xMax-x-6,17),viewSize,.48f,2f);
            }
        }

        void SceneTools(SceneView scene) {
            var c=Selected;
            if(page!=2 || !handles || Locked || c==null || !c.shell || EditorApplication.isPlaying)return;
            EditorGUI.BeginChangeCheck();
            Vector3 next=Handles.PositionHandle(c.pad,Quaternion.identity);
            if(EditorGUI.EndChangeCheck())Revise("移动发射阵列",()=>c.pad=next);
            var color=Handles.color;Handles.color=Gold;
            for(int i=0;i<c.count;i++){
                var pos=c.Position(i);
                var aim=c.Aim(i);var apex=pos+new Vector3(aim.x,c.shell.height,aim.y);
                Handles.DrawDottedLine(pos,apex,5);
                Handles.Label(pos,$"{i+1}   {Stamp(c.time+c.interval*i)}");
                Handles.DrawWireDisc(apex,Vector3.forward,3);
            }
            Handles.color=color;
        }
        partial void Observe();
    }
}
