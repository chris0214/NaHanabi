using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

namespace Hanabi
{
    public sealed partial class HanabiWindow
    {
        internal string filter="";
        internal int fieldCount;
        internal Rect sampleField;
        readonly HashSet<string> expanded=new HashSet<string>{"整发"};
        static readonly Dictionary<string,string> FieldTitles=new Dictionary<string,string>{
            {"competition","分段燃烧（竞技菊）"},{"individualBurn","分星燃烧"},{"colorSpread","换色错开（秒）"},
            {"breakup","碎星比例"},{"extinction","烟尘遮光"},{"optics","星头与火线光学"},
            {"exposureLength","星头曝光拖长"},{"lightSpread","星光扩散"},{"filament","火线细丝强度"},
            {"risingFlowers","升空小花"},{"varyFlight","逐发变化"},{"launchSpread","发射偏角上限"},
            {"shear","风切变 X / Z"},{"gust","阵风强度"},{"slices","体积烟层数"},{"seed","随机种子"},
            {"fibonacci","斐波那契球"},{"height","开花高度（米）"},{"dust","火粉密度"},{"haze","烟晕强度"},
            {"scatter","星点松散度"},{"ascent","升空时长（秒）"},{"wind","水平风速 X / Z"},{"gain","整体亮度"},
            {"id","稳定编号"},{"count","星点数量"},{"radius","目标半径（米）"},{"life","收光时长（秒）"},
            {"drag","空气阻力"},{"change","首次换色进度"},{"start","初色"},{"end","末色"},{"reveal","展色"},
            {"finale","收尾色"},{"third","转收尾进度"},{"energy","星头亮度"},{"corona","星芯辉光"},
            {"cutoff","拖尾停发进度"},{"glint","收尾闪烁"},
            {"shape","花型轮廓"},{"angles","旋转角度"},{"offset","花心偏移"},{"thickness","厚度与松散度"},
            {"branches","枝条或尖角数"},{"arc","扇面角度"},{"aspect","纵向拉伸"},{"gravity","下坠倍率"},
            {"spin","自转速度"},{"delay","延迟开花"},{"closed","闭合轮廓"},{"outline","手绘点"},
            {"custom","自定义升空路线"},{"drift","升空随风偏移"},{"points","路线控制点"},{"arrival","到达时间比例"},
            {"tint","自定义尾火"},{"color","尾火颜色"},{"tail","拖尾亮度"},{"title","分组名称"},
            {"parent","上级分组"},{"from","母花编号（0 全部）"},{"layout","分布方式"},{"copies","每朵发出数量"},
            {"spread","分布半径"},{"target","目标相对位置"},{"wait","起飞前等待"},{"travel","飞行时长"},
            {"stagger","发射间隔"},{"scatterTime","随机延后"},{"scatterSpace","随机位置偏移"},
            {"first","起段弯曲"},{"second","末段弯曲"},{"light","飞行亮度"},{"trail","飞行留痕"}
        };
        void AllFields() {
            using(new EditorGUILayout.HorizontalScope()) {
                EditorGUI.BeginChangeCheck();
                filter=EditorGUILayout.TextField(filter,EditorStyles.toolbarSearchField);
                if(EditorGUI.EndChangeCheck())simpleScroll=Vector2.zero;
                if(GUILayout.Button("清空",GUILayout.Width(47))){filter="";simpleScroll=Vector2.zero;GUI.FocusControl(null);}
            }
            EditorGUILayout.HelpBox("可搜中文或字段名，例如「风」「重力」「tail」。这里也列出未开启的效果，需启用相应功能才可见。增删花层、路线点和子花请用精细编辑。",MessageType.None);
            using(var sc=new EditorGUILayout.ScrollViewScope(simpleScroll)) {
                simpleScroll=sc.scrollPosition;
                var q=filter.Trim().Replace("重力","下坠").ToLowerInvariant();
                int hits=0;
                void Section(string name,SerializedProperty parent,bool layer=false,bool childShape=false) {
                    string key=parent==null?"root":parent.propertyPath;
                    bool searching=q.Length>0,visible=false;
                    bool open=expanded.Contains(name);
                    if(!searching) {
                        open=EditorGUILayout.Foldout(open,name,true,EditorStyles.foldoutHeader);
                        if(open)expanded.Add(name);else expanded.Remove(name);
                        if(!open)return;
                    }
                    var p=parent==null?so.GetIterator():parent.Copy();
                    int depth=parent==null?0:parent.depth+1;
                    bool proceed=p.NextVisible(true);
                    while(proceed && p.depth==depth) {
                        // Child blooms use flight time and destination. Cascade requires these two offsets to stay zero.
                        if(childShape && (p.name=="delay" || p.name=="offset")) {
                            proceed=p.NextVisible(false);continue;
                        }
                        if(p.name!="m_Script" && (p.propertyType!=SerializedPropertyType.Generic || p.name=="outline" || p.name=="points" || p.name=="arrival")) {
                            string label=FieldTitles.TryGetValue(p.name,out var title)?title:p.displayName;
                            if(p.name=="wait")label="起飞前等待（延迟）";
                            if(p.name=="target")label="开花位置（相对偏移）";
                            if(layer && p.name=="tail")label="拖尾寿命（秒）";
                            if(layer && p.name=="second")label="转末色进度";
                            if(p.name=="tint" && p.propertyType==SerializedPropertyType.Color)label="飞行颜色";
                            if(!searching || (name+label+" "+p.propertyPath).ToLowerInvariant().Contains(q)) {
                                if(searching && !visible)GUILayout.Label(name,EditorStyles.boldLabel);
                                visible=true;hits++;
                                var content=new GUIContent(label,p.propertyPath);
                                if(p.isArray && p.propertyType!=SerializedPropertyType.String){
                                    if(p.arraySize==0)GUILayout.Label(label+"  ·  暂无，请在精细编辑中添加",EditorStyles.miniLabel);
                                    for(int j=0;j<p.arraySize;j++) {
                                        var item=p.GetArrayElementAtIndex(j);
                                        bool fixedPoint=p.name=="points" && j==0 || p.name=="arrival" && (j==0 || j==p.arraySize-1);
                                        using(new EditorGUI.DisabledScope(fixedPoint))EditorGUILayout.PropertyField(item,new GUIContent(label+" "+(j+1)));
                                    }
                                } else if(p.name=="shape" || p.name=="layout") {
                                    var names=p.name=="shape"?Patterns.Names:Arrangement;
                                    int value=EditorGUILayout.Popup(content,p.enumValueIndex,System.Array.ConvertAll(names,s=>new GUIContent(s)));
                                    if(value!=p.enumValueIndex)p.enumValueIndex=value;
                                } else if(p.name=="parent") {
                                    int n=0;
                                    while(n<source.branches.Length && key!="branches.Array.data["+n+"]")n++;
                                    var list=new string[n+1];list[0]="主花";
                                    for(int i=0;i<n;i++)list[i+1]=(i+1)+"  "+source.branches[i].title;
                                    int next=EditorGUILayout.Popup(label,p.intValue+1,list)-1;
                                    if(next!=p.intValue){p.intValue=next;parent.FindPropertyRelative("from").intValue=0;}
                                } else if(p.name=="from" && parent.FindPropertyRelative("parent").intValue<0) {
                                    EditorGUILayout.LabelField("母花编号","从主花出发，无需编号");
                                } else {
                                    EditorGUILayout.PropertyField(p,content);
                                    if(p.propertyPath=="gain" && Event.current.type==EventType.Repaint) {
                                        var r=GUILayoutUtility.GetLastRect();
                                        sampleField=new Rect(GUIUtility.GUIToScreenPoint(r.position)-hostOrigin,r.size);
                                    }
                                }
                            }
                        }
                        proceed=p.NextVisible(false);
                    }
                    if(visible)GUILayout.Space(6);
                }
                Section("整发",null);
                Section("升空路线与尾火",so.FindProperty("launch"));
                void Flower(string name,SerializedProperty l,bool child=false) {
                    Section(name+" · 星粒与配色",l,true);
                    Section(name+" · 花型与运动",l.FindPropertyRelative("form"),childShape:child);
                }
                var layers=so.FindProperty("layers");
                for(int i=0;i<layers.arraySize;i++)Flower(Authoring.LayerName(i),layers.GetArrayElementAtIndex(i));
                var groups=so.FindProperty("branches");
                for(int i=0;i<groups.arraySize;i++){
                    var b=groups.GetArrayElementAtIndex(i);
                    string name="子花 "+(i+1)+"  "+b.FindPropertyRelative("title").stringValue;
                    Section(name+" · 飞行",b);
                    Flower(name,b.FindPropertyRelative("flower"),true);
                }
                fieldCount=hits;
                if(hits==0 && q.Length>0)GUILayout.Label("当前样式中没有匹配项，试试缩短关键词。");
            }
        }
    }
}
