using UnityEditor;

namespace Hanabi
{
    internal static class Examples
    {
        public const string Folder="Assets/HanabiLab";
        public const string Sample=Folder+"/Hibana.asset";
        public const string Cascade="Assets/HanabiDesigns/长冈金千轮.asset";
    }

    internal static class ShowExample
    {
        public const string Path="Assets/HanabiDesigns/夏夜组曲.asset";
        public static ShowScore Sample=>AssetDatabase.LoadAssetAtPath<ShowScore>(Path);
        public static ShellPreset Style(int i)=>AssetDatabase.LoadAssetAtPath<ShellPreset>(StyleBook.Path(i));
    }

    internal static class ChinaShow
    {
        public const string Path=Examples.Folder+"/花满湘江.asset";
        public static ShowScore Sample=>AssetDatabase.LoadAssetAtPath<ShowScore>(Path);
    }
}
