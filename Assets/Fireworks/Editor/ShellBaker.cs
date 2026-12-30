using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Hanabi
{
    internal static class ShellBaker
    {
        internal const int Steps=24, WakeCount=96;
        internal class Product : IDisposable
        {
            public Mesh mesh;
            public Material material;
            public Texture2D paths;
            public float duration;
            public Texture2D show;
            public Texture3D smoke;
            public Color[] sky;
            public void BindLighting(bool attach) {
                if(!show)return;
                material.SetTexture("_Show",attach?show:null);
                material.SetTexture("_Cloud",attach?smoke:null);
            }
            public void Dispose() {
                foreach(var o in new Object[]{mesh,material,paths,show,smoke})
                    if(o && !EditorUtility.IsPersistent(o)) Object.DestroyImmediate(o);
            }
        }
        sealed class Builder
        {
            readonly List<Vector3> positions=new List<Vector3>();
            readonly List<int> indices=new List<int>();
            readonly List<Vector4> origins=new List<Vector4>();
            public Vector4 origin;
            public Vector3 control;
            public bool hasOrigins;
            public float turn;
            readonly List<Vector4>[] streams={new List<Vector4>(),new List<Vector4>(),new List<Vector4>(),new List<Vector4>(),new List<Vector4>()};
            public Vector4 direction,burn;
            public float phase;
            public Color first,last;
            void Point(float x,float y,int kind,float fraction)
            {
                positions.Add(kind==9?control:new Vector3(phase,turn,0));
                if(hasOrigins)origins.Add(origin);
                streams[0].Add(new Vector4(x,y,kind,fraction));
                streams[1].Add(direction);
                streams[2].Add(burn);
                streams[3].Add(first.linear);
                streams[4].Add(last.linear);
            }
            void Face(int n) {
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);
                indices.Add(n+2);indices.Add(n+1);indices.Add(n+3);
            }
            public void Quad(int kind,float birth=0)
            {
                Face(positions.Count);
                Point(-1,-1,kind,birth); Point(1,-1,kind,birth);
                Point(-1,1,kind,birth); Point(1,1,kind,birth);
            }
            public void Strip(int kind=1)
            {
                for(int i=0;i<=Steps;i++) {
                    if(i<Steps)Face(positions.Count);
                    Point(-1,0,kind,(float)i/Steps);
                    Point(1,0,kind,(float)i/Steps);
                }
            }
            public Mesh Build(float height,float maxDistance)
            {
                var mesh=new Mesh {name="Geometry", indexFormat=positions.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.SetVertices(positions);
                for(int i=0;i<streams.Length;i++)mesh.SetUVs(i,streams[i]);
                if(hasOrigins)mesh.SetUVs(5,origins);
                mesh.SetTriangles(indices,0,false);
                mesh.bounds=new Bounds(Vector3.up*height/2,Vector3.one*maxDistance*2+Vector3.up*height);
                return mesh;
            }
        }
        public static Product Generate(ShellPreset preset)
        {
            if(!preset || preset.layers==null || preset.layers.Length<1 || preset.layers.Length>8)
                throw new ArgumentException("请选择含 1 至 8 层的预设");
            if(!(preset.ascent>=1 && preset.ascent<=6 && preset.height>=30 && preset.height<=240 &&
                 preset.wind.magnitude<=20 && preset.gain>=.1f && preset.gain<=4))
                throw new ArgumentException("检查升空、亮度与风速（≤ 20 m/s）");
            var ids=new HashSet<int>();
            var plan=Cascade.Plan(preset);
            int pages=preset.layers.Length+preset.branches.Length;
            var speeds=new float[pages];
            var pixels=new Color[Orbit.Width*Orbit.Height*pages];
            var builder=new Builder();
            builder.hasOrigins=preset.branches.Length>0;
            var issue=Patterns.Error(preset);
            if(issue!=null)throw new ArgumentException(issue);
            foreach(var layer in preset.layers)if(layer!=null &&
                (layer.form.delay>0 || layer.form.offset!=Vector3.zero))builder.hasOrigins=true;
            float end=.35f,maxDist=0;
            foreach(var e in plan) {
                int i=e.page;
                var l=e.layer;
                string label=e.group<0?Authoring.LayerName(i):Cascade.Label(e.group);
                if(l==null || e.group<0 && !ids.Add(l.id))throw new ArgumentException($"第 {i+1} 层编号重复或缺失，请分配独立编号");
                if(!(l.count>=8 && l.count<=800 && l.life>=.5f && l.life<=4 && l.drag>=0 && l.drag<=.04f &&
                     l.radius>=2 && l.radius<=100 && l.tail>=0 && l.tail<=1.5f && l.change>=.1f && l.change<=.9f))
                    throw new ArgumentException(label+" · 参数超出可用范围");
                var form=l.form;
                if(speeds[i]==0) {
                    try {speeds[i]=Orbit.Speed(l.radius,l.life,l.drag);}
                    catch(ArgumentException ex) {throw new ArgumentException(label+" · "+ex.Message);}
                    Orbit.Fill(pixels,i,speeds[i],l.life,l.drag);
                    if(form.gravity!=1) {
                        int page=Orbit.Width*Orbit.Height;
                        for(int n=i*page;n<(i+1)*page;n++)pixels[n].g*=form.gravity;
                    }
                }
                builder.origin=new Vector4(e.at.x,e.at.y,e.at.z,e.open);
                if(e.group>=0) {
                    var branch=preset.branches[e.group];
                    if(branch.light>0) {
                        builder.direction=new Vector4(e.start.x,e.start.y,e.start.z,e.depart);
                        builder.burn=new Vector4(e.a.x,e.a.y,e.a.z,branch.trail);
                        builder.control=e.b;
                        builder.first=branch.tint;builder.first.a=branch.light;
                        builder.last=Color.white;builder.last.a=(e.seed%10007)/10007f;
                        builder.Quad(9,-1);
                        if(branch.trail>0)builder.Strip(9);
                        maxDist=Mathf.Max(maxDist,e.a.magnitude,e.b.magnitude);
                        end=Math.Max(end,e.open+Math.Max(.12f,branch.trail));
                    }
                }
                builder.turn=form.Active?10+form.spin*Mathf.Deg2Rad:0;
                int seed=unchecked(preset.seed*397 ^ l.id*48611 ^ e.seed);
                var directions=Patterns.Sample(l,seed,preset.fibonacci);
                var rng=new System.Random(seed ^ 9123);
                float Rand()=>(float)rng.NextDouble();
                builder.first=l.start;builder.last=l.end;
                // The primary star carries the layer's scattering weight in the
                // unused alpha channel. This does not change its motion samples.
                if(preset.competition && preset.optics)builder.first.a=l.corona;
                var chips=new System.Random(seed ^ 34813);
                float FragmentRandom()=>(float)chips.NextDouble();
                var dustRng=new System.Random(seed ^ 713);
                int number=0;
                foreach(var p in directions) {
                    builder.direction=new Vector4(p.x,p.y,p.z,i);
                    builder.phase=Rand();
                    builder.burn=new Vector4(l.life,l.tail,preset.competition?l.glint:l.change,builder.phase);
                    // Alpha is unused by the HDR colour controls and survives linear conversion.
                    // It stores the split time in seconds so the parent loses energy at separation.
                    bool split=preset.competition && preset.individualBurn && FragmentRandom()<preset.breakup;
                    float when=0;
                    if(split) {
                        bool late=FragmentRandom()<.44f;
                        when=l.life*(late?.74f+.21f*FragmentRandom():.13f+.49f*FragmentRandom());
                    }
                    builder.last.a=when;
                    builder.Quad(0);
                    if(split) {
                        int pieces=2+(int)(FragmentRandom()*3);
                        for(int j=0;j<pieces;j++){
                            float delay=.033f*FragmentRandom();
                            float cooling=.14f+.35f*FragmentRandom();
                            if(j==0 && when>.7f*l.life && FragmentRandom()<.47f)
                                cooling=.73f+.60f*FragmentRandom();
                            builder.burn=new Vector4(l.life,cooling,l.glint,FragmentRandom());
                            builder.Quad(8,when+delay);
                            end=Math.Max(end,e.open+when+delay+cooling+.06f);
                        }
                        builder.burn=new Vector4(l.life,l.tail,l.glint,builder.phase);
                    }
                    if(!preset.competition && preset.haze>0 && (number++%9)==0) builder.Quad(5);
                    if(l.tail<=0)continue;
                    builder.Strip();
                    int per=Mathf.RoundToInt(preset.dust*Mathf.Clamp01(l.tail));
                    if(preset.competition)per=Mathf.RoundToInt(per*(.2f+1.5f*builder.phase*builder.phase));
                    for(int spark=0;spark<per;spark++){
                        builder.burn.w=(float)dustRng.NextDouble();
                        float sample=(spark+(float)dustRng.NextDouble())/per;
                        builder.Quad(2,preset.competition ? l.cutoff*(.05f+.95f*sample) : .03f+.96f*sample);
                    }
                }
                end=Math.Max(end,e.open+(preset.competition?Math.Max(l.life+.32f,l.life*l.cutoff+1.2f*l.tail):l.life+l.tail*1.55f));
                maxDist=Math.Max(maxDist,l.radius*(form.Active?2.6f:1)+e.at.magnitude+5*l.life*l.life*form.gravity+speeds[i]*.08f);
            }
            builder.origin=Vector4.zero;builder.turn=0;
            builder.burn=Vector4.one;
            builder.Quad(4);builder.Quad(3,-1);
            var comet=new System.Random(preset.competition?preset.seed^136:136);
            int count=preset.competition?780:384;
            for(int i=0;i<count;i++) {
                builder.burn.w=(float)comet.NextDouble();
                builder.Quad(3,(i+(preset.competition?.8f*(float)comet.NextDouble():0))/count);
            }
            if(preset.competition) {
                if(preset.launch.custom)maxDist+=200;
                if(preset.haze>0 && preset.slices>0) {
                    for(int j=0;j<preset.slices;j++) builder.Quad(6,(j+.5f)/preset.slices);
                    for(int j=0;j<WakeCount;j++) {
                        builder.burn.w=(float)comet.NextDouble();
                        builder.Quad(7,(j+.5f)/WakeCount);
                    }
                }
                if(preset.risingFlowers) {
                    for(int k=0;k<3;k++) {
                        foreach(var dir in Orbit.Directions(52,preset.seed+17*k,false)) {
                            builder.direction=new Vector4(dir.x,dir.y,dir.z,k);
                            builder.phase=(float)comet.NextDouble();
                            builder.Quad(5);
                        }
                    }
                }
                maxDist=Math.Max(maxDist,Competition.VolumeRadius(preset,plan)*1.8f);
                maxDist+=preset.ascent*preset.wind.magnitude+2.2f*preset.height*Mathf.Tan(preset.launchSpread*Mathf.Deg2Rad)
                    +(end+preset.ascent)*(preset.shear.magnitude*(1+preset.height/100f)+1.6f*preset.gust);
            }
            var result=new Product();
            try {
                result.mesh=builder.Build(preset.height,maxDist+end*preset.wind.magnitude+35);
                result.paths=Orbit.Texture(pixels);
                result.paths.name="Motion";
                var shader=Shader.Find(preset.competition?"Fireworks/Competition":"Fireworks/Hanabi");
                if(!shader || ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("花火着色器未通过编译");
                var mat=result.material=new Material(shader){name="Shell"};
                mat.SetTexture("_Paths",result.paths);
                mat.SetFloat("_Age",-1);
                mat.SetFloat("_Ascent",preset.ascent);
                mat.SetFloat("_Height",preset.height);
                mat.SetFloat("_Gain",preset.gain);
                mat.SetFloat("_Haze",preset.haze);
                mat.SetFloat("_Scatter",preset.scatter);
                mat.SetVector("_Wind",new Vector4(preset.wind.x,0,preset.wind.y,0));
                result.duration=preset.ascent+Math.Max(end,1.1f);
                if(preset.competition) {
                    mat.SetVector("_Shear",new Vector4(preset.shear.x,0,preset.shear.y,0));
                    Competition.Bake(preset,result,pixels,plan);
                }
                return result;
            } catch {result.Dispose();throw;}
        }
    }
}
