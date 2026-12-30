#ifndef HANABI_INCANDESCENCE
#define HANABI_INCANDESCENCE
// Enable, exposure length, scattered light and filament strength.
float4 _Optics;

// A short exposure of a moving point. Integrate a narrow spot along its
// projected path, then add the wider scattering shoulder. The soft ends
// overlap as velocity approaches zero, including rays aimed at the viewer.
float3 exposedStar(float2 xy,float2 travel,float3 rgb,float heat,float3 shape,float peak) {
    float motion=length(travel);
    float2 axis=travel/max(.0001,motion);
    float along=-dot(xy,axis);
    float w=shape.x;
    float d2=dot(xy,xy);
    float transverse=max(0,d2-along*along);
    float u=saturate(along/max(.001,motion));
    float endDist=along-motion*u;
    float2 center=xy+travel*.34;
    float roll=smoothstep(.01,.18,motion);
    float radius=w*(1-.29*roll*u);
    float r2=(transverse+endDist*endDist)/(radius*radius);
    // Bright leading knot and a tapering wake. Dim grains lose their white
    // centre first. Avoid the same hard white disc on every colour.
    // Add the pixel filter's variance to each lobe. Compensate for the
    // extra footprint so very small points don't flash on pixel crossings.
    float footprint=abs(ddx(xy.x));
    float variance=25.4*footprint*footprint;
    float norm=w*w/(w*w+variance);
    float narrow=radius*radius/(radius*radius+variance);
    float knot=exp2(-214*d2*norm/(w*w))*norm;
    float streak=exp2(-214*r2*narrow)*(1-.74*u*roll)*sqrt(narrow);
    float core=lerp(knot,streak,roll)*(1-.26*motion)+.33*roll*knot;
    float3 hot=rgb+float3(1,.95,.89)*heat*(.28+.56*smoothstep(.24,1.8,heat));
    float shoulder=exp2(-75*r2)*(.22-.12*u*roll);
    float wing=rcp(1+33*dot(center,center));
    float haze=wing*wing*(.083+.085*shape.y)+.012*wing;
    float3 veil=(rgb+heat*.51)*shape.z*(.046*exp2(-17*d2)+.014*exp2(-3*d2));
    float3 radiance=hot*core*peak+rgb*shoulder+(rgb*haze+veil)*_Optics.z;
    return radiance*(1-smoothstep(.67,1,d2));
}

// Time here is the emission time of a piece of trail, fixed in the ash.
// Band-limit short features when a pixel covers several successive grains.
float strandNoise(float x,float footprint) {
    return lerp(granularity(x),.5,smoothstep(.32,1.25,footprint));
}
float3 fireLine(float x,float age,float3 state,float3 rgb) {
    float phase=state.x, fresh=state.y;
    float time=age+phase*11;
    float dt=fwidth(age);
    float a=strandNoise(time*16,dt*16);
    float b=strandNoise(time*37+121,dt*37);
    float c=strandNoise(time*87+53,dt*87);
    float width=lerp(.92,.58,fresh);
    float center=(a-.5)*.21+(b-.5)*.10;
    float y=(x-center)/width;
    float spine=exp2(-24*y*y)*(.44+1.42*b);
    float s=y+.21+.34*(a-.5);
    float h=y-.26+.29*(b-.5);
    float threads=exp2(-65*s*s)*(.09+1.12*c*c)+exp2(-74*h*h)*(.12+1.34*a*a);
    float spark=smoothstep(.52,.94,c)*exp2(-42*y*y);
    float envelope=.29+.87*smoothstep(.08,.83,a*.63+b*.37);
    float3 ember=float3(1,.59,.32);
    float3 filament=ember*(threads+.18*exp2(-6*y*y))+spine;
    float3 white=rgb+float3(.04,.15,.24)*rgb.r*fresh;
    return envelope*(rgb*filament+white*(.30*spine+spark*1.33))*_Optics.w;
}
#endif
