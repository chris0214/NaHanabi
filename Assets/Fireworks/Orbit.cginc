#ifndef HANABI_ORBIT
#define HANABI_ORBIT
Texture2D<float2> _Paths;
float4 _Paths_TexelSize;
float2 pathAB(float s,float mu,float page)
{
    float y=1-sqrt(saturate(.5-.5*mu));
    float2 xy=float2(127*saturate(s),31*y+page*32);
    int2 lo=min(int2(xy),int2(126,30+page*32));
    float2 f=xy-lo;
    float2 a=lerp(_Paths.Load(int3(lo,0)),_Paths.Load(int3(lo+int2(1,0),0)),f.x);
    float2 b=lerp(_Paths.Load(int3(lo+int2(0,1),0)),_Paths.Load(int3(lo+1,0)),f.x);
    return lerp(a,b,f.y);
}
#endif
