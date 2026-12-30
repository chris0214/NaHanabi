using UnityEditor;
using UnityEngine;

namespace Hanabi
{
    // Each group draws only fields used by the active rendering path.
    internal static class HanabiFields
    {
        static void Title(string title)
        {
            GUILayout.Space(7);
            EditorGUILayout.LabelField(title,EditorStyles.boldLabel);
        }

        static void Field(SerializedProperty p,string label,string tip="")
        {
            EditorGUILayout.PropertyField(p,new GUIContent(label,tip));
        }

        public static void Globals(SerializedObject so,int tab)
        {
            SerializedProperty Get(string key)=>so.FindProperty(key);
            void Draw(string key,string name,string tip="")=>Field(Get(key),name,tip);
            void Wind(string key,string label,string tip) {
                var p=Get(key);
                using(new EditorGUILayout.HorizontalScope()) {
                    EditorGUILayout.PrefixLabel(new GUIContent(label,tip));
                    float previous=EditorGUIUtility.labelWidth;
                    EditorGUIUtility.labelWidth=16;
                    EditorGUILayout.PropertyField(p.FindPropertyRelative("x"),new GUIContent("X",tip));
                    EditorGUILayout.PropertyField(p.FindPropertyRelative("y"),new GUIContent("Z",tip));
                    EditorGUIUtility.labelWidth=previous;
                }
            }
            bool competition=Get("competition").boolValue;
            if(tab==1) {
                Title("亮度与火粉");
                Draw("gain","总体亮度","整发花火的曝光倍率，范围 0.1 到 4。");
                Draw("dust","火粉密度","0 到 36。提高会增加独立火粉的数量与网格开销。");
                if(competition) {
                    Title("分段燃烧");
                    var burn=Get("individualBurn");
                    EditorGUI.BeginChangeCheck();
                    bool enabled=EditorGUILayout.Toggle(new GUIContent("分星燃烧","让各颗星错开燃烧、换色与破碎。"),burn.boolValue);
                    if(EditorGUI.EndChangeCheck())burn.boolValue=enabled;
                    if(Get("individualBurn").boolValue) {
                        Draw("colorSpread","换色错开（秒）","0 到 0.28 秒。增大后新旧颜色共存更久。");
                        Draw("breakup","碎星比例","每颗主星破碎的概率，0 到 1。");
                        Title("星头与火线");
                        Draw("optics","启用光学效果","使用运动方向、亮芯和细丝。每层辉光在花层页调整。");
                        if(Get("optics").boolValue) {
                            Draw("exposureLength","曝光拖长","0.25 到 2 倍。拖长快速移动的星头。");
                            Draw("lightSpread","星光扩散","0 到 2。世界已使用强辉光时可适当降低。");
                            Draw("filament","火线细丝强度","0 到 2。设为 0 关闭细丝，保留独立火粉。");
                        }
                    }
                }
                Title("烟雾");
                Draw("haze","烟晕强度","0 到 2。设为 0 并重新烘焙可移除烟雾。");
                if(competition) {
                    Draw("slices","体积烟层数","0 关闭。上限 24，层数越多，透明叠绘越多。");
                    if(Get("individualBurn").boolValue)
                        Draw("extinction","烟尘遮光","0 到 2。设为 0 保留受光的烟，取消对星点的遮挡。");
                }
            } else if(tab==2) {
                Title("升空");
                Draw("height","开花高度（米）","30 到 240 米，相对发射点。");
                Draw("ascent","升空时长（秒）","从点火到开花，1 到 6 秒。");
                if(competition) {
                    Draw("risingFlowers","升空小花","开启后沿上升段加入三组小花。");
                    Draw("varyFlight","逐发变化","开启后可在 16 条可重现的路线间轮换。");
                    Draw("launchSpread","偏角上限（度）","0 到 4 度，控制偏离发射轴的程度。");
                }
                Title("水平风场");
                Wind("wind","风速（米/秒）","世界 X 和 Z 方向，合量上限 20 米/秒。");
                if(competition) {
                    Wind("shear","每百米风速差","世界 X 和 Z 方向，合量上限 6 米/秒。");
                    Draw("gust","阵风（米/秒）","0 到 4 米/秒，改变随时间变化的风力。");
                }
            } else {
                Title("整体外观");
                Draw("competition","竞技菊 · 分段燃烧","关闭后使用早期双色花型。各层的额外配色会保留。");
                Draw("scatter","星点松散度","0 到 0.12。值越高，外轮越不规则。");
                Title("星点分布");
                Draw("seed","随机种子","相同编号和种子能复现分布。改变种子会影响整发。");
                Draw("fibonacci","斐波那契球","使用更均匀的球面分布作对照。");
            }
        }

        public static void Layer(SerializedProperty p,ShellPreset source,System.Action<float> seek,ref bool advanced,bool locked)
        {
            SerializedProperty Get(string key)=>p.FindPropertyRelative(key);
            void Draw(string key,string name,string tip="") {
                using(new EditorGUI.DisabledScope(locked))Field(Get(key),name,tip);
            }
            void Stage(string color,string key,string name) {
                using(new EditorGUILayout.HorizontalScope()) {
                    var progress=Get(key);
                    using(new EditorGUI.DisabledScope(locked)) {
                        var swatch=Get(color);
                        EditorGUI.BeginChangeCheck();
                        var value=EditorGUILayout.ColorField(GUIContent.none,swatch.colorValue,true,false,true,GUILayout.Width(65));
                        if(EditorGUI.EndChangeCheck())swatch.colorValue=value;
                        var label=new GUIContent(name,"相对本层收光时间的比例。右侧按钮跳到该时刻。");
                        EditorGUILayout.PropertyField(progress,label);
                    }
                    float seconds=progress.floatValue*Get("life").floatValue;
                    if(GUILayout.Button(seconds.ToString("0.00")+" s",EditorStyles.miniButton,GUILayout.Width(58)))seek(seconds);
                }
            }
            Title("形状与时长");
            Draw("radius","目标半径（米）","2 到 100 米，按本层收光时刻计算。");
            Draw("life","收光时间（秒）","开花后 0.5 到 4 秒。不含升空与碎星余光。");
            Draw("count","主星数","每层 8 到 800 颗。");
            Title("颜色与换色进度");
            Draw("start","初色");
            float prev=EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth=51;
            if(source.competition) {
                Stage("reveal","change","展色");
                Stage("end","second","末色");
                Stage("finale","third","收尾");
            } else Stage("end","change","末色");
            EditorGUIUtility.labelWidth=prev;
            Title("燃烧与拖尾");
            if(source.competition) {
                Draw("energy","星头亮度","本层亮度倍率，0 到 3。");
                if(source.individualBurn && source.optics)Draw("corona","星芯辉光","0 到 2，控制本层的附加辉光。");
                Draw("glint","收尾闪烁","0 到 1，增强末段的明灭变化。");
            }
            Draw("tail","尾迹寿命（秒）","0 到 1.5 秒，设为零取消本层拖尾。");
            if(source.competition)Draw("cutoff","拖尾停发进度","生命周期的 0.05 到 1。越小越早停止产生拖尾。");
            GUILayout.Space(6);
            advanced=EditorGUILayout.Foldout(advanced,"高级参数",true);
            if(advanced) {
                Draw("drag","阻力","0 到 0.04。过大的阻力可能使当前半径无法达到。");
                Draw("id","稳定编号","编号须唯一。它参与随机分布计算，调换层次时无需重编。");
            }
        }
    }
}
