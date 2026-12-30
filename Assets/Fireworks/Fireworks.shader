Shader "Fireworks/Hanabi"
{
 Properties {
  [HideInInspector] _Paths("Motion",2D)="black"{}
  _Age("Time",Float)=-1
  _Ascent("Rise",Float)=2.8
  [HideInInspector] _Aim("Launch offset XZ",Vector)=(0,0,0,0)
  _Height("Height",Float)=120
  _Gain("Exposure",Float)=1
  _Haze("Lit smoke",Float)=1
  _Scatter("Variation",Float)=.044
  _Wind("Wind",Vector)=(1,0,0,0)
 }
 SubShader
 {
  Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "DisableBatching"="True" "IgnoreProjector"="True" }
  Pass
  {
   Blend One One
   ZWrite Off Cull Off ZTest LEqual
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 4.5
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Orbit.cginc"
   float _Age,_Height,_Ascent,_Gain,_Haze,_Scatter;
   float4 _Aim;
   float4 _Wind;
   struct Input {
    float4 vertex:POSITION;
    float4 geom:TEXCOORD0; // corners xy, type, time index
    float4 dir:TEXCOORD1;  // direction, page
    float4 burn:TEXCOORD2; // life, tail, change, seed
    float4 first:TEXCOORD3;
    float4 last:TEXCOORD4;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct Output {
    float4 pos:SV_POSITION;
    float2 xy:TEXCOORD0;
    float4 radiance:TEXCOORD1;
    float4 shape:TEXCOORD2;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   float3 star(float4 d,float t,float life,float phase) {
    float2 ab=pathAB(t/life,d.y,d.w);
    float3 curl=sin(d.zxy*10+float3(1,3,7)+t*1.9+phase*10);
    return d.xyz*ab.x*(1+_Scatter*(phase*2-1))+float3(0,ab.y+_Height,0)+_Aim.xzy+_Wind.xyz*t+curl*(_Scatter*ab.x*.24);
   }
   float3 rise(float t) {
    float f=1-saturate(t/_Ascent);
    return float3(.42*sin(8*f)*f*(1-f),_Height*(1-f*f),0)+_Aim.xzy*(1-f*f);
   }
   float4 project(float3 p) {
    float3 center=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
    return UnityWorldToClipPos(center+p);
   }
   Output vert(Input i) {
    Output o;
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float t=_Age-_Ascent,kind=i.geom.z, f=i.geom.w;
    float4 d=i.dir;
    float phase=i.vertex.x;
    float life=i.burn.x,tail=i.burn.y,seed=i.burn.w;
    if(kind<3 || kind>4.5) t-=.014+.046*phase;
    float hot=0;
    float fadeOut=life*(.955+.045*frac(phase*91.2));
    float salt=frac(phase*47.25);
    float3 p=0,vel=0;
    float size=1,light=1;
    float3 color=float3(1,.5,.135);
    bool strip=false;
    bool visible=_Age>=0;
    float k=saturate(t/life);
    float change=i.burn.z+.032*(phase-.5);
    float3 hue=lerp(i.first.rgb,i.last.rgb,smoothstep(change-.03,change+.03,k));
    float envelope=(.4+1.2*salt)*smoothstep(.015,.095,t)*(1-smoothstep(fadeOut-.19,fadeOut,t));
    if(kind<.5) {
     visible=visible && t>=0 && t<life;
     p=star(d,t,life,phase);
     color=hue;
     hot=.66;
     float crackle=.65+.23*sin(26*t+seed*80)+.12*cos(41*t+seed*713);
     light=envelope*crackle*2.5*(1-.58*exp(-2400*(k-change)*(k-change)))*(1-.44*k);
     size=6.1+.8*salt;
     vel=p-star(d,max(0,t-.027),life,phase);
    } else if(kind<1.5) {
     // Shared strip vertices. Endpoints stop at the last live position.
     strip=true;
     tail*=.6+.6*salt;
     float age=min(t,life)-f*min(tail,min(life,t));
     float delay=t-age;
     visible=visible && t>=0 && t<life+tail && tail>0;
     p=star(d,age,life,phase);
     vel=star(d,min(life,age+.015),life,phase)-star(d,max(0,age-.015),life,phase);
     p+=float3(1.1*sin(phase*239+age*7),-1.9*delay,cos(age*5+phase*421))*delay;
     float fall=saturate(1-delay/max(.001,tail));
     light=1.29*pow(fall,2.25)*(.16+salt*salt)*smoothstep(.01,.12,t)*(1-smoothstep(.44,.99,k))*smoothstep(.01,.28,age);
     color=lerp(float3(1,.104,.008),i.first.rgb,.36+.55*fall);
     o.shape.y=age*74+phase*397;
     size=1.13;
    } else if(kind<2.5) {
     float born=life*f;
     float age=t-born;
     float lifetime=tail*(.26+.94*seed);
     visible=visible && age>=0 && age<lifetime;
     age=max(0,age);
     float3 v=(star(d,born+.01,life,phase)-star(d,born-.01,life,phase))*50-_Wind.xyz;
     float3 jitter=float3(sin(seed*413),sin(seed*255),cos(seed*791))*5;
     float F=(1-exp(-3*age))/3;
     p=star(d,born,life,phase)+_Wind.xyz*age+(.31*v+jitter)*F;
     p.y-=3.27*(age-F);
     size=3.35;
     color=lerp(float3(1,.41,.068),float3(1,.105,.007),saturate(age*1.4));
     hot=.19;
     float flash=pow(saturate(.5+.5*sin(age*31+seed*124)),4);
     light=pow(saturate(1-age/max(.001,lifetime)),1.14)*(.47+flash*3.32)*(.35+salt);
    } else if(kind<3.5) {
     // Rising comet and detached trail sparks.
     float born=f*_Ascent;
     float delay=max(0,_Age-born);
     bool head=f<0;
     visible=visible && (head ? t<0 : _Age>=born && delay<1.1);
     p=rise(head?_Age:born);
     if(!head) p+=float3(sin(seed*92)*.75,-2*delay+seed,cos(seed*45)*.75)*delay;
     size=head?12:3.6;
     hot=head?1.2:.19;
     light=head?4:2*pow(saturate(1-delay/1.1),2)*(.2+.8*seed);
    } else if(kind<4.5) {
     visible=visible && t>=0 && t<.56;
        p=float3(0,_Height,0)+_Aim.xzy;
     color=float3(1,.62,.22);
     light=8*exp(-max(t,0)*13);
     hot=.85;
     size=118;
    } else {
     visible=visible && t>=0 && t<life+1.3;
     float age=min(t*.65,.10+.55*phase);
     p=star(d,age,life,phase)+_Wind.xyz*(t-age)*2+float3(1,1.7,0)*t;
     color=lerp(float3(1,.47,.16),float3(.8,.62,.62),smoothstep(.3,1.8,t));
     light=_Haze*(.003+.032*exp(-1.38*max(t,0))+.036*exp(-12*max(t,0)))*(.28+salt)*(1-smoothstep(life-.52,life+1.25,t));
     size=(8+12*salt+max(0,t)*6);
     o.shape.y=seed*30;
    }
    if(!visible) {o.pos=float4(0,0,-2,1); return o;}
    float4 c=project(p);
    float2 corner=i.geom.xy;
    float2 res=_ScreenParams.xy;
    float scale=clamp(390/max(1,c.w),.35,2)*res.y/900;
    float width=max(strip?1.05:2.8,size*sqrt(scale));
    if(kind>4.5)width=size*abs(UNITY_MATRIX_P._m11)*.5*res.y/max(1,c.w);
    float2 delta=corner;
    if(strip) {
     float4 q=project(p+vel);
     float2 tangent=(q.xy*c.w-c.xy*q.w)*res;
     delta=corner.x*float2(-tangent.y,tangent.x)*rsqrt(max(1e-10,dot(tangent,tangent)));
    }
    c.xy+=delta*(width*2/res)*c.w;
    o.pos=c;
    o.xy=corner;
    float boost=kind>4.5?1:min(1.4,scale*size*size/(width*width));
    o.radiance=float4(color*_Gain*light*boost,kind);
    o.shape.x=hot*light*_Gain*boost;
    o.shape.zw=0;
    if(kind<.5) {
        float4 q=project(p-vel);
        o.shape.zw=clamp((c.xy/c.w-q.xy/max(.01,q.w))*res/(2*width),-.7,.7);
    }
    return o;
   }
   float hash(float2 p){
     float3 a=frac(p.xyx*float3(.1031,.1030,.0973));
     a+=dot(a,a.yzx+33.33); return frac((a.x+a.y)*a.z);
   }
   float noise(float2 p) {
    float2 a=floor(p), b=frac(p); b=b*b*(3-2*b);
    return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
   }
   float4 frag(Output i):SV_Target {
    float r2=dot(i.xy,i.xy);
    if(i.radiance.w>4.5) {
        float2 uv=i.xy*3+i.shape.y+float2(.18,.11)*_Age;
        uv+=.55*float2(noise(uv*1.9+_Age*.15),noise(uv*2.6+7));
        float n=noise(uv)*.41+noise(uv*2.17)*.28+noise(uv*4.21)*.17+noise(uv*9.32)*.09+noise(uv*19)*.05;
        float density=pow(saturate(4*n-1.49),2.1)*pow(saturate(1-r2),2);
        return float4(i.radiance.rgb*density,0);
    }
    if(abs(i.radiance.w-1)<.1) {
        float flicker=.11+.89*smoothstep(.22,.89,noise(float2(i.shape.y,1.3)));
        return float4(i.radiance.rgb*(exp2(-6*r2)*flicker),0);
    }
    float2 v=i.shape.zw;
    float2 offset=i.xy+v*saturate(-dot(i.xy,v)/max(.0001,dot(v,v)));
    float dist=dot(offset,offset);
    float core=exp2(-183*dist);
    float aura=(.47*exp2(-59*dist)+.071*exp2(-11*r2)+.011*exp2(-2.8*r2))*saturate(1-r2);
    return float4(i.radiance.rgb*(core+aura)+float3(1,.88,.63)*i.shape.x*core,0);
   }
   ENDCG
  }
 }
}
