Shader "Fireworks/Competition"
{
 Properties {
  [HideInInspector] _Paths("Motion",2D)="black"{}
  [HideInInspector] _Show("Emission",2D)="black"{}
  [HideInInspector] _Cloud("Smoke",3D)=""{}
  [HideInInspector] _Volume("Field",Vector)=(128,.08,6,64)
  [HideInInspector] _BurnModel("Burn settings",Vector)=(0,0,0,0)
  [HideInInspector] _Optics("Star optics",Vector)=(0,1,1,1)
  [HideInInspector] _Comet("Comet tint and trail",Vector)=(1,1,1,-1)
  [HideInInspector] _LocalOrigins("Layer origins",Float)=0
  [HideInInspector] _Children("Child emission pages",Vector)=(8,0,0,0)
  _Age("Time",Float)=-1
  _Ascent("Rise",Float)=2.8
  _Height("Height",Float)=120
  _Gain("Exposure",Float)=1
  _Haze("Lit smoke",Float)=1
  _Scatter("Variation",Float)=.044
  [HideInInspector] _Route("Flight",Float)=0
  [HideInInspector] _Aim("Launch offset XZ",Vector)=(0,0,0,0)
  [HideInInspector] _Shear("Shear",Vector)=(0,0,0,0)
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
   float4 _Wind,_Volume,_Shear;
   float4 _Comet;
   float4 _Children;
   float _LocalOrigins;
   float _Route;
   float4 _Aim;
   sampler2D _Show;
   sampler3D _Cloud;
   float4 _Show_TexelSize;
   float4 emission(float t,float page){
    return tex2Dlod(_Show,float4((saturate(t/_Volume.z)*(_Show_TexelSize.z-1)+.5)*_Show_TexelSize.x,
                                (page+.5)*_Show_TexelSize.y,0,0));
   }
   float4 starEmission(float t,float page) {
    return emission(t,page+step(_Children.x,page)*_Children.y);
   }
   struct Input {
    float4 vertex:POSITION;
    float4 geom:TEXCOORD0; // corners xy, type, time index
    float4 dir:TEXCOORD1;  // direction, page
    float4 burn:TEXCOORD2; // life, tail, change, seed
    float4 first:TEXCOORD3;
    float4 last:TEXCOORD4;
    float4 origin:TEXCOORD5;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct Output {
    float4 pos:SV_POSITION;
    float2 xy:TEXCOORD0;
    float4 radiance:TEXCOORD1;
    float4 shape:TEXCOORD2;
    float3 local:TEXCOORD3;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   // Positions come from the same fixed timeline in preview, playback and late joins.
   bool hasFlight() {return _Show_TexelSize.w>72;}
   float4 routeSample(float t,float row){
    float4 data=emission(t,72+4*_Route+row);
    if(row==0)data.xz+=_Aim.xy*saturate(data.y/_Height);
    if(row>=2)data.xy+=_Aim.xy;
    return data;
   }
   float3 rise(float t) {
    if(hasFlight())return routeSample(t*_Volume.z/_Ascent,0).xyz;
    float f=1-saturate(t/_Ascent);
    return float3(3.4*sin(6*f)*f*(1-f)+1.4*f*(1-f),_Height*(1-f*f),0)+_Aim.xzy*(1-f*f);
   }
   float4 carrier(float t) {
    float4 mass=hasFlight()?routeSample(t,2):float4(_Wind.xz*t+_Aim.xy,_Wind.xz);
    if(_Children.y>0)mass.xy+=mass.zw*max(0,t-_Volume.z);
    return mass;
   }
   float3 transfer(Input i,float t) {
    float u=saturate((t-i.dir.w)/max(.001,i.origin.w-i.dir.w)),v=1-u;
    float3 pos=v*v*v*i.dir.xyz+3*v*v*u*i.burn.xyz+3*v*u*u*i.vertex.xyz+u*u*u*i.origin.xyz;
    float2 center=carrier(t).xy;
    return pos+float3(center.x,_Height,center.y);
   }
   float3 airAt(float t,float y) {
    float2 v=carrier(t).zw+_Shear.xz*((y-_Height+3*t*t)*.01);
    return float3(v.x,0,v.y);
   }
   float3 star(float4 d,float t,float life,float phase,float4 origin,float spin) {
    float2 ab=pathAB(t/life,d.y,d.w);
    float3 curl=sin(d.zxy*10+float3(1,3,7)+t*1.9+phase*10);
    float3 q=d.xyz*ab.x*(1+_Scatter*(phase*2-1))+float3(0,ab.y,0);
    if(spin!=0) {
        float s,c;
        sincos(t*spin,s,c);
        q.xy=ab.x*(1+_Scatter*(phase*2-1))*float2(c*d.x-s*d.y,s*d.x+c*d.y)+float2(0,ab.y);
    }
    q+=origin.xyz;
    float2 center=carrier(t+origin.w).xy;
    // A star spends only part of its life in its final wind layer.
    center+=_Shear.xz*(q.y*.0055*t*saturate(t*1.2));
    return q+float3(center.x,_Height,center.y)+curl*(_Scatter*ab.x*.24);
   }
   float4 project(float3 p) {
    float3 center=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
    return UnityWorldToClipPos(center+p);
   }
   #include "Combustion.cginc"
   #include "Incandescence.cginc"
   Output vert(Input i) {
    Output o;
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_INITIALIZE_OUTPUT(Output,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float kind=i.geom.z,f=i.geom.w,phase=i.vertex.x,seed=i.burn.w;
    float t=_Age-_Ascent,life=i.burn.x;
    float4 d=i.dir;
    float salt=frac(phase*81.421);
    float2 corner=i.geom.xy,res=_ScreenParams.xy;
    float3 p=0,vel=0,color=0;
    float size=1,hot=0;
    bool chip=kind==8;
    if(chip)kind=2;
    bool strip=kind==1;
    bool grain=_BurnModel.x>.5;
    if(kind==7) {
        // Small clouds left by the rising shell keep drifting after the break.
        float born=f*_Ascent, dt=_Age-born;
        if(dt<0 || dt>4.0 || _Haze<=0){o.pos=float4(0,0,-2,1);return o;}
        p=rise(born);
        float2 air=routeSample(f*_Volume.z,1).xy;
        p.xz+=air*(dt-.18*(1-exp(-dt/.18)))+dt*float2(sin(f*38+_Route),cos(f*21))*.54;
        p+=float3(sin(31*seed+f*6),.8,cos(27*seed+f*4))*dt*.56;
        float4 c=project(p);
        float radius=(1.3+seed*1.2+dt*1.78);
        c.xy+=corner*radius*float2(UNITY_MATRIX_P._m00,UNITY_MATRIX_P._m11);
        o.pos=c;
        o.xy=corner;
        o.local=float3(corner*.21+seed,f*3+dt*.054);
        float3 lamp=float3(1,.56,.25)*(.024*exp(-dt*3)+.00165);
        if(t>=0)lamp+=emission(t,8+63*saturate((_Height-p.y)/_Volume.x)).rgb*.009;
        float fade=smoothstep(0,.12,dt)*(1-smoothstep(1.4,4,dt));
        o.radiance=float4(lamp*fade*_Haze*_Gain*(1.12-f)*(.68+seed),7);
        return o;
    }
    if(kind==6) {
        // Camera-facing integration planes. Noise and lighting live in world metres.
        if(t<0 || t>_Volume.z || _Haze<=0) {o.pos=float4(0,0,-2,1);return o;}
        // A shared eye midpoint anchors slices to the observer, independent of head rotation.
        float3 viewer=_WorldSpaceCameraPos;
        #if defined(USING_STEREO_MATRICES)
          viewer=.5*(unity_StereoWorldSpaceCameraPos[0]+unity_StereoWorldSpaceCameraPos[1]);
        #endif
        float3 axis=viewer-(unity_ObjectToWorld._m03_m13_m23+float3(0,_Height,0));
        axis=dot(axis,axis)<1e-5?float3(0,0,1):normalize(axis);
        float3 right=normalize(cross(abs(axis.y)<.99?float3(0,1,0):float3(1,0,0),axis));
        float z=2*f-1;
        float3 q=(axis*z+(right*corner.x+cross(axis,right)*corner.y)*sqrt(saturate(1-z*z)))*_Volume.x;
        float4 mass=carrier(t);
        float4 smoke=hasFlight()?routeSample(t,3):float4(mass.xy,0,0);
        p=q+float3(mass.x,_Height-min(32,3*t*t),mass.y);
        o.shape=float4(mass.xy-smoke.xy,smoke.zw);
        o.pos=project(p);
        o.local=q;
        o.radiance.w=6;
        return o;
    }
    if(kind==9) {
        // Re-evaluate the cubic at the emission time of each wake segment.
        strip=f>=0;
        kind=strip?1:3;
        float begin=d.w,endTime=i.origin.w,tail=i.burn.w;
        if(t<begin || t>endTime+(strip?tail:.105)){o.pos=float4(0,0,-2,1);return o;}
        float sampleTime=min(t,endTime);
        if(strip)sampleTime-=f*min(tail,sampleTime-begin);
        p=transfer(i,sampleTime);
        vel=transfer(i,min(endTime,sampleTime+.012))-transfer(i,max(begin,sampleTime-.012));
        phase=i.last.a;
        float heat=i.first.a*(.65+.62*phase)*(.94+.16*sin(sampleTime*27+phase*87));
        if(strip) {
            float dt=t-sampleTime,u=saturate(1-dt/max(.001,tail));
            p+=airAt(sampleTime,p.y)*(dt-(1-exp(-5*dt))*.2);
            p.y-=1.9*dt*dt;
            color=i.first.rgb*heat*pow(u,1.7)*1.26;
            size=3.4;
            o.shape.y=_Optics.x>.5?sampleTime:sampleTime*56+phase*301;
            o.local=float3(phase,u,0);
        } else {
            float flare=exp(-abs(t-endTime)*39);
            heat*=1-smoothstep(endTime,endTime+.105,t);
            color=i.first.rgb*heat*(3.4+7*flare);
            hot=heat*(.82+flare)*max(i.first.r,max(i.first.g,i.first.b));
            size=9+22*flare;
        }
        if(grain)color*=transmittance(p,t,false);
    } else if(kind<3) {
        float4 originData=_LocalOrigins>.5?i.origin:0;
        t-=originData.w;
        float spin=i.vertex.y>0?i.vertex.y-10:0;
        if(hasFlight() && i.vertex.y==0) {
            float2 rot=routeSample(0,1).zw;
            d.xz=float2(rot.x*d.x-rot.y*d.z,rot.y*d.x+rot.x*d.z);
        }
        t-=.006+.029*phase;
        float k=saturate(t/life);
        float flick=.89+.12*sin(t*13+phase*50)+.09*cos(t*24+phase*147);
        float shift=(salt-.5)*.06;
        if(hasFlight()) {
            float group=sin(4*d.z+5*d.x-2*d.y+1.21*_Route);
            shift+=.029*group+.026*(phase-.5);
            flick*=.95+.16*group+.14*sin(t*(7+phase*6)+salt*79);
            shift+=smoothstep(.78,1,k)*i.burn.z*.29*phase*phase;
        }
        if(grain) {
            shift=burnOffset(t,life,d.xyz,phase);
            flick=heatNoise(t,phase);
        }
        if(kind==0) {
            if(t<0 || t>life+(grain?.32:.07)) {o.pos=float4(0,0,-2,1);return o;}
            p=star(d,t,life,phase,originData,spin);
            float shutter=grain?lerp(.064,.028,smoothstep(.85,1.64,t))*(.83+.35*salt):.031;
            if(_Optics.x>.5) {
                float start=1-smoothstep(1.05,1.65,t);
                shutter=lerp(.045,.091,start)*(.64+.67*grainHash(271*phase))*_Optics.y;
            }
            vel=p-star(d,max(0,t-shutter),life,phase,originData,spin);
            float3 light=starEmission(t+shift,d.w).rgb;
            float beat=phase*170+21*t;
            if(hasFlight())beat+=(salt-.5)*10*t+1.25*sin(5.7*t+phase*72);
            float twinkle=lerp(1,pow(saturate(.5+.5*sin(beat)),4)*2.3,i.burn.z*smoothstep(.63,.86,k));
            float energy=(.42+1.26*salt)*flick*twinkle;
            energy*=lerp(1.25,.51,smoothstep(.69,.985,k));
            energy*=1+.15*saturate(light.r-light.g*1.6);
            energy*=1-.53*smoothstep(.1,.98,k)*step(.6,salt)*smoothstep(.55,.95,phase);
            if(grain) {
                if(i.last.a>0) {
                    float split=t-i.last.a;
                    energy*=1+.43*exp2(-780*split*split)-(.19+.29*salt)*smoothstep(0,.08,split);
                }
                energy*=transmittance(p,_Age-_Ascent,true);
                // Keep the coloured tips luminous as their tails go out.
                energy*=1+.34*smoothstep(.36,.67,k)-.45*smoothstep(.82,1,k);
                energy*=1+.34*saturate(light.r-1.5*light.g);
            } else if(hasFlight() && _Haze>0 && _Volume.y>0) {
                // Approximate extinction from a short column of the same moving density field.
                float4 air=routeSample(t,3);
                float3 r=p-float3(air.x,_Height+1.45*t,air.y);
                r.xz-=air.zw*((r.y+1.45*t+min(32,3*t*t))*.01);
                float3 eye=_WorldSpaceCameraPos-unity_ObjectToWorld._m03_m13_m23;
                float3 ray=normalize(eye-p);
                float3 uv=(r+float3(19,7,-31)*_Route)*.0085;
                float a=tex3Dlod(_Cloud,float4(uv+ray*.061,0)).r;
                float b=tex3Dlod(_Cloud,float4(uv+ray*.218,0)).r;
                float depth=saturate(.56-dot(r,ray)/_Volume.x);
                float extinction=saturate(3.9*(a*.64+b*.36)-1.6);
                energy*=exp2(-2.25*depth*extinction*extinction*_Haze*smoothstep(.08,.94,t));
            }
            color=light*energy*(grain?4.18:3.9);
            o.local.x=1-smoothstep(.75,1.46,t);
            o.local.y=i.burn.z*smoothstep(.75,.86,k);
            hot=max(light.x,max(light.y,light.z))*energy*1.1;
            size=(9.4+2.8*salt)*(1-.30*smoothstep(.66,1,k))*(1+.13*o.local.x);
            if(grain) {
                size*=(.79+.29*sqrt(saturate(flick-.35)))*(.91+.17*phase)*(1+.09*smoothstep(.52,.78,k));
                hot*=.95;
                // A tapered extension along the velocity gives a hot tip and cooler wake.
                o.local.z=1-smoothstep(1.03,1.62,t);
                if(_Optics.x>.5) {
                    float strength=smoothstep(.14,1.85,hot);
                    float grainSize=grainHash(921*phase);
                    float early=1-smoothstep(1.04,1.54,t);
                    float scatter=i.first.a*(.18+.54*early)*(1-smoothstep(.56,.88,k));
                    o.local=float3(.76+.27*grainSize+.14*strength,strength,scatter);
                    // Boost only the sharp knot. The coloured shoulder keeps
                    // its original intensity even during a deep red stage.
                    float red=saturate(light.r-1.74*max(light.g,light.b));
                    o.shape.y=1+strength*(.35+.88*red+.51*scatter);
                    color*=lerp(1.52,.64,early)*(.78+.53*grainSize)*(1+.47*scatter);
                    hot*=lerp(1.54,.66,early)*(1+.84*scatter);
                    size=lerp(10.6,8.9,smoothstep(.74,1,k));
                    size*=1+.19*scatter;
                }
            }
        } else if(strip) {
            float tail=i.burn.y*(.68+.55*salt);
            if(t<=0 || t>=life+tail) {o.pos=float4(0,0,-2,1);return o;}
            float age=min(t,life)-f*min(tail,min(life,t));
            float delay=t-age;
            p=star(d,age,life,phase,originData,spin);
            vel=star(d,min(life,age+.015),life,phase,originData,spin)-star(d,max(0,age-.015),life,phase,originData,spin);
            if(hasFlight())p+=airAt(age+originData.w,p.y)*(delay-(1-exp(-5*delay))*.2);
            p+=float3(sin(age*7+phase*613),-2*delay,cos(age*9+phase*833))*delay*.57;
            float u=saturate(1-delay/tail);
            if(_Optics.x>.5)shift=burnOffset(age,life,d.xyz,phase);
            float4 src=starEmission(age+shift,d.w);
            color=lerp(float3(1,.12,.018),i.first.rgb,.18+.82*u)*src.a*
                  pow(u,1.55)*(.31+1.15*salt)*1.31;
            size=(2.75+salt*2.15)*(.6+.4*u);
            o.shape.y=age*56+phase*301;
            if(grain) {
                float filaments=granularity(phase*312+age*21);
                float edges=granularity(phase*162+age*48);
                color*=transmittance(p,_Age-_Ascent,false);
                if(_Optics.x>.5) {
                    o.shape.y=age;
                    o.local=float3(phase,u,0);
                    size=(3.4+1.2*salt)*(.86+.29*edges);
                    float fines=grainHash(187*phase);
                    color*=1.13*lerp(.62,1.24,filaments)*lerp(.35+.44*fines,1.16,smoothstep(.14,.84,u));
                    color*=lerp(.42,1.24,smoothstep(.05,.78,fines));
                } else {
                    color*=lerp(.32,1.38,smoothstep(.18,.74,filaments*.66+edges*.34));
                    size*=.72+.62*edges;
                }
            }
        } else if(chip) {
            // Split from the parent's actual position and tangent. Light pieces
            // decelerate more quickly and cool from hot gold to deep orange.
            float born=f,age=t-born,ttl=i.burn.y;
            if(age<0 || age>=ttl) {o.pos=float4(0,0,-2,1);return o;}
            float3 at=star(d,born,life,phase,originData,spin);
            float3 wind=airAt(born+originData.w,at.y);
            float3 v=(star(d,born+.009,life,phase,originData,spin)-star(d,born-.009,life,phase,originData,spin))*(1/.018);
            float3 randomDir=float3(sin(seed*943),cos(seed*264),sin(seed*711+1));
            float drag=2.3+2.7*seed;
            float F=(1-exp(-drag*age))/drag;
            float3 impulse=(v-wind)*(.45+.39*seed)+randomDir*(6.8+9.6*salt);
            p=at+wind*age+impulse*F;
            p.y-=9.81*(age-F)/drag;
            vel=(wind+impulse*exp(-drag*age)-float3(0,9.81*F,0))*.026;
            float u=age/ttl;
            float4 src=starEmission(born+burnOffset(born,life,d.xyz,phase),d.w);
            float3 tint=lerp(src.rgb,float3(1,.59,.22),smoothstep(0,.28,u));
            tint=lerp(tint,float3(1,.085,.008),smoothstep(.16,.95,u));
            float flare=pow(granularity(seed*1379+age*12),3);
            float energy=(.72+2.3*seed)*smoothstep(0,.027,age)*(1-smoothstep(.13,1,u));
            float coal=smoothstep(.58,.84,ttl);
            float pop=smoothstep(.22,.83,granularity(73*seed+age*6.5));
            energy*=.66+2.7*flare;
            energy+=coal*pop*3.10*smoothstep(0,.24,u)*(1-smoothstep(.65,.99,u));
            energy*=transmittance(p,_Age-_Ascent,false);
            color=tint*energy;
            hot=(.59+.68*coal)*energy*(1-.59*u);
            size=(6.4+2.25*salt+coal*2.10)*(1-.22*u);
        } else {
            float born=life*f,age=t-born;
            float lifetime=i.burn.y*(.36+.80*seed);
            if(age<0 || age>=lifetime){o.pos=float4(0,0,-2,1);return o;}
            float3 origin=star(d,born,life,phase,originData,spin);
            float3 wind=airAt(born+originData.w,origin.y);
            float3 v=(star(d,born+.01,life,phase,originData,spin)-star(d,born-.01,life,phase,originData,spin))*50-wind;
            float3 jitter=float3(sin(seed*413),sin(seed*255),cos(seed*791))*4;
            float F=(1-exp(-3*age))/3;
            p=origin+wind*age+(.28*v+jitter)*F;
            p.y-=3.27*(age-F);
            float flash=pow(saturate(.5+.5*sin(age*31+seed*124)),4);
            color=lerp(float3(1,.43,.12),float3(1,.07,.004),age/lifetime)*
              pow(1-age/lifetime,1.3)*(.46+flash*2.1)*starEmission(born,d.w).a;
            if(grain)color*=transmittance(p,_Age-_Ascent,false);
            size=4.8;
        }
        if(d.w>=_Children.x && _Children.y>0) {
            // Small shells have many overlapping streaks early in their expansion.
            float opening=smoothstep(.05,min(.55,.45*life),t);
            float grainSize=.87+.16*grainHash(i.origin.w*817);
            size*=grainSize*(strip?.76:.8);
            hot*=.51*opening;
            color*=lerp(.18,1,opening)*(strip?.76:.9);
        }
    } else if(kind==3) {
        bool head=f<0;
        float born=f*_Ascent,delay=head?0:_Age-born;
        if(_Age<0 || (head?t>=0:delay<0 || delay>=1.18)){o.pos=float4(0,0,-2,1);return o;}
        p=rise(_Age-delay);
        if(hasFlight()){
            float u=(_Age-delay)*_Volume.z/_Ascent;
            float2 localAir=routeSample(u,1).xy;
            float heat=routeSample(u,0).w;
            float drag=3.5+4*seed;
            float lag=(1-exp(-drag*delay))/drag;
            float2 slip=float2(sin(12*born+_Route),cos(7*born+seed));
            p.xz+=localAir*(delay-lag)+slip*(.78+.62*seed)*delay;
            p.y-=delay*(.6+1.3*seed);
            float ash=pow(saturate(1-delay/(.39+.76*seed)),1.85);
            float apex=1-.99*smoothstep(.83,1,(_Age-delay)/_Ascent);
            if(head)vel=p-rise(max(0,_Age-.041));
            size=head?13+5*heat:3.7+2.8*seed;
            color=head?float3(6.6,4.9,2.9)*heat:
                lerp(float3(1,.72,.28),float3(1,.11,.01),saturate(2*delay))*ash*(.05+3*seed*seed)*heat;
            color*=head?apex:apex*apex;
            hot=head?2*apex:.065*ash*apex;
        } else {
            size=head?21:4.6;
            color=head?float3(6,4.6,3.1):float3(1,.45,.115)*pow(saturate(1-delay/1.18),2)*(.1+seed*2.6);
            hot=head?2:.08*(1-delay/1.18);
        }
        if(_Comet.w>=0) {
            float power=max(color.r,max(color.g,color.b))*(head?1:_Comet.w);
            color=_Comet.rgb*power;
            hot*=max(_Comet.r,max(_Comet.g,_Comet.b))*(head?1:_Comet.w);
        }
        p+=float3(sin(seed*92)*1.25,-2.1*delay+seed,cos(seed*45)) *delay;

    } else if(kind==4) {
        if(t<0 || t>.52){o.pos=float4(0,0,-2,1);return o;}
        p=rise(_Ascent);size=125;
        color=float3(10,6,3.5)*exp(-t*15);
    } else {
        // Three small, detached flowers along the rising comet.
        float start=_Ascent*(.405+.205*d.w);
        float a=_Age-start-.033*phase;
        if(a<0 || a>1.01){o.pos=float4(0,0,-2,1);return o;}
        float3 tint=d.w==0?float3(.27,.48,1):d.w==1?float3(1,.035,.11):float3(1,.63,.22);
        p=rise(start)+d.xyz*(1-exp(-3*a))*(8.8+phase*1.25)+_Wind.xyz*a;
        p.y+=a*(4-4*a);
        color=tint*(2+salt*3)*smoothstep(0,.085,a)*(1-smoothstep(.49,.87+.14*phase,a));
        size=8.2;
    }
    float4 c=project(p);
    float scale=clamp(250/max(1,c.w),.30,1.75)*res.y/900;
    float width=max(strip?1.1:3.1,size*sqrt(scale));
    float2 delta=corner;
    if(strip || chip || kind==0 || (kind==3 && f<0)) {
        float4 q=project(p+vel);
        float2 tangent=(q.xy*c.w-c.xy*q.w)*res;
        if(strip)delta=corner.x*float2(-tangent.y,tangent.x)*rsqrt(max(1e-10,dot(tangent,tangent)));
        else {
            float2 travel=tangent/(2*width*max(.001,c.w*q.w));
            if(_Optics.x>.5 && kind==0)
                o.shape.zw=travel*min(1,.79/max(.001,length(travel)));
            else o.shape.zw=clamp(travel,-.68,.68);
        }
    }
    c.xy+=delta*(width*2/res)*c.w;
    o.pos=c;
    o.xy=corner;
    float boost=min(1.3,scale*size*size/(width*width))*_Gain;
    o.radiance=float4(color*boost,kind);
    o.shape.x=hot*boost;
    return o;
   }
   float4 frag(Output i):SV_Target {
    float kind=i.radiance.w;
    if(kind>6.5) {
        float cloud=tex3D(_Cloud,i.local).r;
        return float4(i.radiance.rgb*saturate(3*cloud-.94)*pow(saturate(1-dot(i.xy,i.xy)),2),0);
    }
    if(kind>5.5) {
        float t=_Age-_Ascent;
        float r=length(i.local)/_Volume.x;
        clip(1-r);
        float3 offset=i.local;
        if(hasFlight()) {
            // Sample the density at its advected position, independent of the falling light field.
            offset.xz+=i.shape.xy-i.shape.zw*(i.local.y*.01);
            offset.y-=min(32,3*t*t)+1.45*t;
            offset+=float3(19,7,-31)*_Route;
        } else offset+=float3(-1.7,-2.7-2.9*t,.6)*t;
        float3 uv=offset*.0085;
        float rho;
        if(_BurnModel.x>.5)rho=smokeDensity(uv,t);
        else {
            float a=tex3D(_Cloud,uv).r;
            float n=tex3D(_Cloud,uv*2.56+.14*a+.006*t).r;
            float fine=tex3D(_Cloud,uv*6.3+.25*n).r;
            float mist=saturate(.60*a+.28*n+.12*fine);
            rho=.026+pow(saturate(3.95*mist-1.67),2);
        }
        float3 illumination=emission(t,8+r*(_Volume.w-1)).rgb;
        float blush=saturate(illumination.r-illumination.g*1.7);
        if(_BurnModel.x>.5)blush*=.76;
        illumination.gb*=1-.57*blush;
        return float4(illumination*rho*_Gain*_Haze*(.41+1.61*blush)*_Volume.y*(1-smoothstep(.63,1,r)),0);
    }
    float r2=dot(i.xy,i.xy);
    if(abs(kind-1)<.1) {
        if(_Optics.x>.5)return float4(fireLine(i.xy.x,i.shape.y,i.local,i.radiance.rgb),0);
        float u=i.shape.y;
        float fire=.68+.22*sin(u)+.10*cos(3.57*u);
        if(_BurnModel.x>.5)fire=.22+.86*granularity(u*1.32);
        return float4(i.radiance.rgb*fire*exp2(-5*r2),0);
    }
    float2 v=i.shape.zw;
    if(kind<.5 && _Optics.x>.5)
        return float4(exposedStar(i.xy,v,i.radiance.rgb,i.shape.x,i.local,i.shape.y),0);
    float2 xy=i.xy+v*saturate(-dot(i.xy,v)/max(.0001,dot(v,v)));
    float dist=dot(xy,xy);
    float core=exp2(-146*dist);
    if(kind<.5 && _BurnModel.x>.5) {
        float along=saturate(-dot(i.xy,v)/max(.0001,dot(v,v)));
        core*=1-.61*along;
        core+=i.local.z*.18*exp2(-31*dist);
    }
    float glow=.28*exp2(-54*dist)+.045*exp2(-14*r2)+.011*exp2(-4*r2);
    glow+=(.056*i.local.x+.045*i.local.y)*exp2(-6*r2);
    return float4((i.radiance.rgb*(core+glow)+float3(.93,.94,1)*i.shape.x*core)*saturate(1-r2),0);
   }
   ENDCG
  }
 }
}
