using System;
using UnityEngine;
using Shape=Hanabi.ShellPreset.Shape;
using Form=Hanabi.ShellPreset.Form;

namespace Hanabi
{
    // Pattern coordinates are radial displacement factors. Do not normalize
    // them: their lengths encode the interior of hearts, stars and drawings.
    static class Patterns
    {
        public static readonly string[] Names={"球壳","满天星","圆环","扇面","棕榈枝","爱心","多角星","花瓣","螺旋","手绘"};
        const float Tau=2*Mathf.PI;

        public static Vector3[] Sample(ShellPreset.Layer layer,int seed,bool fibonacci)
        {
            var f=layer.form;
            int count=layer.count;
            if(!f.Active)return Orbit.Directions(count,seed,fibonacci);
            var rot=Quaternion.Euler(f.angles);
            var rng=new System.Random(seed);
            float Unit()=>(float)rng.NextDouble();
            float Noise()=>Unit()*2-1;
            var points=f.shape==Shape.Shell || f.shape==Shape.Filled ?
                Orbit.Directions(count,seed,fibonacci):new Vector3[count];
            Vector2[] line=null;
            bool loop=true;
            if(f.shape==Shape.Sketch) {line=f.outline;loop=f.closed;}
            if(f.shape==Shape.Heart || f.shape==Shape.Petals || f.shape==Shape.Star) {
                int n=f.shape==Shape.Star?2*f.branches:360;
                line=new Vector2[n];
                for(int i=0;i<n;i++) {
                    float a=i*Tau/n;
                    float s=Mathf.Sin(a),c=Mathf.Cos(a);
                    if(f.shape==Shape.Heart)line[i]=new Vector2(s*s*s,
                        (13*c-5*Mathf.Cos(2*a)-2*Mathf.Cos(3*a)-Mathf.Cos(4*a)+2)/16f);
                    else {
                        float r=f.shape==Shape.Star?(i%2==0?1:.43f):.66f+.34f*Mathf.Cos(f.branches*a);
                        line[i]=new Vector2(s,c)*r;
                    }
                }
            }
            // Resample by arc length, independent of mouse event density.
            if(f.shape==Shape.Sketch && f.strokeStarts?.Length>0) {
                SampleStrokes(f,points);
            } else if(line!=null) {
                if(line.Length<2)throw new ArgumentException("请在画板上画一条线，至少需要两个点。");
                int edges=line.Length-(loop?0:1);
                var lengths=new float[edges+1];
                for(int j=1;j<=edges;j++)
                    lengths[j]=lengths[j-1]+Vector2.Distance(line[j-1],line[j%line.Length]);
                if(lengths[edges]<.001f)throw new ArgumentException("手绘轮廓太短，请重新画一条线。");
                int edge=1;
                for(int i=0;i<count;i++) {
                    float dist=lengths[edges]*i/(loop?count:count-1);
                    while(edge<edges && lengths[edge]<dist)edge++;
                    points[i]=Vector2.Lerp(line[edge-1],line[edge%line.Length],
                        Mathf.InverseLerp(lengths[edge-1],lengths[edge],dist));
                }
            }
            for(int i=0;i<count;i++) {
                float u=i/(count-1f),a=Tau*i/count;
                Vector3 p=points[i];
                switch(f.shape) {
                    case Shape.Filled:p*=Mathf.Pow(Unit(),1f/3);break;
                    case Shape.Ring:p=new Vector3(Mathf.Sin(a),Mathf.Cos(a),0);break;
                    case Shape.Fan:
                        a=(u-.5f)*f.arc*Mathf.Deg2Rad;
                        p=new Vector3(Mathf.Sin(a),Mathf.Cos(a),0)*(.56f+.44f*Unit());break;
                    case Shape.Palm:
                        int branch=i%f.branches;
                        a=Tau*branch/f.branches;
                        float pitch=.3f+.45f*(.5f+.5f*Mathf.Cos(branch*37));
                        p=new Vector3(Mathf.Sin(a),pitch,Mathf.Cos(a)).normalized*(.72f+.28f*Unit());break;
                    case Shape.Spiral:
                        a=Tau*(u*1.72f+(i%f.branches)/(float)f.branches);
                        p=new Vector3(Mathf.Sin(a),Mathf.Cos(a),0)*Mathf.Sqrt(.014f+.986f*u);break;
                }
                if(f.shape!=Shape.Shell)p+=new Vector3(Noise(),Noise(),Noise())*(f.thickness*.15f);
                p.y*=f.aspect;
                points[i]=rot*p;
            }
            return points;
        }

