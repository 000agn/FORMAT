using UnityEditor;

internal static class StorePlaytestBuild
{
    [MenuItem("FORMAT/Build Castle Bravo Playtest")]
    private static void BuildWeapons()
    {
        StreetPrototype.Build("Assets/Format/Scenes/LondonLinePelham.unity", "Builds/FormatCastleBravo/Format.exe");
    }

    [MenuItem("FORMAT/Build Store Asset Playtest")]
    private static void Build()
    {
        StreetPrototype.Build("Assets/Format/Scenes/LondonLinePelham.unity", "Builds/FormatStorePlaytest/Format.exe");
    }
}
