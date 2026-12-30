using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Shape=Hanabi.ShellPreset.Shape;
using Layer=Hanabi.ShellPreset.Layer;
using Branch=Hanabi.ShellPreset.Branch;
using Layout=Hanabi.ShellPreset.Layout;

namespace Hanabi
{
    // Append entries only. The order also identifies thumbnail files and the sample score.
    static class ChinaStyles
    {
        public const int NewStart=20;
        public static readonly (string name,float time,string hint)[] Book={
            ("孔雀开屏",1.84f,"低空扇面 · 金羽追着翠蓝眼斑展开"),
            ("国色天香",1.65f,"高空主花 · 四层红牡丹由外向内绽放"),
            ("浏阳金瀑",3.15f,"压轴 · 横向分裂后落下长短交错的金雨"),
            ("七彩虹桥",1.61f,"低空扇面 · 七道彩弧从外向内依次点亮"),
            ("蓝焰流星",1.92f,"追逐 · 蓝白彗尾斜划过天空，适合横排"),
            ("火树银花",1.91f,"低空分裂 · 枝头二次绽放银色碎星"),
            ("水上芙蓉",1.76f,"低空造型 · 双层莲瓣与碧色水纹"),
            ("寒梅报春",1.89f,"造型 · 金枝上错落绽放五瓣红梅"),
            ("双鱼戏珠",1.51f,"造型 · 朱红与冰蓝两条锦鲤绕珠回旋"),
            ("蝶恋花",1.67f,"造型 · 蝶翼舒展，花朵依次开放"),
            ("千里江山",1.72f,"造型 · 远山、近水和初升的金日"),
            ("祥云绕月",1.53f,"造型 · 金色圆月穿过两层如意云纹"),
            ("凤羽流光",1.24f,"中空扇面 · 两翼分次舒展，中心挑出金羽"),
            ("星河入梦",1.58f,"旋转主花 · 蓝紫双臂包裹白色星核"),
            ("紫藤花雨",2.46f,"垂落分裂 · 紫色花穗逐节垂下"),
            ("万家灯火",1.81f,"造型 · 红灯笼、金色流苏与零星灯火"),
            ("锦绣花团",2.52f,"双级分裂 · 粉色花球再散出青色小花"),
            ("金桂飘香",2.36f,"高空主花 · 金色星簇逐一闪烁，适合两翼"),
            ("风火轮",1.55f,"旋转造型 · 红金双轮反向转动"),
            ("盛世华章",2.18f,"压轴 · 红球、金冠和二次银闪先后展开"),
            ("霜蓝金冠",1.92f,"高空主花 · 冰蓝内芯映衬金色细柳"),
            ("绯樱时雨",2.03f,"分裂 · 绯红花枝上依次点亮浅粉樱花"),
            ("海上生明月",1.83f,"低空造型 · 碧波上托起一轮金月"),
            ("流萤入夏",2.22f,"低空分裂 · 翠色星群穿过金色草穗"),
            ("琉璃绣球",1.6f,"旋转造型 · 三道倾斜彩环绕着星核交织"),
            ("朱雀衔珠",1.63f,"低空扇面 · 双翼上挑，玉珠接力绽放"),
            ("银霜垂柳",2.69f,"高空主花 · 银丝垂落后露出淡紫星芒"),
            ("绮罗花窗",1.67f,"造型 · 交错的朱金窗棂内嵌青玉团花"),
            ("霓裳水袖",1.64f,"低空追逐 · 桃红与水蓝两束星火交错舒展"),
            ("赤焰龙鳞",2.07f,"分裂 · 弧形金线抛出层层赤红鳞环"),
            ("青瓷碎玉",2.11f,"高空分裂 · 青绿星壳裂成白色碎星"),
            ("万紫千红",2.38f,"压轴 · 三层金花托起紫红双色花簇")
        };
        const int Gold=0xffb247,Amber=0xff6818,Ice=0x72bfff,Snow=0xfff5e4,Red=0xff1426,
            Pink=0xff467f,Jade=0x20ffaf,Blue=0x205aff,Purple=0x9c48ff,Teal=0x00eaff;
        const float Tau=PI*2;
        static Vector2 V(float x,float y)=>new Vector2(x,y);
        static Color C(int hex)=>new Color((hex>>16)/255f,((hex>>8)&255)/255f,(hex&255)/255f);
        static Vector2 Polar(float a)=>V(Cos(a),Sin(a));
        static Vector2[] Curve(Func<float,Vector2> fn,int n=60) {
            var line=new Vector2[n+1];for(int j=0;j<=n;j++)line[j]=fn(j/(float)n);return line;
        }
        static Vector2[] Oval(float x,float y,float rx,float ry)=>Curve(u=>V(x+rx*Cos(u*Tau),y+ry*Sin(u*Tau)));
        static void Sketch(Layer l,params Vector2[][] strokes) {
            var f=l.form;f.shape=Shape.Sketch;f.closed=false;
            var points=new List<Vector2>();
            f.strokeStarts=new int[strokes.Length-1];
            for(int j=0;j<strokes.Length;j++){
                if(j>0)f.strokeStarts[j-1]=points.Count;
                points.AddRange(strokes[j]);
            }
            f.outline=points.ToArray();
        }
        public static ShellPreset Make(int id){
            var p=Competition.Sample();p.name=Book[id].name;p.seed=7193+id*113;
            p.scatter=.011f;p.haze=.39f;p.breakup=.14f;p.dust=10;p.colorSpread=.11f;
            var layers=new List<Layer>();var branches=new List<Branch>();
            void Low(float h=65){p.height=h;p.ascent=h*.023f+.82f;}
            void Art(){p.scatter=.002f;p.haze=.19f;p.breakup=.016f;p.dust=4;p.colorSpread=.07f;}
            Layer MakeLayer(Shape shape,int count,float radius,int a,int b,float tail,float life,int key){
                var l=new Layer(key,count,radius,tail,C(a),C(b)){
                    life=life,drag=.014f,change=.23f,reveal=C(a),second=.67f,third=.88f,finale=C(b),
                    cutoff=.84f,energy=1.25f,corona=.23f};
                l.form.shape=shape;
                return l;
            }
            Layer Add(Shape shape,int n,float r,int a,int b,float tail=.12f,float life=2.86f,float delay=0){
                var l=MakeLayer(shape,n,r,a,b,tail,life,layers.Count+1);
                l.form.delay=delay;layers.Add(l);return l;
            }
            Layer Ink(int n,int color,int end,float delay=0,float r=89){
                var l=Add(Shape.Sketch,n,r,color,end,.045f,2.88f,delay);
                l.form.gravity=.38f;l.energy=1.48f;return l;
            }
            Layer Fan(int n,float r,float arc,float z,int color,int end,float tail,float delay=0,float life=2.6f){
                var l=Add(Shape.Fan,n,r,color,end,tail,life,delay);
                l.form.arc=arc;l.form.angles.z=z;l.form.thickness=.06f;return l;
            }
            Branch Bud(string title,Layout layout,int copies,float spread,Vector2 at,float flight,Shape shape,
                int n,float size,int color,int end,float tail,float life=1.55f) {
                var b=new Branch{title=title,layout=layout,copies=copies,spread=spread,target=at,
                    travel=flight,tint=C(color),first=Vector3.up*6,second=Vector3.up*4,
                    flower=MakeLayer(shape,n,size,color,end,tail,life,40+branches.Count)};
                branches.Add(b);return b;
            }
            switch(id) {
                case 0:{
                    Low(51);Art();
                    Fan(158,91,146,0,Jade,Teal,.89f).form.gravity=.55f;
                    Fan(101,63,135,0,Gold,Amber,.58f,.18f).form.gravity=.55f;
                    var eyes=Bud("翎眼",Layout.Fan,13,76,Vector2.zero,1.16f,Shape.Ring,31,7,Teal,Blue,.06f);
                    eyes.arc=149;eyes.light=1.5f;eyes.trail=.88f;eyes.tint=C(Gold);eyes.stagger=.015f;
                    var core=Bud("翎心",Layout.Fan,13,76,Vector2.zero,1.16f,Shape.Filled,12,2.6f,Gold,Red,0);
                    core.arc=149;core.stagger=eyes.stagger;core.light=0;
                    break;
                }
                case 1:{
                    p.height=145;p.breakup=.27f;p.haze=.36f;p.scatter=.029f;
                    var shell=Add(Shape.Shell,525,90,Red,Pink,.38f,3.48f);
                    shell.reveal=C(0xff052a);shell.finale=C(Gold);shell.corona=.76f;
                    Add(Shape.Filled,263,65,0xff4178,Red,.15f,2.97f,.19f).glint=.46f;
                    Add(Shape.Shell,145,42,0xffabb1,Pink,.26f,2.83f,.34f);
                    Add(Shape.Palm,88,31,Gold,Amber,.71f,2.37f,.47f).form.branches=16;
                    break;
                }
                case 2:{
                    p.height=158;p.dust=17;p.scatter=.024f;p.haze=.35f;p.breakup=.38f;
                    Add(Shape.Ring,130,83,Gold,Amber,.65f,1.79f).form.aspect=.22f;
                    var rain=Bud("金丝垂幕",Layout.Line,22,78,V(0,21),.79f,Shape.Fan,15,79,Gold,Amber,1.39f,3.68f);
                    rain.flower.form.angles.z=180;rain.flower.form.arc=19;rain.flower.form.gravity=1.68f;
                    rain.flower.cutoff=.98f;rain.flower.glint=.38f;rain.scatterTime=.78f;rain.trail=.93f;
                    rain.first=Vector3.up*32;rain.second=Vector3.up*21;rain.scatterSpace=.24f;
                    var fringe=Bud("银丝",Layout.Line,21,79,V(0,14),1.37f,Shape.Fan,9,59,Snow,Gold,1.49f,3.11f);
                    fringe.flower.form.angles.z=180;fringe.flower.form.arc=26;fringe.flower.cutoff=.98f;
                    fringe.scatterSpace=.21f;fringe.scatterTime=.77f;fringe.flower.glint=.64f;fringe.light=.21f;
                    break;
                }
                case 3:{
                    Low(43);Art();
                    int[] colors={Red,Amber,0xffda28,0x52ff58,Teal,Blue,Purple};
                    for(int i=0;i<7;i++){
                        var arc=Ink(180-12*i,colors[i],colors[i],i*.047f,96-8*i);
                        Sketch(arc,Curve(u=>Polar(PI*u),100));arc.form.gravity=.27f;
                    }
                    break;
                }
                case 4:{
                    p.height=136;p.ascent=3.5f;p.dust=11;p.haze=.18f;
                    var strip=Add(Shape.Ring,108,58,Blue,Teal,.28f,1.45f);
                    strip.form.aspect=.11f;strip.form.angles.z=-14;strip.energy=.75f;
                    var rain=Bud("斜掠",Layout.Line,16,62,V(12,18),.56f,Shape.Fan,12,87,0x6cdeff,Blue,1.29f,1.97f);
                    rain.angles.z=-14;rain.flower.form.arc=6;rain.flower.form.angles.z=146;
                    rain.flower.cutoff=.96f;rain.stagger=.053f;rain.flower.glint=.36f;rain.scatterSpace=.18f;
                    rain.flower.form.thickness=.11f;rain.flower.energy=2.1f;rain.trail=.1f;rain.light=.18f;
                    var shower=Bud("星芒",Layout.Line,11,64,V(17,24),.92f,Shape.Fan,9,64,Blue,Teal,.95f,1.92f);
                    shower.angles.z=-14;shower.flower.form.arc=8;shower.flower.form.angles.z=146;
                    shower.scatterTime=.52f;shower.scatterSpace=.34f;shower.light=0;break;
                }
                case 5:{
                    Low(44);p.breakup=.51f;p.dust=19;
                    Fan(111,87,138,0,Gold,Amber,1.38f,0,3.16f);
                    Fan(72,45,83,0,Gold,Snow,1.22f,.93f,1.98f);
                    Fan(42,31,16,180,Amber,Gold,1.45f,1.06f,2.55f).form.gravity=.45f;
                    var crown=Bud("银枝",Layout.Fan,11,70,V(0,0),1.26f,Shape.Shell,47,16,Snow,Ice,.39f,1.8f);
                    crown.arc=146;crown.trail=1.5f;crown.tint=C(Gold);crown.light=2.7f;
                    crown.scatterSpace=.29f;crown.scatterTime=.28f;crown.flower.glint=.85f;
                    crown.first=Vector3.up*14;crown.second=Vector3.up*15;
                    break;
                }
                case 6:{
                    Low(72);Art();
                    for(int tier=0;tier<2;tier++){
                        var petals=new List<Vector2[]>();
                        for(int j=-3+tier;j<=3-tier;j++){
                            float angle=PI*.5f+j*(tier==0?.42f:.49f);
                            Vector2 axis=Polar(angle),normal=V(axis.y,-axis.x);
                            petals.Add(Curve(u=>V(0,-.42f)+axis*((1-Cos(Tau*u))*.5f*(tier==0?1.23f:.83f))+
                                normal*(.18f*Sin(Tau*u)*Abs(Sin(PI*u)))));
                        }
                        Sketch(Ink(tier==0?360:205,tier==0?Pink:0xffb7b7,Red,tier*.16f,73),petals.ToArray());
                    }
                    Sketch(Ink(148,Jade,Teal),Oval(0,-.4f,.91f,.093f));
                    Fan(60,19,130,0,Gold,Snow,.28f,.24f).form.offset.y=-24;break;
                }
                case 7:{
                    Art();p.height=114;
                    Sketch(Ink(118,Gold,Amber),new[]{V(-.88f,-.76f),V(-.46f,-.12f),V(.14f,.10f),V(.59f,.70f)},
                        new[]{V(-.46f,-.12f),V(-.52f,.46f)},new[]{V(.14f,.1f),V(.74f,-.08f)});
                    int j=0;
                    foreach(var pos in new[]{V(-.52f,.46f),V(-.36f,-.09f),V(.17f,.15f),V(.74f,-.08f),V(.59f,.70f)}){
                        var bloom=Add(Shape.Petals,86,17+j%3*4,j%2==0?Red:Pink,Gold,.08f,2.27f,.36f+j*.115f);
                        bloom.form.branches=5;bloom.form.offset=pos*63;bloom.form.gravity=.43f;bloom.form.angles.z=33*j++;
                    }
                    break;
                }
                case 8:{
                    Art();
                    foreach(int s in new[]{1,-1}){
                        var l=Ink(210,s==1?Red:Teal,s==1?Gold:Blue);
                        Vector2[] Fish(Func<float,Vector2> f)=>Curve(t=>f(t)*s);
                        Sketch(l,Fish(t=>V(.51f+.238f*Sin(Tau*t)*(.91f+.44f*Cos(Tau*t)),.08f+.55f*Cos(Tau*t))),
                            Fish(t=>V(.51f+(t-.5f)*.56f,-.46f-.32f*Abs(t*2-1)+.05f*Sin(Tau*t))),
                            Fish(t=>V(.51f+.16f*(t*2-1),.30f-.1f*Sin(PI*t))));
                        l.form.spin=27;
                        var eye=Ink(14,Snow,Gold);Sketch(eye,Oval(.40f*s,.38f*s,.027f,.027f));eye.form.spin=27;
                    }
                    Add(Shape.Filled,44,10,Gold,Red,.18f).form.gravity=.38f;break;
                }
                case 9:{
                    Art();
                    var wings=new List<Vector2[]>();
                    foreach(int s in new[]{1,-1})foreach(int side in new[]{1,-1})
                        wings.Add(Curve(t=>V(s*((1-Cos(t*Tau))*.31f+.025f)* (side==1?1:.79f),
                        .14f+side*((1-Cos(t*Tau))*.19f+.18f*Sin(t*Tau)))));
                    Sketch(Ink(244,0xff5bda,Purple),wings.ToArray());
                    Sketch(Ink(62,Ice,Gold),new[]{V(-.18f,.74f),V(0,.4f),V(0,-.17f)},new[]{V(0,.4f),V(.18f,.74f)});
                    for(int j=-1;j<=1;j++){
                        var f=Add(Shape.Petals,80,17,j==0?Gold:Jade,Pink,.09f,2.11f,.52f+j*.18f);
                        f.form.offset=new Vector3(39*j,-36+6*Abs(j),0);f.form.branches=5;
                    }
                    break;
                }
                case 10:{
                    Art();Low(98);
                    Sketch(Ink(134,Teal,Jade),new[]{V(-.98f,-.22f),V(-.58f,.24f),V(-.36f,.13f),V(.08f,.66f),V(.52f,.07f),V(.83f,.27f),V(1,0)});
                    Sketch(Ink(151,Blue,Teal,.16f),new[]{V(-.98f,-.26f),V(-.58f,-.08f),V(-.34f,.27f),V(.03f,-.12f),V(.29f,.15f),V(.94f,-.24f)});
                    Sketch(Ink(76,Gold,Red,.12f),Oval(-.47f,.51f,.15f,.15f));
                    var water=new List<Vector2[]>();
                    for(int j=0;j<4;j++)water.Add(Curve(t=>V((t*2-1)*(.89f-.13f*j),-.32f-j*.113f+.035f*Sin(t*15+j))));
                    Sketch(Ink(130,Ice,Teal,.29f),water.ToArray());break;
                }
                case 11:{
                    Art();
                    Sketch(Ink(176,Gold,Snow),Oval(.18f,.16f,.54f,.54f));
                    foreach(int s in new[]{-1,1}){
                        var cloud=Ink(122,s==1?Pink:Teal,Gold,.27f+s*.1f);
                        Sketch(cloud,Curve(t=>V(s*(.37f+.45f*(2*t-1)),s*-.31f+.23f*Pow(Sin(t*PI),3)+.055f*Sin(t*5*PI))),
                            Curve(t=>V(s*(.42f+.45f*(2*t-1)),s*-.31f-.05f+.035f*Sin(t*PI*3))),
                            Curve(t=>V(.4f*s,-.24f*s)+Polar(t*PI*3)*(.12f*t)));
                    }
                    break;
                }
                case 12:{
                    Low(68);p.scatter=.009f;p.dust=14;
                    foreach(int s in new[]{-1,1})for(int j=0;j<3;j++){
                        var plume=Fan(47,96-16*j,16,s*(51+18*j),j==0?Gold:j==1?Amber:Red,Red,1.39f-j*.09f,j*.16f);
                        plume.form.offset.x=-s*3;plume.cutoff=.93f;
                    }
                    Fan(71,73,21,0,Gold,Snow,1.1f,.32f);Fan(62,34,121,0,Amber,Red,.82f,.54f);
                    break;
                }
                case 13:{
                    p.haze=.44f;p.scatter=.025f;p.breakup=.35f;
                    for(int j=0;j<2;j++){
                        var galaxy=Add(Shape.Spiral,302,92-10*j,j==0?Blue:Purple,j==0?Teal:Pink,.33f,3.34f);
                        galaxy.form.branches=2;galaxy.form.angles=new Vector3(52,0,70*j);galaxy.form.spin=23;
                        galaxy.form.thickness=.26f;
                    }
                    Add(Shape.Filled,102,23,Snow,Ice,.1f).glint=.9f;break;
                }
                case 14:{
                    p.height=148;p.dust=7;p.haze=.26f;
                    Add(Shape.Ring,119,81,Purple,Pink,.43f,2.66f).form.aspect=.23f;
                    var chain=Bud("藤架",Layout.Line,9,76,V(0,13),.82f,Shape.Shell,19,8,Purple,Pink,.24f,1.89f);
                    chain.scatterSpace=.24f;chain.scatterTime=.18f;
                    var bud=Bud("垂花",Layout.Line,5,31,V(0,-37),.69f,Shape.Filled,22,11,0xc057ff,Purple,.18f,1.64f);
                    bud.flower.form.aspect=1.46f;bud.parent=0;bud.angles.z=-90;bud.stagger=.089f;bud.scatterSpace=.27f;bud.flower.glint=.81f;
                    bud.first=Vector3.left*4;bud.second=Vector3.right*3;bud.light=1.3f;bud.trail=.73f;break;
                }
                case 15:{
                    Art();
                    var lamp=Ink(290,Red,Amber);
                    Sketch(lamp,Oval(0,.13f,.68f,.48f),Oval(0,.13f,.43f,.48f),Oval(0,.13f,.16f,.48f));
                    var tassels=new List<Vector2[]>{Oval(0,.60f,.22f,.044f),Oval(0,-.35f,.22f,.045f),
                        new[]{V(0,.65f),V(0,.89f)}};
                    for(int j=-3;j<=3;j++)tassels.Add(new[]{V(j*.032f,-.41f),V(j*.052f,-.76f-.09f*Cos(j*.53f))});
                    Sketch(Ink(163,Gold,Amber),tassels.ToArray());
                    var lights=Add(Shape.Filled,92,87,Gold,Red,0,2.48f,.33f);
                    lights.glint=.96f;lights.energy=.65f;break;
                }
                case 16:{
                    p.height=143;p.breakup=.17f;
                    Add(Shape.Shell,208,41,Gold,Amber,.48f,2.21f);
                    var ball=Bud("锦簇",Layout.Sphere,13,61,Vector2.zero,.88f,Shape.Shell,45,21,Pink,Red,.22f,1.93f);
                    ball.scatterTime=.3f;ball.trail=.59f;ball.tint=C(Gold);
                    var buds=Bud("碎玉",Layout.Ring,3,22,Vector2.zero,.68f,Shape.Shell,18,8,Jade,Ice,.12f,1.42f);
                    buds.parent=0;buds.wait=.19f;buds.scatterTime=.33f;buds.scatterSpace=.62f;buds.light=.27f;break;
                }
                case 17:{
                    p.breakup=.4f;p.scatter=.033f;p.haze=.44f;
                    var gold=Add(Shape.Palm,124,78,0xffcf63,Amber,1.34f,3.89f);
                    gold.form.branches=14;gold.form.thickness=.52f;gold.form.gravity=1.64f;
                    var stars=Bud("金桂",Layout.Sphere,18,64,Vector2.zero,1.06f,Shape.Filled,39,21,Gold,Amber,.52f,1.8f);
                    stars.scatterTime=.56f;stars.scatterSpace=.29f;stars.flower.glint=.89f;stars.light=.48f;
                    break;
                }
                case 18:{
                    Art();Low(103);
                    for(int j=0;j<2;j++){
                        var wheel=Add(Shape.Spiral,173,79-34*j,j==0?Red:Gold,j==0?Amber:Snow,.26f,3.11f);
                        wheel.form.branches=j==0?9:6;wheel.form.spin=j==0?72:-84;wheel.form.gravity=.38f;
                        var hoop=Add(Shape.Ring,128,80-34*j,j==0?Gold:Red,Amber,.07f,3.11f);
                        hoop.form.gravity=.38f;
                    }
                    break;
                }
                case 19:{
                    p.height=159;p.ascent=4.88f;p.breakup=.36f;p.dust=13;p.haze=.52f;
                    var crown=Add(Shape.Shell,432,95,Gold,Amber,.92f,3.86f);
                    crown.cutoff=.89f;crown.form.gravity=1.39f;
                    var heart=Add(Shape.Shell,323,64,Red,0xff0439,.24f,2.97f,.32f);
                    heart.corona=.68f;
                    Add(Shape.Shell,94,32,Snow,Gold,.35f,2.4f,.5f).glint=.85f;
                    var halo=Bud("银闪",Layout.Ring,12,79,Vector2.zero,1.41f,Shape.Filled,27,15,Snow,Gold,.18f,1.95f);
                    halo.wait=.24f;halo.scatterTime=.28f;halo.flower.glint=.93f;halo.light=.23f;
                    break;
                }
                case 20:{
                    p.height=146;p.dust=16;p.scatter=.024f;p.breakup=.31f;p.haze=.34f;
                    var willow=Add(Shape.Shell,251,94,0xffcf73,Gold,1.24f,3.86f);
                    willow.form.gravity=1.32f;willow.cutoff=.92f;willow.finale=C(Amber);
                    var globe=Add(Shape.Shell,384,63,Blue,Ice,.13f,3.24f,.24f);
                    globe.reveal=C(0x276aff);globe.corona=.66f;globe.glint=.42f;
                    Add(Shape.Filled,113,24,Snow,Teal,.23f,2.24f,.53f);
                    break;
                }
                case 21:{
                    p.height=117;p.haze=.33f;p.breakup=.24f;
                    var stem=Add(Shape.Palm,104,69,0xff7040,Red,.92f,3.15f);
                    stem.form.branches=10;stem.form.thickness=.29f;
                    var blossom=Bud("落樱",Layout.Sphere,16,64,V(0,5),1.07f,Shape.Shell,45,22,0xff6099,Pink,.18f,1.98f);
                    blossom.scatterTime=.49f;blossom.tint=C(0xffb26b);blossom.scatterSpace=.19f;
                    blossom.flower.reveal=C(0xffafd3);blossom.flower.form.gravity=1.8f;blossom.flower.glint=.56f;
                    break;
                }
                case 22:{
                    Art();Low(84);
                    var moon=Add(Shape.Ring,181,43,0xffdc82,Snow,.06f,3.35f);moon.form.offset.y=19;
                    var mist=Add(Shape.Filled,86,36,Gold,Amber,0,3.25f);
                    mist.energy=.55f;mist.glint=.89f;mist.form.offset.y=19;
                    for(int i=0;i<3;i++){
                        var line=Ink(136,i==1?Ice:Teal,Blue,.11f*i,92-8*i);
                        Sketch(line,Curve(t=>V(1.88f*t-.94f,.074f*Sin(15*t+i*1.4f))));
                        line.form.offset.y=-24-i*9;line.form.gravity=1;
                    }
                    foreach(int s in new[]{-1,1})Fan(38,32,43,28*s,Ice,Jade,.61f,.58f).form.offset=V(-62*s,-29);
                    break;
                }
                case 23:{
                    Low(55);p.haze=.19f;p.scatter=.037f;p.breakup=.08f;
                    Fan(83,55,155,0,Gold,Amber,1.1f,0,3.18f);
                    var bugs=Bud("萤火",Layout.Fan,17,66,V(0,4),1.04f,Shape.Filled,19,34,0xbcff42,Jade,0,2.48f);
                    bugs.arc=151;bugs.scatterTime=.58f;bugs.scatterSpace=.62f;bugs.light=.47f;
                    Fan(58,46,116,0,Amber,Gold,1.23f,.95f,2.38f).form.gravity=.52f;
                    bugs.flower.glint=1;bugs.flower.form.gravity=.26f;bugs.flower.corona=1.24f;
                    break;
                }
                case 24:{
                    Art();
                    int[] color={0xff3570,Teal,Gold};
                    for(int j=0;j<3;j++){
                        var ring=Ink(176,color[j],color[(j+1)%3],0,87);
                        float angle=PI*j/3;
                        Sketch(ring,Curve(t=>Polar(angle)*Cos(Tau*t)+Polar(angle+PI*.5f)*(.45f*Sin(Tau*t)),128));
                        ring.form.spin=31;
                        ring.form.thickness=.044f;ring.form.gravity=.5f;
                    }
                    Add(Shape.Filled,92,20,Ice,Purple,.12f,3.18f).glint=.79f;break;
                }
                case 25:{
                    Low(61);p.haze=.26f;p.scatter=.014f;
                    for(int j=0;j<3;j++)foreach(int s in new[]{-1,1}){
                        var wing=Fan(58,91-j*14,19,(46+j*20)*s,j==0?Red:j==1?Amber:Gold,Red,1.24f,j*.18f,2.91f);
                        wing.form.offset.x=-s*(9+j*6);wing.form.gravity=.64f;wing.cutoff=.95f;
                    }
                    var jewel=Bud("明珠",Layout.Single,2,0,V(0,55),.91f,Shape.Shell,112,22,Jade,Snow,.17f,1.98f);
                    Fan(61,42,45,0,Gold,Red,1.04f,.71f,2.58f).form.gravity=.39f;
                    jewel.tint=C(Gold);jewel.trail=.83f;jewel.light=2;break;
                }
                case 26:{
                    p.height=162;p.haze=.3f;p.dust=12;p.breakup=.35f;p.scatter=.018f;
                    var fall=Add(Shape.Shell,287,88,Snow,Ice,1.45f,4);
                    fall.form.gravity=1.98f;fall.cutoff=.99f;fall.energy=1.04f;fall.glint=.43f;
                    var purple=Add(Shape.Filled,261,64,Purple,0xf8a3ff,.04f,2.81f,.85f);
                    purple.glint=1;purple.form.gravity=1.52f;purple.corona=.62f;
                    break;
                }
                case 27:{
                    Art();
                    var window=Ink(348,Red,Amber);
                    Sketch(window,Curve(t=>Polar(t*Tau+PI/4),4),Curve(t=>Polar(t*Tau),4));
                    var inner=Ink(191,Gold,Red,0,64);Sketch(inner,Curve(t=>Polar(t*Tau+PI/8),8));
                    var jade=Add(Shape.Petals,223,44,Teal,Jade,.05f,2.88f,.07f);
                    jade.form.branches=8;jade.form.gravity=.38f;
                    Add(Shape.Ring,46,12,Gold,Snow,.1f).form.gravity=.38f;break;
                }
                case 28:{
                    Low(62);p.breakup=.1f;p.haze=.18f;
                    foreach(int s in new[]{-1,1}){
                        var ribbon=Bud(s<0?"碧袖":"桃袖",Layout.Line,14,37,V(35*s,48),1.31f,Shape.Filled,12,7,s<0?Teal:Pink,Snow,.18f,1.27f);
                        ribbon.angles.z=28*s;ribbon.first=V(-117*s,23);ribbon.second=V(-21*s,40);
                        ribbon.stagger=.068f;ribbon.trail=1.43f;ribbon.light=2.4f;
                    }
                    Fan(74,38,139,0,Gold,Amber,.88f);break;
                }
                case 29:{
                    p.haze=.24f;
                    Add(Shape.Palm,88,62,Gold,Amber,1.2f,3.44f).form.branches=12;
                    for(int i=0;i<2;i++){
                        var scales=Bud("鳞片 "+(i+1),Layout.Fan,9-i,71-21*i,V(0,-19),.88f,Shape.Ring,55,22,i==0?Red:Gold,Pink,.12f,2.16f);
                        scales.arc=198;scales.tint=C(Gold);scales.stagger=.066f;scales.wait=i*.32f;
                        scales.flower.form.aspect=.73f;scales.trail=.71f;scales.light=1.24f;
                    }
                    break;
                }
                case 30:{
                    p.height=135;p.scatter=.018f;p.haze=.32f;p.breakup=.57f;
                    var glaze=Add(Shape.Shell,329,75,0x22ffba,Teal,.47f,2.8f);
                    glaze.cutoff=.52f;glaze.corona=.72f;
                    var ice=Bud("碎玉",Layout.Sphere,21,68,V(0,0),1.21f,Shape.Fan,24,24,Snow,Ice,.49f,1.57f);
                    ice.flower.form.arc=306;ice.flower.glint=.73f;ice.scatterTime=.45f;ice.light=.17f;
                    Add(Shape.Shell,103,33,Blue,Jade,.15f,2.8f,.23f);break;
                }
                case 31:{
                    p.height=151;p.haze=.34f;p.breakup=.23f;p.scatter=.018f;
                    for(int i=0;i<3;i++){
                        var crown=Add(Shape.Shell,144-i*31,91-i*27,i==0?Gold:Amber,Gold,.97f-i*.23f,3.59f,i*.21f);
                        crown.cutoff=.7f;crown.form.gravity=1.23f;
                    }
                    foreach(int sign in new[]{-1,1}){
                        var f=Bud(sign<0?"紫霞":"桃花",Layout.Ring,8,75,V(0,0),1.29f,Shape.Shell,38,16,sign<0?Purple:Pink,Gold,.11f,1.91f);
                        f.angles.z=sign*11.25f;f.wait=.2f;f.light=.28f;f.scatterTime=.26f;f.flower.corona=.88f;
                    }
                    break;
                }
            }
            p.launch.tint=true;p.launch.color=layers[0].start;p.launch.tail=.75f;
            p.layers=layers.ToArray();p.branches=branches.ToArray();
            return p;
        }
    }
}