        // Give each stroke its own arc-length scale, without interpolating between pen lifts.
        static void SampleStrokes(Form f,Vector3[] output)
        {
            int strokes=f.strokeStarts.Length+1;
            int Start(int s)=>s==0?0:s==strokes?f.outline.Length:f.strokeStarts[s-1];
            var lengths=new float[strokes][];
            float total=0;
            for(int s=0;s<strokes;s++){
                int a=Start(s),n=Start(s+1)-a;
                var d=lengths[s]=new float[n+(f.closed?1:0)];
                for(int i=1;i<d.Length;i++)d[i]=d[i-1]+Vector2.Distance(f.outline[a+i-1],f.outline[a+i%n]);
                total+=d[d.Length-1];
            }
            int extra=output.Length-2*strokes,write=0;
            float consumed=0;
            for(int s=0;s<strokes;s++) {
                var d=lengths[s];int a=Start(s),n=Start(s+1)-a;
                float length=d[d.Length-1];consumed+=length;
                int end=s==strokes-1?output.Length:2*(s+1)+Mathf.RoundToInt(extra*consumed/total);
                int count=end-write,edge=1;
                for(int i=0;i<count;i++){
                    float target=length*i/(f.closed?count:count-1);
                    while(edge<d.Length-1 && d[edge]<target)edge++;
                    output[write++]=Vector2.Lerp(f.outline[a+edge-1],f.outline[a+edge%n],
                        Mathf.InverseLerp(d[edge-1],d[edge],target));
                }
            }
        }
        public static string Error(ShellPreset p)
        {
            if(p.launch.custom) {
                if(!p.competition)return "自定义升空需要在整体页启用竞技菊。";
                var points=p.launch.points;
                if(points==null || points.Length<2 || points.Length>24)return "升空路线需要 2 至 24 个控制点。";
                var times=p.launch.arrival;
                if(times!=null && times.Length>0) {
                    if(times.Length!=points.Length || times[0]!=0 || times[times.Length-1]!=1)
                        return "升空到达时间无效，请点等时分配。";
                    for(int j=1;j<times.Length;j++)if(!(times[j]>times[j-1]))
                        return "升空到达时间必须递增，请点等时分配。";
                }
                for(int i=0;i<points.Length;i++){
                    var q=points[i];
                    if(!(Mathf.Abs(q.x)<=120 && Mathf.Abs(q.z)<=120 && q.y>=0 && q.y<=1))
                        return "升空点 "+(i+1)+" 超出范围。水平 ±120 米，高度比例 0 到 1。";
                }
            }
            foreach(var l in p.layers) {
                if(l==null)continue;
                var f=l.form;
                if(!p.competition && f.Active)return "花型与独立运动需要在整体页启用竞技菊。";
                var problem=FormError(f,l.count);
                if(problem!=null)return problem;
            }
            return null;
        }
        internal static string FormError(Form f,int stars)
        {
            if(!(f.branches>=2 && f.branches<=24 && f.aspect>=.1f && f.aspect<=1.5f &&
                f.delay>=0 && f.delay<=1.5f && f.gravity>=0 && f.gravity<=2.5f &&
                f.offset.magnitude<=150 && Mathf.Abs(f.spin)<=360))return "花型参数超出范围，花心偏移合量上限 150 米。";
            if(f.shape==Shape.Sketch && (f.outline==null || f.outline.Length<2))return "请选择手绘层，在画板上画一条线。";
            if(f.shape==Shape.Sketch && f.strokeStarts?.Length>0) {
                int strokes=f.strokeStarts.Length+1,at=0;
                if(stars<2*strokes)return "每笔至少需要两颗星，请将星点数量调到 "+2*strokes+" 以上。";
                for(int s=0;s<strokes;s++){
                    int end=s==strokes-1?f.outline.Length:f.strokeStarts[s];
                    if(end>f.outline.Length || end<at+2)return "手绘笔画不完整，请在画板中重新绘制。";
                    float length=0;
                    for(int j=at+1;j<end;j++)length+=Vector2.Distance(f.outline[j-1],f.outline[j]);
                    if(!(length>.001f))return "第 "+(s+1)+" 笔太短，请重新绘制。";
                    at=end;
                }
            }
            return null;
        }
    }
}
