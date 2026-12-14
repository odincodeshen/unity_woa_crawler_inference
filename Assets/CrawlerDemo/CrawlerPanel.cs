using UnityEngine;
using Unity.MLAgents.Actuators;

namespace WoARobotics
{
    // IMGUI draws in 440 x 800 logical units, scaled by the viewer to fit the window.
    internal sealed class CrawlerPanel
    {
        static Color RGB(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        static readonly Color Background = RGB(0x101923), Card = RGB(0x1B2938), Button = RGB(0x2A3E51);
        static readonly Color White = RGB(0xF3F7FC), Soft = RGB(0xB2C5D6), Mint = RGB(0x65E4BD);
        static readonly Color Blue = RGB(0x7BC9FF), Amber = RGB(0xFFBF79), Inactive = RGB(0x738697);
        readonly GUIStyle text;
        readonly CrawlerViewer viewer;

        public CrawlerPanel(CrawlerViewer viewer)
        {
            this.viewer = viewer;
            text = new GUIStyle(GUI.skin.label) {
                padding = new RectOffset(), margin = new RectOffset(), wordWrap = true,
                clipping = TextClipping.Clip, font = Font.CreateDynamicFontFromOSFont("Segoe UI", 16)
            };
        }

        static void Fill(Rect area, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        void Label(float x, float y, float width, float height, string value, int size,
                   Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
        {
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.normal.textColor = color;
            text.alignment = anchor;
            GUI.Label(new Rect(x, y, width, height), value, text);
        }

        bool Press(Rect rect, string title, bool enabled = true, bool primary = false)
        {
            bool hover = enabled && rect.Contains(Event.current.mousePosition);
            Color bg = !enabled ? Card : primary ? Mint : Button;
            Fill(rect, hover ? Color.Lerp(bg, Color.white, .13f) : bg);
            Label(rect.x, rect.y, rect.width, rect.height, title, 16,
                !enabled ? Inactive : primary ? Background : White, TextAnchor.MiddleCenter, true);
            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            GUI.enabled = previous;
            return clicked;
        }

        void Count(int x, int value, string caption)
        {
            Label(x, 153, 124, 33, value.ToString(), 24, White, TextAnchor.MiddleCenter, true);
            Label(x, 184, 124, 22, caption, 14, Soft, TextAnchor.MiddleCenter);
        }

        void PlotActions(ActionSegment<float> actions)
        {
            Label(34, 212, 216, 22, "Rotation targets", 14, Mint);
            Label(260, 212, 145, 22, "Drive strengths", 14, Blue);
            if (Event.current.type != EventType.Repaint) return;
            for (int i = 0; i < actions.Length; i++)
            {
                float x = 35 + i * 18 + (i >= 12 ? 10 : 0);
                Fill(new Rect(x, 235, 13, 42), Button);
                float v = Mathf.Clamp(actions[i], -1, 1) * 21;
                Fill(new Rect(x, 256 - Mathf.Max(0, v), 13, Mathf.Abs(v)), i < 12 ? Mint : Blue);
                Fill(new Rect(x, 256, 13, 1), Soft);
            }
        }

        public void Draw(float height, Rect camera)
        {
            var e = viewer.Episodes;
            Fill(new Rect(0, 0, 440, height), Background);
            Label(20, 9, 305, 39, "Crawler", 28, White, TextAnchor.MiddleLeft, true);
            Label(190, 14, 230, 32, "Windows on Arm", 16, Soft, TextAnchor.MiddleRight);
            if (!e.Ready || viewer.Policy == null)
            {
                Label(22, 80, 396, 60, "Loading the pretrained policy...", 18, Soft);
                return;
            }

            var info = viewer.Policy;
            Fill(new Rect(16, 60, 408, 232), Card);
            Label(34, 70, 225, 25, "PRETRAINED POLICY", 14, Mint, TextAnchor.MiddleLeft, true);
            Label(235, 70, 170, 25, "Inference only", 14, Soft, TextAnchor.MiddleRight);
            Label(34, 97, 232, 28, info.Model == "Crawler" ? "Crawler.onnx" : info.Model, 20, White, TextAnchor.MiddleLeft, true);
            Label(240, 97, 165, 28, info.Architecture, 18, White, TextAnchor.MiddleRight);
            Label(34, 123, 360, 24, "Inference backend   " + info.Backend, 16, Soft);
            Count(28, info.Observations, "Observations");
            Count(158, info.Actions, "Actions");
            Count(288, info.Joints, "Joints");
            var actions = e.Agent.GetStoredActionBuffers().ContinuousActions;
            if (actions.Length == 20) PlotActions(actions);
            else Label(34, 214, 370, 58, "Waiting for policy actions...", 15, Soft);

            bool locked = viewer.IsChecking;
            bool paused = e.Running && Time.timeScale == 0;
            string state = !e.Running ? e.Current.outcome : locked ? "VALIDATING" : paused ? "PAUSED" : "RUNNING";
            Color accent = state == "FAILED" || state == "TIMEOUT" ? Amber : Mint;
            Label(20, 303, 210, 35, "Episode " + e.Current.number, 22, White, TextAnchor.MiddleLeft, true);
            Label(226, 303, 194, 35, state, 17, accent, TextAnchor.MiddleRight, true);
            float distance = Vector3.Distance(e.Agent.body.position, e.Target.position);
            Label(20, 340, 216, 29, $"Goal distance   {distance:F1} units", 16, White);
            var check = CrawlerVerification.Active;
            bool measured = locked || (check && check.Report.episodeNumber == e.Current.number);
            Label(221, 340, 199, 29, $"Time   {e.Elapsed:F1} / {(measured ? 20 : 30)} s", 16, White, TextAnchor.MiddleRight);
            string hint = e.Running ? "Reach the green cube. Only lower legs may touch the floor." : e.Current.reason;
            Label(20, 370, 400, 57, hint, 16, Soft);
            if (Press(new Rect(20, 433, 195, 39), paused ? "Resume (P)" : "Pause (P)", e.Running && !locked)) viewer.TogglePause();
            if (Press(new Rect(225, 433, 195, 39), "Stop episode", e.Running && !locked)) viewer.StopEpisode();
            if (Press(new Rect(20, 481, 400, 43), "Next episode (N)", !e.Running && !locked, true)) viewer.NextEpisode();
            Label(20, 531, 400, 40, $"Goals  {e.Session.successes}      Failures / timeouts  {e.Session.failures}      Resets  {e.Session.explicitResets}", 15, Soft);
            Fill(new Rect(16, 580, 408, 168), Card);
            string result = !check ? "READY" : locked ? "CHECKING" : check.Report.result;
            Label(33, 590, 245, 26, "WALKING CHECK", 14, Soft, TextAnchor.MiddleLeft, true);
            Label(264, 590, 140, 26, result, 15, result == "FAIL" ? Amber : Mint, TextAnchor.MiddleRight, true);
            string summary = !check ? "Start a separate episode to check stable walking. Reaching the goal is optional."
                : locked ? $"Measuring motion and posture for up to 20 s.\n{check.Report.simulatedSeconds:F1} simulated seconds elapsed."
                : result == "PASS" ? $"Episode {check.Report.episodeNumber} passed the walking check. Goal outcome: {check.Report.episodeOutcome}."
                : $"Episode {check.Report.episodeNumber} failed. Check the report for details.";
            Label(33, 616, 374, 66, summary, 16, White);
            if (Press(new Rect(33, 690, 374, 42), "Validate episode (up to 20 s)", !locked)) viewer.RunCheck();
            Label(21, 754, 399, 36, "Next episode reuses the same policy.   Esc to quit", 15, Soft);

            DrawCamera(camera);
        }

        void DrawCamera(Rect r)
        {
            Fill(r, new Color(.06f, .1f, .14f, .94f));
            float x = r.x + 12, y = r.y + 12;
            if (Press(new Rect(x, y, 89, 32), "Left")) viewer.Orbit(-30, 0);
            if (Press(new Rect(x + 96, y, 88, 32), "Right")) viewer.Orbit(30, 0);
            if (Press(new Rect(x + 192, y, 88, 32), "Higher")) viewer.Orbit(0, 10);
            if (Press(new Rect(x + 288, y, 88, 32), "Lower")) viewer.Orbit(0, -10);
            if (Press(new Rect(x, y + 39, 120, 32), "Zoom +")) viewer.Zoom(-2);
            if (Press(new Rect(x + 128, y + 39, 120, 32), "Zoom -")) viewer.Zoom(2);
            if (Press(new Rect(x + 256, y + 39, 120, 32), "Reset view (V)")) viewer.ResetView();
            Label(x, y + 74, 376, 27, "Right-drag to orbit    /    Scroll to zoom", 15, Soft, TextAnchor.MiddleCenter);
        }
    }
}
