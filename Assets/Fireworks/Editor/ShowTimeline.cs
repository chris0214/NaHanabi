using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Hanabi
{
    public sealed partial class ShowWindow
    {
        float left,span=30,vertical,grab,original;
        int snap=1,drag=-1,undoGroup;
        Rect ruler;
        Rect[] clips=Array.Empty<Rect>();
        static readonly float[] Steps={0,.1f,.5f,1};
        static readonly Color[] Palette={
            new Color(.25f,.69f,.83f),new Color(.97f,.60f,.22f),new Color(.99f,.38f,.5f),
            new Color(.26f,.78f,.64f),new Color(.84f,.58f,1),new Color(.97f,.72f,.34f)
        };
        float Snap(float t)=>Mathf.Max(0,Steps[snap]==0?t:Mathf.Round(t/Steps[snap])*Steps[snap]);
        float ClipEnd(int i) {
            var c=score.cues[i];
            return Plan!=null && !c.muted?Plan.ends[i]:c.Burst+(c.count-1)*c.interval+3;
        }
        float Length(){
            float length=Mathf.Max(10,End);
            for(int i=0;i<Count;i++)length=Mathf.Max(length,ClipEnd(i));
            return length;
        }
        void Fit(){left=vertical=0;span=Mathf.Ceil(Length()+1);}
        void Reveal(){if(time<left || time>left+span)left=Mathf.Max(0,time-.16f*span);}
        void Zoom(float factor,float pivot) {
            var center=left+span*pivot;span=Mathf.Clamp(span*factor,2,7300);
            left=Mathf.Max(0,center-span*pivot);
        }
        readonly List<int> sorted=new List<int>();
        readonly List<float> lanes=new List<float>();
        int[] rows=Array.Empty<int>();
        float cachedScale;
        bool lanesDirty=true;
        void LayoutLanes(float unit){
            if(!lanesDirty && unit==cachedScale && rows.Length==Count)return;
            cachedScale=unit;lanesDirty=false;
            sorted.Clear();lanes.Clear();
            if(rows.Length!=Count)rows=new int[Count];
            for(int j=0;j<Count;j++)sorted.Add(j);
            sorted.Sort((a,b)=>score.cues[a].time==score.cues[b].time?a.CompareTo(b):score.cues[a].time.CompareTo(score.cues[b].time));
            foreach(int i in sorted){
                float begin=score.cues[i].time;
                int lane=0;
                while(lane<lanes.Count && lanes[lane]>begin)lane++;
                if(lane==lanes.Count)lanes.Add(0);
                lanes[lane]=Mathf.Max(begin+23/unit,ClipEnd(i))+3/unit;rows[i]=lane;
            }
        }
        void Timeline(Rect r) {
            float x=r.x;
            Rect Cell(float w){var box=new Rect(x,r.y+1,w,23);x+=w+4;return box;}
            using(new EditorGUI.DisabledScope(Locked)){
                if(GUI.Button(Cell(97),"＋ 选花添加")){StartStyle(false,Snap(time));GUIUtility.ExitGUI();}
                if(GUI.Button(Cell(85),"＋ 三发扇射"))Add(Selected?.shell??ShowExample.Style(1),Snap(time),3);
            }
            Text(Cell(32),"吸附",Color.white,11);
            snap=EditorGUI.Popup(Cell(73),snap,new[]{"关闭","0.1 秒","0.5 秒","1 秒"});
            if(GUI.Button(Cell(31),"−"))Zoom(1.5f,.5f);
            if(GUI.Button(Cell(31),"＋"))Zoom(.67f,.5f);
            if(GUI.Button(Cell(60),"看整场"))Fit();
            if(GUI.Button(Cell(79),"到播放头"))left=Mathf.Max(0,time-span*.4f);
            Text(Cell(62),"跳至（秒）",Color.white,11);
            EditorGUI.BeginChangeCheck();
            float jump=EditorGUI.DelayedFloatField(Cell(72),time);
            if(EditorGUI.EndChangeCheck() && !float.IsNaN(jump)) {Seek(Mathf.Clamp(jump,0,7200));Reveal();}
            Text(new Rect(x,r.y,r.xMax-x-6,24),r.xMax-x>305?"左端点火    ◆ 开花    /    滚轮缩放 · 拖动标尺预览":"左端点火    ◆ 开花",Blue,11,false,TextAnchor.MiddleRight);

            var area=new Rect(r.x,r.y+28,r.width-15,r.height-45);
            EditorGUI.DrawRect(area,Ink);
            ruler=new Rect(area.x+52,area.y,area.width-52,25);
            var body=new Rect(ruler.x,ruler.yMax,ruler.width,area.height-25);
            float unit=ruler.width/span;
            float X(float t)=>ruler.x+(t-left)*unit;
            const float row=34;
            LayoutLanes(unit);
            float range=Mathf.Max(body.height,lanes.Count*row);
            vertical=Mathf.Clamp(vertical,0,range-body.height);
            vertical=GUI.VerticalScrollbar(new Rect(area.xMax,body.y,15,body.height),vertical,body.height,0,range);
            float width=Mathf.Max(span,Mathf.Max(Length()+span*.5f,time+span*.25f),left+span);
            left=GUI.HorizontalScrollbar(new Rect(ruler.x,area.yMax+1,ruler.width,15),left,span,0,width);
            var ev=Event.current;
            var mouse=ev.mousePosition;
            float cursor=left+(mouse.x-ruler.x)/unit;
            if(area.Contains(mouse) && ev.type==EventType.ScrollWheel) {
                if(ev.shift)left=Mathf.Max(0,left+ev.delta.y*span*.035f);
                else if(ev.control)vertical=Mathf.Clamp(vertical+ev.delta.y*17,0,range-body.height);
                else Zoom(Mathf.Pow(1.085f,ev.delta.y),Mathf.Clamp01((mouse.x-ruler.x)/ruler.width));
                ev.Use();Repaint();
            }
            if(!Locked && area.Contains(mouse) && (ev.type==EventType.DragUpdated || ev.type==EventType.DragPerform)) {
                foreach(var item in DragAndDrop.objectReferences)if(item is ShellPreset s) {
                    DragAndDrop.visualMode=DragAndDropVisualMode.Copy;
                    if(ev.type==EventType.DragPerform){DragAndDrop.AcceptDrag();Add(s,Snap(cursor));ev.Use();GUIUtility.ExitGUI();}
                    ev.Use();break;
                }
            }
            if(clips.Length!=Count)clips=new Rect[Count];
            int over=-1;
            for(int i=0;i<Count;i++){
                float begin=score.cues[i].time;
                var box=new Rect(X(begin),body.y+rows[i]*row+2-vertical,Mathf.Max(23,(ClipEnd(i)-begin)*unit),row-4);
                clips[i]=box;
                if(body.Contains(mouse) && box.Contains(mouse))over=i;
            }
            int id=GUIUtility.GetControlID(FocusType.Passive,area);
            if(ev.type==EventType.MouseDown && ev.button==0 && area.Contains(mouse) && mouse.x>=ruler.x) {
                GUI.FocusControl(null);playing=false;
                if(over<0 && ev.clickCount>=2 && !Locked && body.Contains(mouse)){
                    PresetMenu(Snap(cursor));ev.Use();return;
                }
                drag=-1;
                if(over>=0) {
                    Choose(over);
                    if(ev.clickCount>=2)Seek(Selected.Burst+.75f);
                    else if(!Locked){
                        drag=over;original=Selected.time;grab=cursor-original;
                        Undo.IncrementCurrentGroup();undoGroup=Undo.GetCurrentGroup();
                        Undo.RegisterCompleteObjectUndo(score,"移动点火时间");
                    } else Seek(cursor);
                } else Seek(cursor);
                GUIUtility.hotControl=id;ev.Use();
            }
            if(GUIUtility.hotControl==id) {
                if(ev.type==EventType.MouseDrag) {
                    if(drag>=0 && drag<Count) {
                        var c=score.cues[drag];
                        c.time=Mathf.Min(7200,Snap(cursor-grab));EditorUtility.SetDirty(score);Refresh();Seek(c.time);
                    } else Seek(cursor);
                    ev.Use();
                } else if(ev.type==EventType.MouseUp || ev.type==EventType.KeyDown && ev.keyCode==KeyCode.Escape) {
                    if(drag>=0 && drag<Count){
                        if(ev.type==EventType.KeyDown){score.cues[drag].time=original;Refresh();Seek(original);}
                        Undo.CollapseUndoOperations(undoGroup);
                    }
                    GUIUtility.hotControl=0;drag=-1;ev.Use();
                }
            }
            EditorGUIUtility.AddCursorRect(ruler,MouseCursor.SlideArrow);
            if(over>=0 && !Locked)EditorGUIUtility.AddCursorRect(clips[over],MouseCursor.SlideArrow);
            if(ev.type!=EventType.Repaint)return;
            EditorGUI.DrawRect(new Rect(area.x,area.y,area.width,25),new Color(.115f,.14f,.19f));
            Text(new Rect(area.x+9,area.y,40,25),"时间",Blue,11,true);
            float step=.1f;
            foreach(float dt in new[]{.1f,.2f,.5f,1,2,5,10,15,30,60,120,300,600,1200}) {
                step=dt;if(step*unit>=68)break;
            }
            for(int tick=Mathf.CeilToInt(left/step);tick<=(left+span)/step;tick++){
                float t=tick*step,u=X(t);
                EditorGUI.DrawRect(new Rect(u,area.y+19,1,area.height-19),new Color(.7f,.83f,1,.13f));
                string label=step>=1?$"{(int)t/60:00}:{(int)t%60:00}":Stamp(t);
                if(u<area.xMax-42)Text(new Rect(u+3,area.y,64,20),label,new Color(.77f,.81f,.89f),11);
            }
            GUI.BeginClip(new Rect(area.x,body.y,area.width,body.height));
            for(int n=0;n<lanes.Count;n++) {
                float y=n*row-vertical;
                Text(new Rect(12,y,36,row),(n+1).ToString("00"),Blue,11);
                EditorGUI.DrawRect(new Rect(0,y+row-1,area.width,1),new Color(1,1,1,.075f));
            }
            GUI.EndClip();
            GUI.BeginClip(body);
            for(int i=0;i<Count;i++) {
                var c=score.cues[i];var box=clips[i];box.position-=body.position;
                if(box.xMax<0 || box.x>body.width || box.yMax<0 || box.y>body.height)continue;
                Color tint=c.muted?Color.gray:Palette[i%Palette.Length];
                if(i==index)EditorGUI.DrawRect(new Rect(box.x-1,box.y-1,box.width+2,box.height+2),Gold);
                EditorGUI.DrawRect(box,Color.Lerp(Ink,tint,i==index?.52f:.31f));
                EditorGUI.DrawRect(new Rect(box.x,box.y,3,box.height),tint);
                float u=Mathf.Max(box.x,0);
                if(box.xMax-u>26)Text(new Rect(u+6,box.y+1,box.xMax-u-8,19),(c.muted?"停用  ":"")+c.Title+(c.count>1?"  × "+c.count:""),Color.white,11,true);
                float burst=box.x+(c.Burst-c.time)*unit;
                EditorGUI.DrawRect(new Rect(burst,box.yMax-5,Mathf.Max(0,box.xMax-burst),2),tint);
                for(int j=0;j<c.count;j++){
                    float offset=j*c.interval*unit;
                    EditorGUI.DrawRect(new Rect(box.x+offset,box.yMax-9,2,8),tint);
                    float px=burst+offset;
                    for(int k=-3;k<=3;k++)EditorGUI.DrawRect(new Rect(px-3+Math.Abs(k),box.yMax-6+k,7-2*Math.Abs(k),1),Gold);
                }
            }
            GUI.EndClip();
            if(time>=left && time<=left+span) {
                float px=X(time);
                EditorGUI.DrawRect(new Rect(px-1,area.y,2,area.height),Gold);
                EditorGUI.DrawRect(new Rect(px-5,area.y,10,6),Gold);
            }
        }
    }
}
