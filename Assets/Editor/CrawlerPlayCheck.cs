using System;
using UnityEditor;
using UnityEngine;
using WoARobotics;

// Batch-mode smoke test. Invoke with -executeMethod CrawlerPlayCheck.Run (without -quit).
public static class CrawlerPlayCheck
{
    const string Key = "Crawler.PlayCheck";
    const string Menu = "Tools/Crawler/Open Crawler";

    static double readyAt;
    public static void Run()
    {
        if (!Application.isBatchMode || !EditorApplication.ExecuteMenuItem(Menu))
            throw new InvalidOperationException("Cannot open Crawler in Editor batch mode.");
        SessionState.SetInt(Key, -1);
        SessionState.SetFloat(Key + ".start", (float)EditorApplication.timeSinceStartup);
        Resume();
    }

    [InitializeOnLoadMethod]
    static void Resume()
    {
        if (SessionState.GetInt(Key, 0) == 0) return;
        readyAt = EditorApplication.timeSinceStartup + 3;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        int step = SessionState.GetInt(Key, 0);
        double now = EditorApplication.timeSinceStartup;
        if (now - SessionState.GetFloat(Key + ".start", 0) > 160)
        {
            Debug.LogError("Editor play check timed out in phase " + step);
            EditorApplication.Exit(1);
            return;
        }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            readyAt = now + 3;
            return;
        }
        if (step < 0)
        {
            // Let package initialization, indexing and any domain reloads finish first.
            if (now < readyAt) return;
            SessionState.SetInt(Key, 1);
            EditorApplication.EnterPlaymode();
            return;
        }
        if (step >= 3)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.EraseInt(Key);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(step == 3 ? 0 : 1);
            return;
        }
        if (!EditorApplication.isPlaying || now < readyAt) return;

        var viewer = UnityEngine.Object.FindAnyObjectByType<CrawlerViewer>();
        if (!viewer || !viewer.Episodes || !viewer.Episodes.Ready || viewer.Policy == null) return;
        if (step == 1)
        {
            var info = viewer.Policy;
            Debug.Log($"CRAWLER_EDITOR_PLAY model={info.Model} backend={info.Backend} arch={info.Architecture}");
            viewer.RunCheck();
            SessionState.SetInt(Key, 2);
            return;
        }
        var check = CrawlerVerification.Active;
        if (!check || check.IsRunning) return;
        bool pass = check.Report.result == "PASS" && check.Report.inferenceObserved;
        Debug.Log("CRAWLER_EDITOR_" + (pass ? "PASS" : "FAIL") + " report=" + check.ReportPath);
        SessionState.SetInt(Key, pass ? 3 : 4);
        EditorApplication.ExitPlaymode();
    }
}
