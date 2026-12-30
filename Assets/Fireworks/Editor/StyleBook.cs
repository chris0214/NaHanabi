using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using L=Hanabi.ShellPreset.Layer;
using Shape=Hanabi.ShellPreset.Shape;

namespace Hanabi
{
    static class StyleBook
    {
        public const string Folder=Examples.Folder+"/Styles";
        public const string Thumbs="Assets/Fireworks/Editor/Thumbnails";
        public static readonly string[] Names;
        public static readonly float[] Times;
        public static readonly int ChinaStart;
        static StyleBook() {
            var names=new List<string>{"三重芯菊","牡丹","锦冠垂柳","金棕榈","千轮","闪烁星云",
                "双彩环","土星","爱心","五角星","八瓣花","旋涡","扇形花束","交错花束","笑脸"};
            var times=new List<float>{1.13f,1.28f,2.55f,1.86f,1.5f,1.85f,1.35f,1.38f,1.25f,1.25f,1.38f,1.23f,1.31f,1.47f,1.3f};
            ChinaStart=names.Count;
            foreach(var entry in ChinaStyles.Book){names.Add(entry.name);times.Add(entry.time);}
            Names=names.ToArray();Times=times.ToArray();
        }
        public static string Path(int index)=>index==0?Examples.Sample:Folder+"/"+Names[index]+".asset";
        public static string Thumb(int index)=>Thumbs+"/flower"+index+".png";
        public static readonly string[] Paths={"直上","斜升","弧线","S 弯","螺旋","折返"};
        public static Vector3[] Route(int kind)
        {
            int segments=kind==4?16:6;
            var points=new Vector3[segments+1];
            for(int i=0;i<=segments;i++) {
                float u=i/(float)segments, h=1-(1-u)*(1-u);
                float k=Mathf.PI*u;
                var v=new Vector3(0,h,0);
                switch(kind) {
                    case 1:v.x=36*h;v.z=12*h;break;
                    case 2:v.x=34*Mathf.Sin(k);v.z=-18*u;break;
                    case 3:v.x=19*Mathf.Sin(k*2);v.y=u;break;
                    case 4:v.x=15*Mathf.Sin(4*k);v.z=15*(1-Mathf.Cos(4*k));v.y=u;break;
                    case 5:v.x=-39*Mathf.Sin(k)+19*u;v.y=u+.18f*Mathf.Sin(k);break;
                }
                points[i]=v;
            }
            return points;
        }
        static Color C(int hex)=>new Color((hex>>16)/255f,((hex>>8)&255)/255f,(hex&255)/255f);
        const int Gold=0xffbc68, Ice=0x9bccff, Rose=0xff2154, Jade=0x32ffd1, Violet=0x995eff, Snow=0xfff2df;
        internal static ShellPreset Make(int index)
        {
            if(index>=ChinaStart)return ChinaStyles.Make(index-ChinaStart);
            var p=Competition.Sample();
            if(index==0)return p;
            p.name=Names[index];
            p.scatter=.011f;p.breakup=.13f;p.haze=.45f;p.dust=12;
            var layers=new List<L>();
            L Add(Shape shape,int count,float radius,int start,int end,float tail=0,float life=2.8f) {
                var l=new L(layers.Count+1,count,radius,tail,C(start),C(end)){
                    change=.25f,reveal=C(start),second=.63f,third=.89f,finale=C(Gold),
                    energy=1.45f,life=life,drag=.016f,cutoff=.8f,corona=.18f
                };
                l.form.shape=shape;
                layers.Add(l);
                return l;
            }
            void Flat() {p.breakup=.01f;p.scatter=.005f;p.haze=.24f;}
            switch(index) {
                case 1:
                    Add(Shape.Shell,590,75,Rose,Violet);
                    Add(Shape.Shell,155,34,Ice,Snow);break;
                case 2:
                    p.dust=24;p.breakup=.55f;p.scatter=.05f;
                    var willow=Add(Shape.Shell,246,72,Gold,Gold,1.42f,4);
                    willow.form.gravity=1.63f;willow.drag=.029f;willow.cutoff=.98f;willow.glint=.43f;
                    Add(Shape.Filled,135,42,Snow,Gold,.76f,3.3f).form.gravity=1.55f;
                    break;
                case 3:
                    p.dust=30;p.breakup=.4f;
                    var palm=Add(Shape.Palm,105,83,Gold,Gold,1.46f,3.9f);
                    palm.form.branches=10;palm.form.thickness=.34f;palm.form.gravity=2.3f;
                    palm.cutoff=.98f;palm.drag=.026f;
                    Add(Shape.Palm,90,48,Snow,Gold,.95f,3.3f).form.thickness=.4f;break;
                case 4:
                    p.breakup=.35f;p.dust=7;
                    for(int i=0;i<8;i++) {
                        float a=2*Mathf.PI*i/8;
                        var l=Add(Shape.Shell,74,18,i%2==0?Rose:Ice,Gold,.25f,1.93f);
                        l.form.offset=new Vector3(49*Mathf.Cos(a),49*Mathf.Sin(a),12*Mathf.Cos(3*a));
                        l.form.delay=.58f+.14f*(i%3);l.change=.44f;
                    }
                    break;
                case 5:
                    p.breakup=.62f;p.scatter=.084f;
                    Add(Shape.Filled,675,81,Ice,Violet,.16f,3.55f).glint=1;
                    Add(Shape.Filled,320,67,Gold,Snow,.12f,3.67f).glint=.95f;break;
                case 6:
                    Flat();
                    Add(Shape.Ring,150,78,Ice,Gold).form.thickness=.06f;
                    Add(Shape.Ring,105,51,Rose,Jade).form.thickness=.08f;break;
                case 7:
                    Flat();
                    Add(Shape.Ring,240,87,Gold,Rose).form.angles=new Vector3(41,0,29);
                    Add(Shape.Shell,325,40,Violet,Ice,.32f);break;
                case 8:
                    Flat();
                    Add(Shape.Heart,200,73,Rose,Gold).form.thickness=.045f;
                    Add(Shape.Heart,144,55,0xff90bf,Rose).form.delay=.23f;break;
                case 9:
                    Flat();
                    Add(Shape.Star,240,76,Gold,Ice).form.branches=5;
                    Add(Shape.Star,142,50,Ice,Gold).form.branches=5;break;
                case 10:
                    Flat();
                    Add(Shape.Petals,420,80,0xff5897,Violet,.13f).form.branches=8;
                    Add(Shape.Filled,112,15,Gold,Snow,.14f);break;
                case 11:
                    Flat();
                    var vortex=Add(Shape.Spiral,349,74,Jade,Ice,.14f);
                    vortex.form.spin=69;vortex.form.branches=3;
                    break;
                case 12:
                    p.launch.custom=true;p.launch.points=Route(1);
                    p.height=85;p.ascent=2.75f;
                    Add(Shape.Fan,160,67,Gold,Rose,.74f).form.arc=135;
                    Add(Shape.Fan,67,43,Rose,Snow,.46f).form.arc=110;break;
                case 13:
                    p.height=88;p.ascent=3;
                    for(int i=-1;i<=1;i++){
                        var l=Add(Shape.Fan,60,66,i==0?Gold:Ice,Rose,.75f);
                        l.form.arc=44;l.form.angles.z=-27*i;
                        l.form.offset.x=i*23;l.form.delay=(i+1)*.3f;
                    }
                    break;
                case 14:
                    Flat();
                    Add(Shape.Ring,192,76,Gold,Gold);
                    for(int i=-1;i<=1;i+=2){
                        var eye=Add(Shape.Sketch,26,13,Jade,Ice);
                        eye.form.outline=new[]{new Vector2(-1,0),Vector2.up,Vector2.right};
                        eye.form.closed=false;eye.form.offset=new Vector3(18*i,9,0);
                    }
                    var smile=Add(Shape.Sketch,60,38,Rose,Rose);
                    smile.form.closed=false;
                    smile.form.outline=new Vector2[26];
                    for(int i=0;i<26;i++){
                        float u=i/12.5f-1;
                        smile.form.outline[i]=new Vector2(u,.52f*u*u-.78f);
                    }
                    break;
            }
            p.layers=layers.ToArray();
            return p;
        }

        // Sample creation never overwrites an artist's existing preset.
        public static void Install()
        {
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(Examples.Folder,"Styles");
            for(int i=1;i<Names.Length;i++)
                if(!AssetDatabase.LoadMainAssetAtPath(Path(i)))AssetDatabase.CreateAsset(Make(i),Path(i));
        }
    }
}
