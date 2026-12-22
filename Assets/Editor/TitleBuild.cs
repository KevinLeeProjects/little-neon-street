using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;
public static class TitleBuild
{
    [InitializeOnLoadMethod]
    static void ShowFirstScene(){
        if(Application.isBatchMode||SessionState.GetBool("LNS.Started",false))return;
        SessionState.SetBool("LNS.Started",true);
        EditorApplication.delayCall+=()=>{
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.IsValid()&&scene.isLoaded&&!scene.isDirty&&string.IsNullOrEmpty(scene.path)
                && UnityEngine.SceneManagement.SceneManager.sceneCount==1 && !EditorApplication.isPlayingOrWillChangePlaymode)
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");
        };
    }
    [MenuItem("Little Neon Street/Open Title Scene")]
    public static void OpenTitle(){
        if(UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");
    }
    [MenuItem("Little Neon Street/Build Windows Game")]
    public static void Windows(){
        Directory.CreateDirectory("Builds/Windows");
        var opt=new BuildPlayerOptions{
            scenes=new []{"Assets/Scenes/Title.unity"},
            target=BuildTarget.StandaloneWindows64,
            locationPathName="Builds/Windows/LittleNeonStreet.exe"
        };
        BuildReport report=BuildPipeline.BuildPlayer(opt);
        if(report.summary.result!=BuildResult.Succeeded)
            throw new System.Exception("Game build failed: "+report.summary.result);
        Debug.Log("Game built: "+report.summary.outputPath);
    }
}
