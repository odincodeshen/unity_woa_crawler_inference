using UnityEngine;
using Unity.MLAgents.Actuators;
using Unity.MLAgentsExamples;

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
        readonly BodyPart[] upper = new BodyPart[4], lower = new BodyPart[4];
        JointDriveController drives;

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

        void DrawInspector(CrawlerAgent agent)
        {
            if (!drives)
            {
                drives = agent.GetComponent<JointDriveController>();
                var parts = drives.bodyPartsDict;
                upper[0] = parts[agent.leg0Upper]; lower[0] = parts[agent.leg0Lower];
                upper[1] = parts[agent.leg1Upper]; lower[1] = parts[agent.leg1Lower];
                upper[2] = parts[agent.leg2Upper]; lower[2] = parts[agent.leg2Lower];
                upper[3] = parts[agent.leg3Upper]; lower[3] = parts[agent.leg3Lower];
            }
            Label(30, 603, 180, 24, "AI INSPECTOR", 14, Mint, TextAnchor.MiddleLeft, true);
            Label(163, 603, 246, 24, "Drive limits  /  % of maximum", 14, Soft, TextAnchor.MiddleRight);
            Label(30, 626, 60, 22, "Leg", 14, Soft);
            Label(86, 626, 93, 22, "Foot", 14, Soft);
            Label(183, 626, 100, 22, "Upper", 14, Soft);
            Label(301, 626, 100, 22, "Lower", 14, Soft);
            for (int i = 0; i < 4; ++i)
            {
                float y = 648 + 23 * i;
                bool down = lower[i].groundContact.touchingGround;
                Label(30, y, 50, 21, i.ToString(), 15, White);
                Label(86, y, 90, 21, down ? "Ground" : "Air", 15, down ? Mint : Soft);
                Drive(183, y, upper[i]);
                Drive(301, y, lower[i]);
            }
        }

        void Drive(float x, float y, BodyPart part)
        {
            float value = Mathf.Clamp01(part.currentStrength / drives.maxJointForceLimit);
            Fill(new Rect(x, y + 8, 60, 6), Button);
            Fill(new Rect(x, y + 8, 60 * value, 6), Blue);
            Label(x + 62, y, 45, 21, Mathf.RoundToInt(value * 100) + "%", 14, White, TextAnchor.MiddleRight);
        }

        float spacing = 25, bearing;
        static readonly int[] Presets = { 10, 25, 40, 60 };

        void DrawRoute(Rect r, bool locked)
        {
            Fill(r, Background);
            float x = r.x + 14, y = r.y + 6;
            Label(x, y, 104, 32, "ROUTE SETUP", 15, Mint, TextAnchor.MiddleLeft, true);
            if (viewer.ShowSetup && Press(new Rect(x + 110, y, 84, 32), "Random", !locked))
            {
                viewer.Episodes.StartRandom();
                viewer.ResetView();
                viewer.ShowSetup = false;
            }
            if (Press(new Rect(x + 200, y, 100, 32), viewer.ShowSetup ? "Hide" : "Edit route"))
                viewer.ShowSetup = !viewer.ShowSetup;
            if (!viewer.ShowSetup) return;
            Label(x, y + 37, 300, 24, $"Distance per leg     {spacing:F0} units", 16, White);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !locked;
            spacing = Mathf.Round(GUI.HorizontalSlider(new Rect(x, y + 65, 300, 18), spacing, 10, 60));
            GUI.enabled = enabled;
            for (int i = 0; i < Presets.Length; i++)
                if (Press(new Rect(x + i * 76, y + 86, 72, 28), Presets[i].ToString(), !locked, spacing == Presets[i]))
                    spacing = Presets[i];
            Label(x, y + 119, 300, 24, $"Bearing   {bearing:F0}°     (0° +Z, 90° +X)", 16, White);
            GUI.enabled = enabled && !locked;
            bearing = Mathf.Round(GUI.HorizontalSlider(new Rect(x, y + 147, 300, 18), bearing, 0, 359));
            GUI.enabled = enabled;
            if (Press(new Rect(x, y + 175, 144, 40), "Start single", !locked))
                viewer.StartRoute(false, spacing, bearing);
            if (Press(new Rect(x + 152, y + 175, 148, 40), "Start 5 targets", !locked, true))
                viewer.StartRoute(true, spacing, bearing);
        }

        public void Draw(float height, Rect camera, Rect route)
        {
            var e = viewer.Episodes;
            Fill(new Rect(0, 0, 440, height), Background);
            Label(20, 9, 100, 39, "Crawler", 24, White, TextAnchor.MiddleLeft, true);
            Label(120, 14, 140, 32, "Windows on Arm", 15, Soft);
            if (Press(new Rect(264, 12, 156, 36), viewer.InspectorVisible ? "Walking check (I)" : "AI Inspector (I)", !viewer.IsChecking))
                viewer.ToggleInspector();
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
            var check = CrawlerVerification.Active;
            bool measured = locked || (check && check.Report.episodeNumber == e.Current.number);
            var run = e.Current;
            Label(20, 337, 195, 27, $"To goal   {e.Remaining:F1} units", 16, White);
            Label(211, 337, 209, 27, $"Path   {run.travelled:F1} units", 16, Blue, TextAnchor.MiddleRight);
            Label(20, 364, 195, 27, $"Speed   {e.Speed:F1} units/s", 16, White);
            Label(211, 364, 209, 27, $"Efficiency   {run.efficiency:P0}", 16, White, TextAnchor.MiddleRight);
            Label(20, 393, 157, 28, $"Reached   {run.reached} / {run.goalCount}", 17, Mint, TextAnchor.MiddleLeft, true);
            Label(177, 393, 243, 28, $"Leg  {e.LegElapsed:F1}/{(measured ? 20 : 30)} s    Total  {e.Elapsed:F1} s", 15, Soft, TextAnchor.MiddleRight);
            if (Press(new Rect(20, 433, 195, 39), paused ? "Resume (P)" : "Pause (P)", e.Running && !locked)) viewer.TogglePause();
            if (Press(new Rect(225, 433, 195, 39), "Stop episode", e.Running && !locked)) viewer.StopEpisode();
            if (Press(new Rect(20, 481, 400, 43), run.spacing > 0 ? "Repeat route (N)" : "Next episode (N)", !e.Running && !locked, true)) viewer.NextEpisode();
            string hint = !e.Running ? run.reason : run.goalCount == 5
                ? "Touch five green cubes in sequence. Each leg has 30 seconds."
                : "Reach the green cube. Only lower legs may touch the floor.";
            Label(20, 525, 400, 43, hint, 15, Soft);
            Label(20, 567, 400, 26, $"Wins  {e.Session.successes}     Failures / timeouts  {e.Session.failures}     Resets  {e.Session.explicitResets}", 14, Soft);
            Fill(new Rect(16, 598, 408, 150), Card);
            if (viewer.InspectorVisible && !locked) DrawInspector(e.Agent);
            else
            {
            string result = !check ? "READY" : locked ? "CHECKING" : check.Report.result;
            Label(33, 601, 245, 26, "WALKING CHECK", 14, Soft, TextAnchor.MiddleLeft, true);
            Label(264, 601, 140, 26, result, 15, result == "FAIL" ? Amber : Mint, TextAnchor.MiddleRight, true);
            string summary = !check ? "Start a separate episode to check stable walking. Reaching the goal is optional."
                : locked ? $"Measuring motion and posture for up to 20 s.\n{check.Report.simulatedSeconds:F1} simulated seconds elapsed."
                : result == "PASS" ? $"Episode {check.Report.episodeNumber} passed the walking check. Goal outcome: {check.Report.episodeOutcome}."
                : $"Episode {check.Report.episodeNumber} failed. Check the report for details.";
            Label(33, 626, 374, 60, summary, 16, White);
            if (Press(new Rect(33, 690, 374, 42), "Validate episode (up to 20 s)", !locked)) viewer.RunCheck();
            }
            Fill(new Rect(21, 771, 27, 3), Blue);
            Label(55, 754, 98, 36, "Actual path", 15, Blue);
            for (int i = 0; i < 3; i++) Fill(new Rect(158 + i * 10, 771, 6, 3), Mint);
            Label(193, 754, 120, 36, "Direct path", 15, Mint);
            Label(320, 754, 100, 36, "Esc to quit", 15, Soft, TextAnchor.MiddleRight);
            DrawRoute(route, locked);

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
            if (Press(new Rect(x, y + 77, 144, 29), viewer.Overview ? "Follow (M)" : "Overview (M)"))
                viewer.ToggleOverview();
            Label(x + 152, y + 77, 224, 29, "Right-drag to orbit / Scroll", 15, Soft, TextAnchor.MiddleRight);
        }
    }
}
