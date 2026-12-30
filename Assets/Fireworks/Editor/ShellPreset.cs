using UnityEngine;

namespace Hanabi
{
    [CreateAssetMenu(menuName="花火/单发预设",fileName="花火")]
    public sealed class ShellPreset : ScriptableObject
    {
        public enum Shape { Shell, Filled, Ring, Fan, Palm, Heart, Star, Petals, Spiral, Sketch }
        [System.Serializable]
        public class Form
        {
            public Shape shape;
            public Vector3 angles,offset;
            [Range(0,1)] public float thickness;
            [Range(2,24)] public int branches=6;
            [Range(10,360)] public float arc=150;
            [Range(.1f,1.5f)] public float aspect=1;
            [Range(0,2.5f)] public float gravity=1;
            [Range(-360,360)] public float spin;
            [Range(0,1.5f)] public float delay;
            public bool closed=true;
            // Point indices where a new stroke begins. The first stroke always starts at zero.
            [HideInInspector] public int[] strokeStarts=System.Array.Empty<int>();
            public Vector2[] outline=System.Array.Empty<Vector2>();
            public bool Active=>shape!=Shape.Shell || angles!=Vector3.zero || offset!=Vector3.zero ||
                aspect!=1 || gravity!=1 || spin!=0 || delay!=0;
        }
        [System.Serializable]
        public class Launch
        {
            public bool custom;
            [Range(0,1)] public float drift;
            public Vector3[] points=System.Array.Empty<Vector3>();
            public float[] arrival=System.Array.Empty<float>();
            public bool tint;
            public Color color=new Color(1,.75f,.44f);
            [Range(0,2)] public float tail=1;
        }
        public Launch launch=new Launch();
        [System.Serializable]
        public class Layer
        {
            public Form form=new Form();
            [InspectorName("稳定编号")] public int id;
            [InspectorName("主星数"),Range(8,800)] public int count;
            [InspectorName("目标半径（米）"),Range(2,100)] public float radius;
            [InspectorName("收光时间（秒）"),Range(.5f,4)] public float life=2.45f;
            [InspectorName("阻力"),Range(0,.04f)] public float drag=.017f;
            [InspectorName("尾迹寿命"),Range(0,1.5f)] public float tail;
            [InspectorName("首次换色进度"),Range(.1f,.9f)] public float change=.58f;
            [InspectorName("初色"),ColorUsage(false,true)] public Color start;
            [InspectorName("末色"),ColorUsage(false,true)] public Color end;
            [Header("竞技菊 · 初色 → 展色 → 末色 → 收尾")]
            [InspectorName("展色"), ColorUsage(false,true)] public Color reveal=Color.white;
            [InspectorName("转末色进度"),Range(.1f,.99f)] public float second=.72f;
            [InspectorName("收尾色"), ColorUsage(false,true)] public Color finale=Color.white;
            [InspectorName("转收尾进度"),Range(.1f,1)] public float third=.89f;
            [InspectorName("星头亮度"),Range(0,3)] public float energy=1;
            [InspectorName("星芯辉光（光学）"),Range(0,2)] public float corona;
            [InspectorName("拖尾停发进度"),Range(.05f,1)] public float cutoff=.4f;
            [InspectorName("收尾闪烁"),Range(0,1)] public float glint;
            public Layer(int index,int stars,float r,float trail, Color first,Color last)
            {id=index;count=stars;radius=r;tail=trail;start=first;end=last;}
        }
        public enum Layout { Single, Ring, Sphere, Fan, Line }
        [System.Serializable]
        public class Branch
        {
            public string title="金色小菊";
            public int parent=-1, from; // 0 = every instance, otherwise one-based
            public Layout layout=Layout.Single;
            [Range(2,24)] public int copies=6;
            [Range(0,120)] public float spread=34;
            public Vector3 angles, target=new Vector3(24,12,0);
            [Range(5,360)] public float arc=130;
            [Range(0,2)] public float wait;
            [Range(.08f,4)] public float travel=.85f;
            [Range(0,.5f)] public float stagger;
            [Range(0,.8f)] public float scatterTime;
            [Range(0,1)] public float scatterSpace;
            public Vector3 first=new Vector3(0,5,0),second=new Vector3(0,4,0);
            [ColorUsage(false,true)] public Color tint=new Color(1,.68f,.31f);
            [Range(0,3)] public float light=.72f;
            [Range(0,1.5f)] public float trail=.32f;
            public Layer flower=new Layer(1,46,13,.35f,new Color(1,.78f,.38f),new Color(1,.49f,.16f)){
                life=1.38f,change=.30f,reveal=new Color(1,.68f,.26f),finale=new Color(1,.32f,.09f),
                cutoff=.69f,glint=.17f};
        }
        public Branch[] branches=System.Array.Empty<Branch>();
        [InspectorName("竞技菊 · 分段燃烧")] public bool competition;
        [Header("燃烧与烟尘 · 竞技菊")]
        [InspectorName("分星燃烧")] public bool individualBurn;
        [InspectorName("换色错开（秒）"),Range(0,.28f)] public float colorSpread=.14f;
        [InspectorName("碎星比例"),Range(0,1)] public float breakup=.48f;
        [InspectorName("烟尘遮光"),Range(0,2)] public float extinction=1;
        [InspectorName("星头与火线光学（需分星燃烧）")] public bool optics;
        [InspectorName("星头曝光拖长"),Range(.25f,2)] public float exposureLength=1;
        [InspectorName("星光扩散"),Range(0,2)] public float lightSpread=1;
        [InspectorName("火线细丝强度"),Range(0,2)] public float filament=1;
        [InspectorName("升空小花")] public bool risingFlowers;
        [InspectorName("逐发变化（16 条轨迹）")] public bool varyFlight=true;
        [InspectorName("最大发射偏角（度）"),Range(0,4)] public float launchSpread=1.6f;
        [InspectorName("风切变 X / Z（每升百米风速差）")] public Vector2 shear=new Vector2(1,.42f);
        [InspectorName("阵风强度（米每秒）"),Range(0,4)] public float gust=1.15f;
        [InspectorName("局部体积烟层数（0 关闭）"), Range(0,24)] public int slices=13;
        [InspectorName("随机种子")] public int seed=2026;
        [InspectorName("斐波那契球（对照）")] public bool fibonacci;
        [InspectorName("开花高度（米）"),Range(30,240)] public float height=114;
        [InspectorName("火粉密度"),Range(0,36)] public int dust=26;
        [InspectorName("烟晕强度"),Range(0,2)] public float haze=1;
        [InspectorName("星点松散度"),Range(0,.12f)] public float scatter=.044f;
        [InspectorName("升空时长（秒）"),Range(1,6)] public float ascent=2.8f;
        [InspectorName("水平风速 X / Z（米每秒）")] public Vector2 wind=new Vector2(1.2f,0);
        [InspectorName("总体亮度"),Range(.1f,4)] public float gain=1;
        [InspectorName("花层（外轮到内芯）")]
        public Layer[] layers={
            new Layer(1,324,79,1.45f,new Color(1,.69f,.32f),new Color(1,.93f,.78f)){drag=.024f,life=2.82f,change=.68f},
            new Layer(2,160,55,.77f,new Color(1,.53f,.27f),new Color(1,.21f,.19f)){life=2.36f,change=.42f},
            new Layer(3,86,35,.49f,new Color(1,.81f,.58f),new Color(.36f,.76f,1)){life=2.09f,change=.41f},
            new Layer(4,38,17,.31f,new Color(1,.87f,.66f),new Color(1,.52f,.19f)){life=1.77f,change=.45f}
        };
    }
}
