using UnityEditor;
using UnityEditor.SceneManagement;

public static class PelhamPlay
{
    [MenuItem("FORMAT/London Line/Play Pelham")]
    public static void Launch()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Format/Scenes/LondonLinePelham.unity");
        EditorApplication.EnterPlaymode();
    }
}
