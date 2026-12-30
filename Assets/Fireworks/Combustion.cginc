#ifndef HANABI_COMBUSTION
#define HANABI_COMBUSTION
// x: enable, y: per-star timing in seconds, z: optical depth multiplier, w: fragment fraction
float4 _BurnModel;

float grainHash(float x) {
    float v=frac(x*.1031);
    v*=v+33.33;
    return frac((v+v)*v);
}
float granularity(float x) {
    float h=floor(x),u=frac(x);
    return lerp(grainHash(h),grainHash(h+1),u*u*(3-2*u));
}

// A small region shares one part of the delay. Individual grains keep their own clock.
// The timing offsets fade in after ignition so that all rays start at the same origin.
float burnOffset(float t,float life,float3 d,float phase) {
    float pocket=sin(dot(d,float3(4.1,6.7,3.2))+_Route*2.1);
    float offset=.42*pocket+.93*(grainHash(487*phase)-.5)
        +.54*(granularity(763*phase+t*1.41)-.5);
    return smoothstep(.07,.61,t)*min(_BurnModel.y,.13*life)*offset;
}
float heatNoise(float t,float phase) {
    float slow=granularity(phase*1237+t*(6+4*phase));
    float rapid=granularity(phase*671+t*24);
    return .49+.69*slow+.35*rapid*rapid;
}

float smokeDensity(float3 uv,float time) {
    float a=tex3Dlod(_Cloud,float4(uv,0)).r;
    float b=tex3Dlod(_Cloud,float4(uv*2.56+.14*a+.006*time,0)).r;
    float c=tex3Dlod(_Cloud,float4(uv*6.3+.25*b,0)).r;
    float f=saturate(4.2*(.56*a+.30*b+.14*c)-1.79);
    // Fold the dense pockets into wider veils. Keep a floor for the extremely thin smoke.
    return .015+f*f*(.46+1.22*smoothstep(.36,.68,a));
}
// Integrate the column to the near boundary of the illuminated sphere. Geometry
// nearer the viewer sees a shorter smoke column, including at oblique angles.
float transmittance(float3 p,float t,bool detailed) {
    if(_Haze<=0 || _Volume.y<=0 || _BurnModel.z<=0)return 1;
    float4 air=routeSample(t,3);
    float2 center=carrier(t).xy;
    float drop=min(32,3*t*t);
    float3 r=p-float3(center.x,_Height-drop,center.y);
    float3 eye=_WorldSpaceCameraPos-unity_ObjectToWorld._m03_m13_m23;
    float3 view=eye-p;
    float dist=max(.001,length(view));
    float3 ray=view/dist;
    float along=dot(ray,r);
    float span=min(dist,max(0,sqrt(max(0,along*along+_Volume.x*_Volume.x-dot(r,r)))-along));
    float optical=0;
    int count=detailed?5:2;
    [loop] for(int s=0;s<count;s++) {
        float3 q=r+ray*(span*((s+.5)/count));
        float fade=1-smoothstep(.63,1,length(q)/_Volume.x);
        q.xz+=center-air.xy-air.zw*(q.y*.01);
        q.y-=drop+1.45*t;
        float3 uv=(q+float3(19,7,-31)*_Route)*.0085;
        float density;
        if(detailed)density=smokeDensity(uv,t);
        else {
            float n=saturate(tex3Dlod(_Cloud,float4(uv,0)).r*3.45-1.39);
            density=n*n;
        }
        optical+=fade*density;
    }
    return exp2(-optical*(span/(_Volume.x*count))*_BurnModel.z*_Haze*4.3*smoothstep(.05,.76,t));
}
#endif
