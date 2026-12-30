using System;
using UnityEngine;

namespace Hanabi
{
    // Each route uses four rows of the emission texture. All distances in metres.
    // 0: ascent XYZ / intensity. 1: local wind XZ / rotation cos,sin.
    // 2: shell centre XZ / local wind XZ. 3: advected air XZ / displacement gradient per 100 m.
    static class Flight
    {
        public const int Variants=16, Rows=4;
        public static int Count(ShellPreset p)=>p.varyFlight?Variants:1;
        // X/Z are metres, Y is a fraction of break height. Use the same Hermite
        // tangent on both sides of each key even when adjoining durations differ.
        public static Vector3 Curve(Vector3[] points,float u,float[] arrival=null)
        {
            int last=points.Length-1;
            Vector3 At(int n) {
                if(n<=0)return Vector3.zero;
                var v=points[Math.Min(n,last)];
                if(n>=last)v.y=1;
                return v;
            }
            float x=Mathf.Clamp01(u)*last;
            int i=Mathf.Min(last-1,(int)x);
            float k=x-i;
            var a=At(i);var b=At(i+1);
            var m=i==0?b:.5f*(b-At(i-1));
            var n=i+1==last?Vector3.zero:.5f*(At(i+2)-a);
            if(arrival!=null && arrival.Length==points.Length) {
                i=0;
                while(i+1<last && u>arrival[i+1])i++;
                float dt=arrival[i+1]-arrival[i];
                k=Mathf.InverseLerp(arrival[i],arrival[i+1],u);
                a=At(i);b=At(i+1);
                m=i==0?b:(b-At(i-1))*(dt/Mathf.Max(.001f,arrival[i+1]-arrival[i-1]));
                n=i+1==last?Vector3.zero:(At(i+2)-a)*(dt/Mathf.Max(.001f,arrival[i+2]-arrival[i]));
            }
            var q=Vector3.Lerp(a,b,k*k*(3-2*k))+k*(1-k)*((1-k)*m-k*n);
            q.y=Mathf.Clamp(q.y,Mathf.Min(a.y,b.y),Mathf.Max(a.y,b.y));
            return q;
        }
        public static void Write(ShellPreset p, Color[] data, int width, int first)
        {
            if(!(p.launchSpread>=0 && p.launchSpread<=4 && p.gust>=0 && p.gust<=4 &&
                 p.shear.magnitude<=6))throw new ArgumentException("检查发射偏角、阵风和风切变（每百米不超过 6 m/s）");
            var seeds=new System.Random(unchecked(p.seed*997+821));
            for(int route=0;route<Count(p);route++) {
                var rng=new System.Random(seeds.Next());
                float Unit()=>(float)rng.NextDouble();
                float phi=Unit()*6.283185f, theta=Unit()*6.283185f, yaw=Unit()*6.283185f;
                var slope=new Vector2(Mathf.Cos(theta),Mathf.Sin(theta))*
                    (Mathf.Sqrt(Unit())*Mathf.Tan(p.launchSpread*Mathf.Deg2Rad));
                Vector2 Air(float h,float time) {
                    var eddy=new Vector2(
                        Mathf.Sin(.041f*h+time*1.21f+phi)+.36f*Mathf.Sin(h*.115f-time*.71f+theta),
                        Mathf.Cos(h*.056f-time*.88f+theta)+.43f*Mathf.Sin(time*2.45f+phi));
                    return p.wind+p.shear*(h*.01f)+p.gust*.69f*eddy;
                }
                int row=(first+Rows*route)*width;
                float dt=p.ascent/(width-1);
                // Constrain both authored apex and ascent time; vertical velocity is zero at break.
                float bend=Mathf.Clamp(1-4.905f*p.ascent*p.ascent/p.height,0,.32f);
                float Height(float u) {
                    float v=(1-u)*(1-u);
                    return p.height*(1-v*(1-bend+bend*v));
                }
                var velocity=slope*(p.height*2*(1+bend)/p.ascent);
                var center=Vector2.zero;
                for(int j=0;j<width;j++) {
                    float u=j/(width-1f),h=Height(u),time=u*p.ascent;
                    var path=Vector3.zero;
                    if(p.launch.custom) {
                        path=Curve(p.launch.points,u,p.launch.arrival);
                        h=p.height*path.y;
                    }
                    var air=Air(h,time);
                    if(j>0) {
                        var prev=velocity;
                        velocity=Vector2.Lerp(velocity,air,1-Mathf.Exp(-dt*(.13f+.14f*(1-u))));
                        center+=(prev+velocity)*(.5f*dt);
                    }
                    float fire=.86f+.09f*Mathf.Sin(time*12.4f+phi)+.05f*Mathf.Sin(time*31+theta);
                    data[row+j]=new Color(center.x,h,center.y,fire);
                    if(p.launch.custom)data[row+j]=new Color(path.x+center.x*p.launch.drift,h,path.z+center.y*p.launch.drift,fire);
                    data[row+width+j]=new Color(air.x,air.y,Mathf.Cos(yaw),Mathf.Sin(yaw));
                }
                if(p.launch.custom) {
                    var apex=data[row+width-1];
                    center=new Vector2(apex.r,apex.b);
                    velocity*=p.launch.drift;
                }
                var cloud=center;
                var gradient=Vector2.zero;
                dt=Competition.Seconds/(width-1);
                for(int j=0;j<width;j++) {
                    float t=j*dt;
                    var air=Air(p.height-3*t*t,p.ascent+t);
                    if(j>0) {
                        var prev=velocity;
                        velocity=Vector2.Lerp(velocity,air,1-Mathf.Exp(-dt*1.34f));
                        center+=(prev+velocity)*(.5f*dt);
                        cloud+=air*dt;
                        gradient+=p.shear*dt;
                    }
                    data[row+2*width+j]=new Color(center.x,center.y,air.x,air.y);
                    data[row+3*width+j]=new Color(cloud.x,cloud.y,gradient.x,gradient.y);
                }
            }
        }
    }
}
