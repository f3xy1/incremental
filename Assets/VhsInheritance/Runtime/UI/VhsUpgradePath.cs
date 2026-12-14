using System.Collections.Generic;
using UnityEngine;

namespace VhsInheritance
{
    // A single connected stroke keeps adjacent branches from cutting through a hovered route.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class VhsUpgradePath : UnityEngine.UI.MaskableGraphic
    {
        [SerializeField] private float lineWidth = 5.5f;
        [SerializeField] private Vector2[] route = new Vector2[0];

        public void SetPath(IReadOnlyList<Vector2> path, float width = 5.5f)
        {
            lineWidth = width;
            route = new Vector2[path.Count];
            for (int index = 0; index < path.Count; index++) route[index] = path[index];
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            if (route.Length < 2) return;
            var points = new List<Vector2> { route[0] };
            var random = new System.Random(route[0].GetHashCode());
            for (int segment = 1; segment < route.Length; segment++)
            {
                Vector2 start = route[segment - 1];
                Vector2 delta = route[segment] - start;
                int steps = Mathf.CeilToInt(delta.magnitude / 1.5f);
                Vector2 normal = new Vector2(-delta.y, delta.x).normalized;
                for (int step = 1; step < steps; step++)
                {
                    float jitter = (float)random.NextDouble() * 1.4f - 0.7f;
                    points.Add(start + delta * ((float)step / steps) + normal * jitter);
                }
                if (steps > 0) points.Add(route[segment]);
            }
            float feather = 0.6f / Mathf.Max(canvas != null ? canvas.scaleFactor : 1, 0.01f);
            Color edge = color; edge.a = 0;
            for (int index = 0; index < points.Count; index++)
            {
                Vector2 before = index > 0 ? (points[index] - points[index - 1]).normalized : (points[1] - points[0]).normalized;
                Vector2 after = index < points.Count - 1 ? (points[index + 1] - points[index]).normalized : before;
                Vector2 normalBefore = new Vector2(-before.y, before.x);
                Vector2 normalAfter = new Vector2(-after.y, after.x);
                Vector2 miter = (normalBefore + normalAfter).normalized;
                float length = Mathf.Min(1 / Mathf.Max(Vector2.Dot(miter, normalAfter), 0.25f), 4);
                float halfWidth = lineWidth * 0.5f + (float)random.NextDouble() * 0.65f - 0.325f;
                Vector2 inner = miter * (halfWidth * length);
                Vector2 outer = miter * ((halfWidth + feather) * length);
                mesh.AddVert(points[index] - outer, edge, Vector2.zero);
                mesh.AddVert(points[index] - inner, color, Vector2.zero);
                mesh.AddVert(points[index] + inner, color, Vector2.zero);
                mesh.AddVert(points[index] + outer, edge, Vector2.zero);
                if (index == 0) continue;
                int previous = (index - 1) * 4, current = index * 4;
                for (int strip = 0; strip < 3; strip++)
                {
                    mesh.AddTriangle(previous + strip, previous + strip + 1, current + strip);
                    mesh.AddTriangle(previous + strip + 1, current + strip + 1, current + strip);
                }
            }
        }
    }
}
