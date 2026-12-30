using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hanabi
{
    [CreateAssetMenu(menuName="花火/演出节目单",fileName="花火演出")]
    public sealed class ShowScore : ScriptableObject
    {
        [Serializable]
        public sealed class Cue
        {
            public ShellPreset shell;
            public string label="";
            public float time,tilt,yaw,fan,spacing,interval,lineAngle;
            public int count=1,route;
            public bool muted;
            public Vector3 pad;

            public string Title=>!string.IsNullOrEmpty(label)?label:!shell?"请选择烟花":shell.name=="Hibana"?"三重芯菊":shell.name;
            public float Burst=>time+(shell?shell.ascent:0);
            public Cue Copy()=>(Cue)MemberwiseClone();
            static Vector3 Axis(float angle)=>new Vector3(Mathf.Cos(angle*Mathf.Deg2Rad),0,Mathf.Sin(angle*Mathf.Deg2Rad));
            public Vector3 Position(int n)=>pad+Axis(lineAngle)*((n-(count-1)*.5f)*spacing);
            public float Angle(int n)=>tilt+(count==1?0:(n/(count-1f)-.5f)*fan);
            public Vector4 Aim(int n) {
                var offset=Axis(yaw)*(shell.height*Mathf.Tan(Angle(n)*Mathf.Deg2Rad));
                return new Vector4(offset.x,offset.z,0,0);
            }
            public Cue Single(int n) {
                var c=Copy();
                c.pad=Position(n);c.tilt=Angle(n);c.time+=interval*n;c.route=(route+n)%Flight.Variants;
                c.count=1;c.spacing=c.interval=c.fan=0;
                return c;
            }
        }
        public List<Cue> cues=new List<Cue>();
        public bool sky;
    }

    internal sealed class ShowPlan
    {
        public const int Limit=1024,GroupLimit=32,PoolLimit=96;
        public sealed class Shot
        {
            public ShellPreset shell;
            public int cue,index,slot,route;
            public float start,end;
            public Vector3 pad;
            public Vector4 aim;
        }
        public readonly List<Shot> shots=new List<Shot>();
        public readonly List<ShellPreset> slots=new List<ShellPreset>();
        public int peak;
        public float duration;
        public float[] ends;
        public static ShowPlan Make(ShowScore score,Func<ShellPreset,float> length)
        {
            var p=new ShowPlan{ends=new float[score.cues.Count]};
            bool Number(float v)=>!float.IsNaN(v) && !float.IsInfinity(v);
            int k=-1;
            foreach(var c in score.cues) {
                k++;
                if(c.muted)continue;
                ArgumentException Error(string why)=>new ArgumentException($"片段 {k+1} · {c.Title}    "+why);
                if(!c.shell)throw Error("请指定单发预设。");
                if(c.count<1 || c.count>GroupLimit || p.shots.Count+c.count>Limit)
                    throw Error("单组最多 32 发，整场最多 1024 发。");
                if(!(c.time>=0 && c.interval>=0 && c.spacing>=0 && c.spacing<=1000 &&
                     c.time+c.interval*(c.count-1)<=7200 && Mathf.Abs(c.tilt)+(c.count>1?Mathf.Abs(c.fan)*.5f:0)<=60 &&
                     Number(c.lineAngle) && Number(c.yaw) && Number(c.pad.sqrMagnitude) && c.route>=0 && c.route<Flight.Variants))
                    throw Error("检查位置和时间，起射在 0–7200 秒内，含扇面在内的单发倾角需在 ±60° 内。");
                float life=length(c.shell);
                for(int i=0;i<c.count;i++) {
                    float t=c.time+i*c.interval;
                    p.shots.Add(new Shot{shell=c.shell,cue=k,index=i,start=t,end=t+life,
                        pad=c.Position(i),aim=c.Aim(i),route=c.shell.competition?(c.route+i)%Flight.Count(c.shell):-1});
                    p.ends[k]=t+life;p.duration=Mathf.Max(p.duration,t+life);
                }
            }
            p.shots.Sort((a,b)=>{
                int d=a.start.CompareTo(b.start);
                if(d!=0)return d;
                return a.cue==b.cue?a.index.CompareTo(b.index):a.cue.CompareTo(b.cue);
            });
            var free=new List<float>();
            foreach(var s in p.shots) {
                int busy=0,slot=-1;
                for(int i=0;i<free.Count;i++) {
                    if(free[i]>s.start)busy++;
                    else if(slot<0 && p.slots[i]==s.shell)slot=i;
                }
                p.peak=Math.Max(p.peak,busy+1);
                if(slot<0) {
                    slot=free.Count;
                    if(slot>=PoolLimit)throw new ArgumentException("超过 96 个播放位。错开齐射或减少同时使用的预设。");
                    p.slots.Add(s.shell);free.Add(0);
                }
                free[slot]=s.end;s.slot=slot;
            }
            return p;
        }

        public Color[] Light(Func<ShellPreset,Color[]> lookup)
        {
            var result=new Color[Mathf.CeilToInt(duration*15)+2];
            foreach(var shot in shots) {
                var curve=lookup(shot.shell);
                float onset=shot.start+shot.shell.ascent;
                for(int j=Mathf.CeilToInt(onset*15);j<result.Length && j/15f<shot.end;j++) {
                    float t=j/15f-onset;
                    if(t>6)break;
                    if(curve==null)result[j]+=new Color(1,.57f,.25f)*Mathf.Exp(-3*t);
                    else {
                        float x=Mathf.Clamp01(t/6)*(curve.Length-1);
                        result[j]+=Color.Lerp(curve[(int)x],curve[Mathf.CeilToInt(x)],x-(int)x);
                    }
                }
            }
            return result;
        }
    }
}
