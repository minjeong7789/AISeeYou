#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
internal static class PlayFromIntro
{
    private const string IntroScenePath = "Assets/Scenes/Intro.unity";

    static PlayFromIntro()
    {
        EditorApplication.delayCall += SetIntroAsPlayModeStartScene;
    }

    private static void SetIntroAsPlayModeStartScene()
    {
        SceneAsset intro = AssetDatabase.LoadAssetAtPath<SceneAsset>(IntroScenePath);
        if (intro != null && EditorSceneManager.playModeStartScene != intro)
            EditorSceneManager.playModeStartScene = intro;
    }
}
#endif
