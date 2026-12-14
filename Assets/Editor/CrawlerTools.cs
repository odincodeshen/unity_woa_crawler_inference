using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using WoARobotics;

public static class CrawlerTools
{
    public const string ScenePath = "Assets/CrawlerDemo/CrawlerTutorial.unity";
    const string Output = "Build-Crawler-ARM64";
    const string Notices = "ThirdParty/UnityMLAgents/";

    [MenuItem("Tools/Crawler/Open Crawler")]
    public static void Open()
    {
        if (!ReadyToSwitch()) return;
        EditorSceneManager.OpenScene(ScenePath);
        CheckScene();
    }

    static bool ReadyToSwitch()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop Play Mode first.");
            return false;
        }
        if (!File.Exists(ScenePath)) throw new FileNotFoundException(ScenePath);
        return Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
    }

    static void CheckScene()
    {
        var viewer = UnityEngine.Object.FindAnyObjectByType<CrawlerViewer>();
        if (!viewer || !viewer.Episodes || !Camera.main)
            throw new BuildFailedException("Missing tutorial viewer, episode controller or camera.");
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject) > 0)
                throw new BuildFailedException("Missing script on " + tr.name);
    }

    [MenuItem("Tools/Crawler/Build ARM64")]
    public static void Build()
    {
        if (!ReadyToSwitch()) return;
        EditorSceneManager.OpenScene(ScenePath);
        CheckScene();
        UnityEditor.WindowsStandalone.UserBuildSettings.architecture = OSArchitecture.ARM64;
        Directory.CreateDirectory(Output);
        var result = BuildPipeline.BuildPlayer(new[] {ScenePath}, Output + "/CrawlerTutorial.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (result.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Crawler ARM64 build failed.");

        File.Copy("LICENSE", Output + "/LICENSE", true);
        File.Copy("THIRD_PARTY_NOTICES.md", Output + "/THIRD_PARTY_NOTICES.md", true);
        foreach (string name in new[] {"LICENSE.md", "Apache-2.0.txt", "UPSTREAM_THIRD_PARTY_NOTICES.md", "SOURCE.md"})
            File.Copy(Notices + name, Output + "/Unity-ML-Agents-" + name, true);
        Debug.Log("CRAWLER_ARM64_BUILD_COMPLETE " + result.summary.outputPath);
    }
}
