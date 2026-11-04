using System.Collections.Generic;
using UnityEngine;

namespace VhsInheritance
{
    // A single connected stroke keeps adjacent branches from cutting through a hovered route.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class VhsUpgradePath : UnityEngine.UI.MaskableGraphic
    {
        [SerializeField] private float lineWidth = 4.5f;
        [SerializeField] private Vector2[] points = new Vector2[0];

        public void SetPath(IReadOnlyList<Vector2> route)
        {
            var clean = new List<Vector2>();
            for (int i = 0; i < route.Count; i++)
            {
                // Avoid a one-pixel trunk producing two overlapping miters at the middle branch.
                if (clean.Count > 0 && i < route.Count - 1 && Vector2.Distance(clean[clean.Count - 1], route[i]) < lineWidth)
                    continue;
                clean.Add(route[i]);
            }
            points = clean.ToArray();
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            if (points.Length < 2) return;
            float halfWidth = lineWidth * 0.5f;
            float feather = 0.75f / Mathf.Max(canvas != null ? canvas.scaleFactor : 1, 0.01f);
            Color edge = color; edge.a = 0;
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 before = i > 0 ? (points[i] - points[i - 1]).normalized : (points[1] - points[0]).normalized;
                Vector2 after = i < points.Length - 1 ? (points[i + 1] - points[i]).normalized : before;
                Vector2 normalBefore = new Vector2(-before.y, before.x);
                Vector2 normalAfter = new Vector2(-after.y, after.x);
                Vector2 miter = (normalBefore + normalAfter).normalized;
                float length = Mathf.Min(1 / Mathf.Max(Vector2.Dot(miter, normalAfter), 0.25f), 4);
                Vector2 inner = miter * (halfWidth * length);
                Vector2 outer = miter * ((halfWidth + feather) * length);
                mesh.AddVert(points[i] - outer, edge, Vector2.zero);
                mesh.AddVert(points[i] - inner, color, Vector2.zero);
                mesh.AddVert(points[i] + inner, color, Vector2.zero);
                mesh.AddVert(points[i] + outer, edge, Vector2.zero);
                if (i == 0) continue;
                int previous = (i - 1) * 4, current = i * 4;
                for (int strip = 0; strip < 3; strip++)
                {
                    mesh.AddTriangle(previous + strip, previous + strip + 1, current + strip);
                    mesh.AddTriangle(previous + strip + 1, current + strip + 1, current + strip);
                }
            }
        }
    }
}
