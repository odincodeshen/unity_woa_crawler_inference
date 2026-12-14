using UnityEngine;
using UnityEngine.Rendering;

namespace WoARobotics
{
    // Measure in the ground plane at physics frequency. Only the drawing is decimated.
    internal sealed class CrawlerTrail
    {
        readonly LineRenderer actual, reference;
        Vector3 previous, legStart, lastVertex;
        float completedDirect;
        public float Speed { get; private set; }

        public CrawlerTrail(Transform owner)
        {
            var shader = Resources.Load<Shader>("CrawlerTrack");
            actual = MakeLine(owner, shader, "Body path", new Color(.05f,.42f,1), .19f, 0);
            reference = MakeLine(owner, shader, "Direct path", new Color(.08f,.95f,.37f), .39f, 1.35f);
        }

        static LineRenderer MakeLine(Transform parent, Shader shader, string name, Color color, float width, float dash)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.transform.rotation = Quaternion.Euler(90, 0, 0);
            line.useWorldSpace = true;
            line.alignment = LineAlignment.TransformZ;
            line.textureMode = LineTextureMode.Tile;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.widthMultiplier = width;
            line.positionCount = 0;
            line.sharedMaterial = new Material(shader) { color = color };
            line.sharedMaterial.SetFloat("_Dash", dash);
            return line;
        }

        public static float Distance(Vector3 a, Vector3 b)
        {
            var d = a - b;
            d.y = 0;
            return d.magnitude;
        }

        public void Reset(Vector3 body, Vector3 goal)
        {
            float scale = Mathf.Max(1, Distance(body, goal) / 28);
            actual.widthMultiplier = .22f * scale;
            reference.widthMultiplier = .41f * scale;
            reference.sharedMaterial.SetFloat("_Dash", 1.35f * scale);
            Speed = completedDirect = 0;
            body.y = .55f;
            previous = lastVertex = legStart = body;
            actual.positionCount = 2;
            actual.SetPosition(0, body);
            actual.SetPosition(1, body);
            reference.positionCount = 0;
            AddReference(body);
            AddReference(goal);
        }

        void AddReference(Vector3 point)
        {
            point.y = .525f;
            reference.positionCount++;
            reference.SetPosition(reference.positionCount - 1, point);
        }

        public void Advance(Vector3 goal)
        {
            completedDirect += Distance(legStart, previous);
            legStart = previous;
            AddReference(goal);
        }

        public void Sample(CrawlerEpisodeRecord record, Vector3 body, bool tick)
        {
            body.y = .55f;
            float step = Distance(previous, body);
            previous = body;
            record.travelled += step;
            if (tick) Speed = Mathf.Lerp(Speed, step / Time.fixedDeltaTime, .16f);
            if (record.travelled > .001f)
                record.efficiency = Mathf.Clamp01((completedDirect + Distance(legStart, body)) / record.travelled);
            actual.SetPosition(actual.positionCount - 1, body);
            if ((body - lastVertex).sqrMagnitude >= .15f * .15f)
            {
                lastVertex = body;
                actual.positionCount++;
                actual.SetPosition(actual.positionCount - 1, body);
            }
        }

        public void Dispose()
        {
            if (actual) Object.Destroy(actual.sharedMaterial);
            if (reference) Object.Destroy(reference.sharedMaterial);
        }
    }
}
