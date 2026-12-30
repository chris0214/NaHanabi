using System;
using System.Collections.Generic;
using UnityEngine;
using Layout=Hanabi.ShellPreset.Layout;
using Branch=Hanabi.ShellPreset.Branch;

namespace Hanabi
{
    // All positions are in metres relative to the drifting main shell.
    // One motion/colour page per definition, one time and origin per actual bloom.
    internal static class Cascade
    {
        public const int Groups=24, Limit=96, StarLimit=4200;
        internal sealed class Bloom
        {
            public int page, group=-1, number, depth, seed;
            public float depart, open;
            public Vector3 start,a,b,at;
            public ShellPreset.Layer layer;
            public Vector3 Point(float u) {
                float v=1-u;
                return v*v*v*start+3*v*v*u*a+3*v*u*u*b+u*u*u*at;
            }
        }
        public static string Label(int i)=>"分组 "+(i+1);
        public static int Copies(Branch b)=>b.layout==Layout.Single?1:b.copies;

        static Vector3 Direction(Branch b,int j,float twist)
        {
            float f=j/(b.copies-1f);
            float angle=2*Mathf.PI*j/b.copies;
            if(b.layout==Layout.Single)return Vector3.zero;
            if(b.layout==Layout.Line)return Vector3.right*(2*f-1);
            if(b.layout==Layout.Sphere) {
                float y=1-2*(j+.5f)/b.copies,r=Mathf.Sqrt(1-y*y);
                angle=j*2.3999632f+twist;
                return new Vector3(r*Mathf.Sin(angle),y,r*Mathf.Cos(angle));
            }
            if(b.layout==Layout.Fan)angle=b.arc*(f-.5f)*Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(angle),Mathf.Cos(angle),0);
        }

        public static List<Bloom> Plan(ShellPreset p)
        {
            var result=new List<Bloom>();
            int roots=p.layers.Length;
            for(int i=0;i<roots;i++) {
                var l=p.layers[i];
                result.Add(new Bloom{page=i,layer=l,open=l.form.delay,at=l.form.offset});
            }
            if(p.branches.Length==0)return result;
            if(!p.competition)throw new ArgumentException("分裂需要先到「整体」开启竞技菊。");
            if(p.branches.Length>Groups)throw new ArgumentException("最多 "+Groups+" 个分组。");
            int stars=0;
            var root=new Bloom{number=1};
            for(int g=0;g<p.branches.Length;g++) {
                var b=p.branches[g];
                ArgumentException Error(string why)=>new ArgumentException(Label(g)+" · "+why);
                if(b==null || b.parent < -1 || b.parent>=g || b.from<0 || b.parent<0 && b.from!=0)
                    throw Error("请从主花或排在前面的分组出发。");
                if(!(b.travel>=.08f && b.travel<=4 && b.wait>=0 && b.wait<=2 && b.stagger>=0 &&
                    b.stagger<=.5f && b.scatterTime>=0 && b.scatterTime<=.8f && b.scatterSpace>=0 &&
                    b.scatterSpace<=1 && b.spread>=0 && b.spread<=120 && b.copies>=2 && b.copies<=24 &&
                    b.arc>=5 && b.arc<=360 && b.trail>=0 && b.trail<=1.5f && b.light>=0 && b.light<=3))
                    throw Error("请检查飞行、数量或散布参数。");
                if(!(b.target.magnitude<=150 && b.first.magnitude<=150 && b.second.magnitude<=150))
                    throw Error("终点与两个弯曲偏移各自最长 150 米。");
                var l=b.flower;
                if(l==null || l.count<8 || l.count>800)throw Error("请设置 8 到 800 颗星。");
                if(l.form.offset!=Vector3.zero || l.form.delay!=0)throw Error("请用飞行终点和时长设定开花位置与时间。");
                string problem=Patterns.FormError(l.form,l.count);
                if(problem!=null)throw Error(problem);
                int before=result.Count,number=0;
                for(int k=b.parent<0?-1:roots;k<(b.parent<0?0:before);k++) {
                    var parent=k<0?root:result[k];
                    if(parent.group!=b.parent || b.from>0 && parent.number!=b.from)continue;
                    var rng=new System.Random(unchecked(p.seed ^ (g+1)*48611 ^ parent.number*1999));
                    float Unit()=>(float)rng.NextDouble();
                    Vector3 Noise()=>new Vector3(Unit()-.5f,Unit()-.5f,Unit()-.5f);
                    float twist=Unit()*Mathf.PI*2;
                    for(int j=0;j<Copies(b);j++) {
                        if(result.Count-roots>=Limit)throw Error("整发超过 96 朵子花，减少数量或只选一朵母花。");
                        stars+=l.count;
                        if(stars>StarLimit)throw Error("子花总星数超过 4200，减少每朵星数或分裂数量。");
                        var v=Quaternion.Euler(b.angles)*Direction(b,j,twist)*b.spread;
                        var d=b.target+v;
                        float scatter=d.magnitude*b.scatterSpace;
                        d+=Noise()*scatter;
                        float t=parent.open+b.wait+j*b.stagger;
                        var e=new Bloom{page=roots+g,group=g,number=++number,depth=parent.depth+1,
                            seed=rng.Next(),layer=l,depart=t,open=t+b.travel+Unit()*b.scatterTime,
                            start=parent.at,at=parent.at+d,
                            a=parent.at+.48f*d+b.first+Noise()*(scatter*.22f),
                            b=parent.at+.82f*d+b.second+Noise()*(scatter*.13f)};
                        if(e.open>Competition.Seconds)throw Error("最晚一朵须在主花开后 6 秒内绽放，请缩短等待、飞行或间隔。");
                        result.Add(e);
                    }
                }
                if(number==0)throw Error("找不到选定的母花，改选「全部」或现有编号。");
            }
            return result;
        }
    }
}
