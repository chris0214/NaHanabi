using System;
using UnityEngine;

namespace Hanabi
{
    // Coordinates in the plane spanned by launch direction and +Y.
    internal static class Orbit
    {
        internal const int Width=128, Height=32;
        internal struct State
        {
            public double ax,ay,vx,vy;
            public State(double x,double y,double u,double v){ax=x;ay=y;vx=u;vy=v;}
            public static State operator +(State a,State b) => new State(a.ax+b.ax,a.ay+b.ay,a.vx+b.vx,a.vy+b.vy);
            public static State operator *(State a,double t) => new State(a.ax*t,a.ay*t,a.vx*t,a.vy*t);
        }

        internal static void Fill(Color[] data,int page,double speed,double life,double drag)
        {
            double step=life/((Width-1)*12);
            for(int row=0;row<Height;row++)
            {
                double u=1-row/(Height-1.0), mu=1-2*u*u;
                State D(State q,double t)
                {
                    var rate=drag*(1+.65*t/life)*Math.Sqrt(Math.Max(0,q.vx*q.vx+q.vy*q.vy+2*q.vx*q.vy*mu));
                    return new State(q.vx,q.vy,-rate*q.vx,-9.81-rate*q.vy);
                }
                var s=new State(0,0,speed,0);
                int offset=(page*Height+row)*Width;
                data[offset]=Color.clear;
                for(int i=0;i<(Width-1)*12;i++)
                {
                    double t=i*step;
                    var a=D(s,t);
                    var b=D(s+a*(step*.5),t+step*.5);
                    var c=D(s+b*(step*.5),t+step*.5);
                    var d=D(s+c*step,t+step);
                    s=s+(a+b*2+c*2+d)*(step/6);
                    if(i%12==11) data[offset+i/12+1]=new Color((float)s.ax,(float)s.ay,0,1);
                }
            }
        }

        // Invert the horizontal endpoint for the diameter control.
        internal static float Speed(float radius,float life,float drag)
        {
            double Radius(double speed)
            {
                double vx=speed,vy=0,x=0,dt=life/512.0;
                for(int i=0;i<512;i++)
                {
                    double k=drag*(1+.65*i/512.0), r=k*Math.Sqrt(vx*vx+vy*vy);
                    double mx=vx*(1-r*dt*.5),my=vy-(9.81+r*vy)*dt*.5;
                    r=drag*(1+.65*(i+.5)/512.0)*Math.Sqrt(mx*mx+my*my);
                    x+=dt*mx; vx-=dt*r*mx; vy-=dt*(9.81+r*my);
                }
                return x;
            }
            double lo=0,hi=320;
            if(Radius(hi)<radius) throw new ArgumentException("目标花径过大，请延长寿命或降低阻力");
            for(int i=0;i<24;i++){
                double m=.5*(lo+hi);
                if(Radius(m)<radius)lo=m;else hi=m;
            }
            return (float)hi;
        }

        internal static Texture2D Texture(Color[] pixels)
        {
            var tex=new Texture2D(Width,pixels.Length/Width,TextureFormat.RGHalf,false,true);
            tex.wrapMode=TextureWrapMode.Clamp;
            tex.filterMode=FilterMode.Bilinear;
            tex.SetPixels(pixels); tex.Apply(false,false);
            return tex;
        }

        public static Vector3[] Directions(int count,int seed,bool fibonacci)
        {
            var rng=new System.Random(seed);
            Vector3 Unit(double h,double a)
            {
                double r=Math.Sqrt(Math.Max(0,1-h*h));
                return new Vector3((float)(r*Math.Cos(a)),(float)h,(float)(r*Math.Sin(a)));
            }
            var rotation=Quaternion.Euler(rng.Next(360),rng.Next(360),rng.Next(360));
            var points=new Vector3[count];
            for(int i=0;i<count;i++)
            {
                if(fibonacci){
                    points[i]=rotation*Unit(1-2*(i+.5)/count,i*Math.PI*(3-Math.Sqrt(5)));
                    continue;
                }
                // Best-candidate sampling. Prefixes remain usable for density changes.
                float best=-1;
                for(int j=0;j<36;j++)
                {
                    Vector3 p=Unit(2*rng.NextDouble()-1,2*Math.PI*rng.NextDouble());
                    float nearest=5;
                    for(int n=0;n<i && nearest>best;n++) nearest=Math.Min(nearest,(p-points[n]).sqrMagnitude);
                    if(nearest>best){best=nearest;points[i]=p;}
                }
            }
            return points;
        }
    }
}
