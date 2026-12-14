using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace WoARobotics
{
    // Only installed by Verify-Crawler.ps1 -Mode route. No injected collisions.
    public sealed class CrawlerRouteChecks : MonoBehaviour
    {
        [Serializable] class Report
        {
            public string runId, architecture, result, reason;
            public CrawlerEpisodeRecord single, challenge;
            public int sdkAtStart, sdkAtFinish;
        }
        readonly Report report = new Report();
        bool finished;
        float started;

        static string Arg(string name, string fallback = "")
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-crawler-route-selftest") >= 0)
                new GameObject("Route checks").AddComponent<CrawlerRouteChecks>();
        }

        void Awake()
        {
            Application.runInBackground = true;
            started = Time.realtimeSinceStartup;
            report.runId = Arg("-run-id");
            Application.logMessageReceived += OnLog;
        }

        void OnLog(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception) Finish(false, message);
        }

        void Update()
        {
            if (Time.realtimeSinceStartup - started > 170) Finish(false, "Timed out");
        }

        IEnumerator Start()
        {
            yield return null;
            var viewer = FindAnyObjectByType<CrawlerViewer>();
            var e = viewer.Episodes;
            report.architecture = viewer.Policy.Architecture;
            viewer.StartRoute(true, 10, 180);
            bool presets = Mathf.Abs(e.Target.position.z - e.Current.origin.z + 10) < .01f;
            viewer.StartRoute(false, 40, 270);
            presets &= Mathf.Abs(e.Target.position.x - e.Current.origin.x + 40) < .01f;
            UnityEngine.Random.InitState(13013);
            viewer.StartRoute(false, 60, 90);
            report.single = e.Current;
            var offset = e.Target.position - e.Current.origin;
            if (!presets || Mathf.Abs(offset.x - 60) > .01f || Mathf.Abs(offset.z) > .01f)
            {
                Finish(false, "Incorrect preset distance or bearing");
                yield break;
            }
            Time.timeScale = 4;
            while (e.Running && !finished) yield return null;
            if (finished) yield break;
            viewer.StartRoute(true, 25, 0);
            report.challenge = e.Current;
            report.sdkAtStart = e.Agent.CompletedEpisodes;
            Time.timeScale = 4;
            while (e.Running && !finished) yield return null;
            if (finished) yield break;
            report.sdkAtFinish = e.Agent.CompletedEpisodes;
            viewer.ToggleOverview();
            yield return null;
            if (Arg("-capture") != "") Capture(Arg("-capture"));
            bool passed = Camera.main.orthographic && Valid(report.single, 1, 60) && Valid(report.challenge, 5, 25) &&
                e.Session.unexpectedResets == 0 && report.sdkAtStart == report.sdkAtFinish;
            viewer.NextEpisode();
            passed &= e.Current.goalCount == 5 && e.Current.reached == 0 && e.Current.travelled == 0 &&
                Mathf.Abs(e.Remaining - 25) < .01f && e.Agent.CompletedEpisodes == report.sdkAtFinish + 1;
            viewer.StopEpisode();
            Finish(passed, passed ? "Single goal, five contacts without a reset and clean repeat" : "Inspect route records");
        }

        static bool Valid(CrawlerEpisodeRecord r, int count, float spacing)
        {
            if (r.outcome != "SUCCESS" || r.reached != count || r.goals.Count != count ||
                r.contactTimes.Count != count || !(r.efficiency > 0 && r.efficiency <= 1) ||
                !(r.travelled > count * (spacing - 4))) return false;
            var previous = r.origin;
            float time = 0;
            for (int i = 0; i < count; i++)
            {
                if (Mathf.Abs(CrawlerTrail.Distance(previous, r.goals[i]) - spacing) > .01f ||
                    r.contactTimes[i] <= time || r.contactTimes[i] - time > 30.1f) return false;
                previous = r.goals[i];
                time = r.contactTimes[i];
            }
            return true;
        }

        static void Capture(string path)
        {
            var cam = Camera.main;
            var rt = new RenderTexture(960, 800, 24);
            var texture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            var previous = cam.targetTexture;
            var active = RenderTexture.active;
            var rect = cam.rect;
            try
            {
                cam.targetTexture = rt;
                cam.rect = new Rect(0, 0, 1, 1);
                cam.Render();
                RenderTexture.active = rt;
                texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = previous;
                cam.rect = rect;
                RenderTexture.active = active;
                rt.Release();
                Destroy(rt);
                Destroy(texture);
            }
        }

        void Finish(bool pass, string reason)
        {
            if (finished) return;
            finished = true;
            report.result = pass ? "PASS" : "FAIL";
            report.reason = reason;
            File.WriteAllText(Arg("-report", Path.Combine(Application.persistentDataPath, "routes.json")),
                JsonUtility.ToJson(report, true));
            Debug.Log("CRAWLER_ROUTE_" + report.result + " " + reason);
            Application.Quit(pass ? 0 : 1);
        }

        void OnDestroy() { Application.logMessageReceived -= OnLog; }
    }
}
