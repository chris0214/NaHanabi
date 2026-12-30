using UnityEditor;
using UnityEngine;

namespace Hanabi
{
    public sealed partial class ShowWindow
    {
        Rect viewCells;
        Vector2 padHandle,aimHandle,mapCenter,dragStart;
        Vector3 padStart;
        float mapScale,tiltStart,yawStart;
        bool aimDrag;
        ShowScore.Cue heldFrame;
        Vector2 frameSize;
        float frameZoom;
        Rect fitMap;
        void Map(Rect r) {
            if(Selected==null || !Selected.shell || Plan==null) {
                Text(r,"选择一个有效片段开始布阵",Color.white,14,true,TextAnchor.MiddleCenter);return;
            }
            var ev=Event.current;var c=Selected;
            fitMap=new Rect(r.xMax-100,r.y+6,90,25);
            if(Button(fitMap,"看全阵列")){heldFrame=null;viewSize=1;Repaint();}
            int id=GUIUtility.GetControlID(FocusType.Passive,r);
            Vector2 XZ(Vector3 v)=>new Vector2(v.x,v.z);
            Vector2 Offset(ShowScore.Cue cue,int i) {
                var a=cue.Aim(i);return new Vector2(a.x,a.y);
            }
            if(frameSize!=r.size || frameZoom!=viewSize || heldFrame!=c)heldFrame=null;
            if(GUIUtility.hotControl!=id && heldFrame==null){
                Bounds b=new Bounds(c.pad,Vector3.zero);
                foreach(var s in Plan.shots) {
                    b.Encapsulate(s.pad);b.Encapsulate(s.pad+new Vector3(s.aim.x,0,s.aim.y));
                }
                mapCenter=XZ(b.center);
                mapScale=Mathf.Min((r.width-110)/Mathf.Max(250,b.size.x),(r.height-145)/Mathf.Max(125,b.size.z))/viewSize;
                mapScale=Mathf.Max(.00001f,mapScale);
                frameSize=r.size;frameZoom=viewSize;
            }
            Vector2 screen(Vector2 p)=>r.center+Vector2.Scale(p-mapCenter,new Vector2(mapScale,-mapScale));
            padHandle=screen(XZ(c.pad));
            float angle=c.yaw*Mathf.Deg2Rad;
            Vector2 direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            aimHandle=screen(XZ(c.pad)+direction*(Mathf.Tan(c.tilt*Mathf.Deg2Rad)*c.shell.height));
            // Give a straight shot a separate handle without changing its actual aim.
            Vector2 shift=new Vector2(0,-27);
            if(Mathf.Abs(c.tilt)<.0001f)aimHandle+=shift;
            if(ev.type==EventType.Repaint) {
                float step=10;
                while(step*mapScale<28)step*=2;
                Vector2 zero=screen(Vector2.zero);
                void Line(Vector2 a,Vector2 b,Color color,float width=1.6f) {
                    if(!r.Contains(a) || !r.Contains(b))return;
                    var old=Handles.color;Handles.color=color;Handles.DrawAAPolyLine(width,new Vector3[]{a,b});Handles.color=old;
                }
                float grid=step*mapScale;
                for(float x=r.x+Mathf.Repeat(zero.x-r.x,grid);x<r.xMax;x+=grid)
                    EditorGUI.DrawRect(new Rect(x,r.y,1,r.height),new Color(.58f,.8f,1,.095f));
                for(float y=r.y+Mathf.Repeat(zero.y-r.y,grid);y<r.yMax;y+=grid)
                    EditorGUI.DrawRect(new Rect(r.x,y,r.width,1),new Color(.58f,.8f,1,.095f));
                void Dot(Vector2 p,Color color,float size) {
                    if(r.Contains(p))EditorGUI.DrawRect(new Rect(p.x-size,p.y-size,2*size,2*size),color);
                }
                foreach(var s in Plan.shots)if(s.cue!=index) {
                    var p=screen(XZ(s.pad));var color=new Color(.46f,.6f,.78f,.35f);
                    Line(p,screen(XZ(s.pad)+new Vector2(s.aim.x,s.aim.y)),color);
                    Dot(p,color,3);
                }
                Vector2 a=screen(XZ(c.Position(0))),b=screen(XZ(c.Position(c.count-1)));
                Line(a,b,Blue,2.4f);
                for(int n=0;n<c.count;n++) {
                    var pos=XZ(c.Position(n));
                    var q=screen(pos);var apex=screen(pos+Offset(c,n));
                    Line(q,apex,Gold,2.6f);Dot(q,Blue,4);Dot(apex,Gold,3);
                    if(r.Contains(q))Text(new Rect(q.x-28,q.y+9,56,18),$"{c.time+n*c.interval:F2}s",Color.white,10,false,TextAnchor.MiddleCenter);
                }
                if(c.tilt==0)Line(padHandle,aimHandle,new Color(1,.76f,.38f,.44f));
                Dot(padHandle,Ink,10);Dot(padHandle,Blue,7);
                Dot(aimHandle,Ink,9);Dot(aimHandle,Gold,6);
                Text(new Rect(r.x+13,r.y+9,r.width-120,20),$"俯视    /    +Z 向上    +X 向右    /    每格 {step:0} 米    /    {c.Title}",Blue,12,true);
                Text(new Rect(r.x+13,r.yMax-48,r.width-24,20),"拖蓝点移动发射中心，拖金点调整中心倾角和方向。竖直时金色手柄上移方便抓取。",Color.white,11);
                Text(new Rect(r.x+13,r.yMax-27,r.width-24,20),$"X {c.pad.x:F1} m   Z {c.pad.z:F1} m    /    倾角 {c.tilt:F1}°   方向 {c.yaw:F1}°    /    图中省略风和自定义路线",Gold,11);
            }
            if(Locked)return;
            var cursor=ev.mousePosition;
            if(GUIUtility.hotControl==0){
                EditorGUIUtility.AddCursorRect(new Rect(padHandle-Vector2.one*13,Vector2.one*26),MouseCursor.MoveArrow);
                EditorGUIUtility.AddCursorRect(new Rect(aimHandle-Vector2.one*13,Vector2.one*26),MouseCursor.MoveArrow);
            }
            if(ev.type==EventType.MouseDown && ev.button==0 && r.Contains(cursor)) {
                float p=Vector2.Distance(cursor,padHandle),a=Vector2.Distance(cursor,aimHandle);
                if(Mathf.Min(p,a)>13)return;
                heldFrame=c;aimDrag=a<p;dragStart=cursor;padStart=c.pad;tiltStart=c.tilt;yawStart=c.yaw;
                Undo.IncrementCurrentGroup();undoGroup=Undo.GetCurrentGroup();
                Undo.RegisterCompleteObjectUndo(score,"布置发射阵列");
                playing=false;GUI.FocusControl(null);GUIUtility.hotControl=id;ev.Use();
            }
            if(GUIUtility.hotControl!=id)return;
            if(ev.type==EventType.MouseDrag){
                Vector2 delta=Vector2.Scale((cursor-dragStart)/mapScale,new Vector2(1,-1));
                if(aimDrag) {
                    float initial=yawStart*Mathf.Deg2Rad;
                    var v=new Vector2(Mathf.Cos(initial),Mathf.Sin(initial))*(c.shell.height*Mathf.Tan(tiltStart*Mathf.Deg2Rad))+delta;
                    float limit=60-(c.count>1?Mathf.Abs(c.fan)*.5f:0);
                    float yaw=Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg;
                    bool reverse=Mathf.Abs(Mathf.DeltaAngle(yawStart,yaw))>90;
                    c.tilt=Mathf.Min(limit,Mathf.Atan2(v.magnitude,c.shell.height)*Mathf.Rad2Deg)*(reverse?-1:1);
                    if(v.magnitude>.001f)c.yaw=Mathf.DeltaAngle(0,yaw+(reverse?180:0));
                } else c.pad=padStart+new Vector3(delta.x,0,delta.y);
                EditorUtility.SetDirty(score);Refresh();ev.Use();
            }
            if(ev.type==EventType.MouseUp || ev.type==EventType.KeyDown && ev.keyCode==KeyCode.Escape) {
                if(ev.type==EventType.KeyDown) {c.pad=padStart;c.tilt=tiltStart;c.yaw=yawStart;}
                if(!r.Contains(cursor) || fitMap.Contains(cursor))heldFrame=null;
                GUIUtility.hotControl=0;Undo.CollapseUndoOperations(undoGroup);Refresh();ev.Use();
            }
        }
    }
}
