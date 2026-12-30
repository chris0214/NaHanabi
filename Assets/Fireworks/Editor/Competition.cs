using System;
using UnityEngine;

namespace Hanabi
{
    // The first eight rows contain linear star radiance and trail emission.
    // The following rows sample the light field at increasing radii, in world metres.
    static class Competition
    {
        const int Columns=301, Bands=64, Offset=8;
        public const float Seconds=6;
        static Color RGB(int hex)=>new Color((hex>>16)/255f,((hex>>8)&255)/255f,(hex&255)/255f);
        public static ShellPreset Sample()
        {
            var p=ScriptableObject.CreateInstance<ShellPreset>();
            p.competition=true;
            p.individualBurn=true;
            p.optics=true;
            p.haze=.74f;
            p.extinction=1.07f;
            p.risingFlowers=false;
            p.wind=new Vector2(1.9f,-.75f);
            p.scatter=.031f;
            p.height=122; p.ascent=4.55f; p.dust=22;
            p.layers=new[]{
                new ShellPreset.Layer(1,495,82,.57f,RGB(0xffb6a2),RGB(0xff214e)){
                    life=3.19f,drag=.024f,change=.462f,reveal=RGB(0x779bff),
                    second=.691f,third=.882f,finale=RGB(0xc2b593),cutoff=.469f,energy=1.18f,corona=.10f},
                new ShellPreset.Layer(2,286,51,.22f,RGB(0xff7694),RGB(0xfed3b5)){
                    life=3.12f,drag=.020f,change=.378f,reveal=RGB(0xe8f4ff),
                    second=.68f,third=.89f,finale=RGB(0xd79360),cutoff=.32f,energy=1.32f,corona=1.25f},
                new ShellPreset.Layer(3,136,31,.14f,RGB(0xffefcc),RGB(0xf4bca5)){
                    life=3.16f,drag=.018f,change=.27f,reveal=RGB(0x86aaff),
                    second=.56f,third=.82f,finale=RGB(0xf9c891),cutoff=.23f,energy=1.17f,glint=.41f,corona=1.10f},
                new ShellPreset.Layer(4,49,15,.08f,RGB(0xffcc91),RGB(0xffeeee)){
                    life=3.04f,drag=.017f,change=.265f,reveal=RGB(0xff5477),
                    second=.56f,third=.81f,finale=RGB(0xe99758),cutoff=.16f,energy=1.23f,corona=1.25f}
            };
            return p;
        }
        public static float VolumeRadius(ShellPreset p,System.Collections.Generic.List<Cascade.Bloom> plan) {
            float r=0;
            foreach(var l in p.layers)r=Mathf.Max(r,l.radius);
            foreach(var e in plan)if(e.group>=0)r=Mathf.Max(r,e.at.magnitude+e.layer.radius);
            return Mathf.Max(25,r*1.56f);
        }
        static float Ramp(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        static Color Burn(ShellPreset.Layer l,float t)
        {
            float k=t/l.life;
            float w=Mathf.Min(.021f,.4f*Mathf.Min(l.second-l.change,l.third-l.second));
            var c=Color.Lerp(l.start.linear,l.reveal.linear,Ramp(l.change-w,l.change+w,k));
            c=Color.Lerp(c,l.end.linear,Ramp(l.second-w,l.second+w,k));
            c=Color.Lerp(c,l.finale.linear,Ramp(l.third-w,l.third+w,k));
            float dip=Mathf.Min(Mathf.Abs(k-l.change),Mathf.Min(Mathf.Abs(k-l.second),Mathf.Abs(k-l.third)));
            c*=l.energy*Ramp(0,.09f,t)*(.47f+.53f*Ramp(0,w*1.4f,dip))*
                (1-Ramp(l.life-.14f,l.life,t))*(1-.21f*k);
            c.a=Ramp(.02f,.22f,t)*(1-Ramp(l.cutoff*.72f,l.cutoff,k));
            return c;
        }
        // Each composition burns out before its successor catches. The small overlap
        // is local to one star. Neighbours have different clocks in Combustion.cginc.
        static Color Grain(ShellPreset.Layer layer,float t)
        {
            float a=layer.change*layer.life,b=layer.second*layer.life,c=layer.third*layer.life;
            float window=Mathf.Min(.063f,.43f*Mathf.Min(b-a,c-b));
            float Out(float x)=>1-Ramp(x-window,x+.13f*window,t);
            float In(float x)=>Ramp(x-.24f*window,x+window,t);
            var light=layer.start.linear*Out(a)+layer.reveal.linear*(In(a)*Out(b))
                      +layer.end.linear*(In(b)*Out(c))+layer.finale.linear*In(c);
            float fade=1-Ramp(layer.life-Mathf.Min(.34f,.14f*layer.life),layer.life,t);
            float progress=t/layer.life;
            light*=layer.energy*Ramp(.012f,.12f,t)*fade*(1-.29f*progress);
            light.a=Ramp(.01f,.13f,t)*(1-Ramp(.61f*layer.cutoff,layer.cutoff,progress));
            return light;
        }

        // The smoke and sky see the ensemble of burning grains, not a single star's dip.
        static Color Average(ShellPreset.Layer l,float t,float spread)
        {
            var sum=Color.clear;
            for(int i=-6;i<=6;i++){
                float age=t+i*(spread/5f)*Ramp(.08f,.56f,t);
                sum+=Grain(l,age)*(7-Mathf.Abs(i));
            }
            return sum*(1f/49);
        }

        public static void Bake(ShellPreset p,ShellBaker.Product product,Color[] paths,System.Collections.Generic.List<Cascade.Bloom> plan)
        {
            int firstChild=Bands+Offset+Flight.Rows*Flight.Count(p);
            int height=firstChild+p.branches.Length;
            if(p.branches.Length>0)product.material.SetVector("_Children",new Vector4(p.layers.Length,firstChild-p.layers.Length,0,0));
            var data=new Color[Columns*height];
            Flight.Write(p,data,Columns,Bands+Offset);
            float extent=VolumeRadius(p,plan);
            product.sky=new Color[Columns];
            foreach(var e in plan) {
                var l=e.layer;
                int i=e.page,row=e.group<0?i:firstChild+e.group;
                if(!(l.change<l.second && l.second<l.third && l.third<=1 && l.cutoff>0 && l.cutoff<=1))
                    throw new ArgumentException((e.group<0?Authoring.LayerName(i):Cascade.Label(e.group))+" · 换色进度须依次增加，拖尾停发进度须在 0 到 1 之间");
                for(int j=0;j<Columns;j++) {
                    float t=Seconds*j/(Columns-1);
                    if(e.number<=1) {
                        var light=p.individualBurn?Grain(l,t):Burn(l,t);
                        if(e.group>=0) {
                            // Ease into full radiance as tightly packed stars separate.
                            float gain=Mathf.Lerp(.075f,1,Ramp(0,Mathf.Min(.38f,l.life*.37f),t));
                            light.r*=gain;light.g*=gain;light.b*=gain;
                        }
                        data[row*Columns+j]=light;
                    }
                    float age=t-e.open;
                    if(age<0)continue;
                    var star=p.individualBurn?Average(l,age,p.colorSpread):Burn(l,age);
                    // Near-horizontal trajectory for the shell's mean radius.
                    float x=Mathf.Clamp01(age/l.life)*(Orbit.Width-1);
                    int lo=Mathf.Min((int)x,Orbit.Width-2);
                    int ix=(Orbit.Height*i+9)*Orbit.Width+lo;
                    float r=Mathf.Lerp(paths[ix].r,paths[ix+1].r,x-lo);
                    if(e.group>=0)r=Mathf.Sqrt(r*r+e.at.sqrMagnitude);
                    var power=(star+new Color(1,.39f,.14f)*star.a*l.tail*.38f)*
                        (Mathf.Pow(l.count/495f,.78f)*Mathf.Lerp(.36f,1,Ramp(.05f,.55f,t)));
                    if(p.individualBurn) {
                        // Cooling coals continue to illuminate the smoke without reviving the core.
                        float late=Ramp(.7f,.95f,age/l.life);
                        power*=1-.21f*late;
                        power+=new Color(1,.36f,.095f)*(.047f*l.energy*p.breakup*late*
                            Mathf.Exp(-4.2f*Mathf.Max(0,age-l.life)));
                    }
                    if(e.group>=0)power*=.135f*Ramp(0,.26f,age);
                    product.sky[j]+=power;
                    for(int b=0;b<Bands;b++){
                        float d=b*extent/(Bands-1);
                        float u=(d-r)/(.125f*extent+.13f*r);
                        data[(Offset+b)*Columns+j]+=power*(.044f+.96f/(1+u*u));
                    }
                }
            }
            for(int j=0;j<Columns;j++) {
                float t=Seconds*j/(Columns-1);
                var flash=new Color(1,.61f,.32f)*Mathf.Exp(-t*8);
                product.sky[j]=(product.sky[j]*.34f+flash)*p.gain;
                for(int b=0;b<Bands;b++)
                    data[(Offset+b)*Columns+j]+=flash*(3.5f*Mathf.Exp(-.06f*b));
            }
            if(p.individualBurn) {
                // Short causal averaging suppresses global colour flashes on narrow changes.
                float follow=1-Mathf.Exp(-Seconds/((Columns-1)*.060f));
                for(int j=1;j<Columns;j++) {
                    float alpha=Mathf.Lerp(1,follow,Ramp(5,17,j));
                    product.sky[j]=Color.Lerp(product.sky[j-1],product.sky[j],alpha);
                    for(int b=0;b<Bands;b++) {
                        int index=(Offset+b)*Columns+j;
                        data[index]=Color.Lerp(data[index-1],data[index],alpha);
                    }
                }
            }
            product.material.SetVector("_BurnModel",new Vector4(p.individualBurn?1:0,p.colorSpread,p.extinction,p.breakup));
            if(p.launch.tint) {
                var c=p.launch.color.linear;
                product.material.SetVector("_Comet",new Vector4(c.r,c.g,c.b,p.launch.tail));
            }
            product.material.SetFloat("_LocalOrigins",product.mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord5)?1:0);
            product.material.SetVector("_Optics",new Vector4(p.optics && p.individualBurn?1:0,
                p.exposureLength,p.lightSpread,p.filament));
            var show=product.show=new Texture2D(Columns,height,TextureFormat.RGBAHalf,false,true){
                name="Emission",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            show.SetPixels(data);show.Apply(false,false);
            if(p.slices>0 && p.haze>0)product.smoke=Cloud();
            product.BindLighting(true);
            product.material.SetVector("_Volume",new Vector4(extent,p.slices>0?1f/p.slices:0f,Seconds,Bands));
        }

        // Periodic 3D value noise. Bake once per preview session, with no camera-space history.
        static byte[] density;
        static Texture3D Cloud()
        {
            const int N=64;
            if(density==null) {
                var rng=new System.Random(407);
                var map=new float[N*N*N];
                for(int size=4;size<=32;size*=2) {
                    float[] grid=new float[size*size*size];
                    for(int i=0;i<grid.Length;i++)grid[i]=(float)rng.NextDouble();
                    int S=N/size;
                    float At(int x,int y,int z)=>grid[x%size+size*(y%size+size*(z%size))];
                    float U(int a)=>Mathf.SmoothStep(0,1,(a%S)/(float)S);
                    for(int z=0;z<N;z++)for(int y=0;y<N;y++)for(int x=0;x<N;x++) {
                        int a=x/S,b=y/S,c=z/S;
                        float tx=U(x),ty=U(y);
                        float Plane(int k)=>Mathf.Lerp(Mathf.Lerp(At(a,b,k),At(a+1,b,k),tx),
                            Mathf.Lerp(At(a,b+1,k),At(a+1,b+1,k),tx),ty);
                        map[x+N*(y+N*z)]+=Mathf.Lerp(Plane(c),Plane(c+1),U(z))*2f/size;
                    }
                }
                density=Array.ConvertAll(map,f=>(byte)Mathf.Clamp(Mathf.RoundToInt(f*272),0,255));
            }
            var tex=new Texture3D(N,N,N,TextureFormat.R8,false){name="Smoke",wrapMode=TextureWrapMode.Repeat};
            tex.SetPixelData(density,0);tex.Apply(false,false);
            return tex;
        }
    }
}
