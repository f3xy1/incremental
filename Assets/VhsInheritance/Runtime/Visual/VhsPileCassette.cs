using UnityEngine;

namespace VhsInheritance
{
    // One persistent scene object per cassette, identified by the saved cassette id.
    public sealed class VhsPileCassette : MonoBehaviour
    {
        [SerializeField] private CassetteData cassette;
        [SerializeField] private int stackIndex;
        private SpriteRenderer cover;
        private Vector2[] hitVertices;
        private ushort[] hitTriangles;
        private Vector3 from;
        private Vector3 target;
        private float elapsed;
        private float duration;
        private bool dropping;

        public string CassetteId => cassette.id;
        public int StackIndex => stackIndex;

        public bool ContainsPoint(Vector2 worldPoint)
        {
            if (cover == null || !gameObject.activeInHierarchy) return false;
            Vector2 point = transform.InverseTransformPoint(worldPoint);
            if (!cover.sprite.bounds.Contains(new Vector3(point.x, point.y, 0))) return false;
            // Use the imported sprite mesh, including its rounded outline, instead of
            // a bounding box that would select a hidden cover at transparent corners.
            for (int i = 0; i < hitTriangles.Length; i += 3)
            {
                Vector2 a = hitVertices[hitTriangles[i]], b = hitVertices[hitTriangles[i + 1]], c = hitVertices[hitTriangles[i + 2]];
                float ab = Cross(b - a, point - a), bc = Cross(c - b, point - b), ca = Cross(a - c, point - c);
                if ((ab >= 0 && bc >= 0 && ca >= 0) || (ab <= 0 && bc <= 0 && ca <= 0)) return true;
            }
            return false;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        public void SetHighlighted(bool highlighted)
        {
            if (cover != null) cover.color = highlighted ? new Color(1f, 0.78f, 0.52f) : Color.white;
        }

        public void Initialize(CassetteData data, Vector3 source, Vector3 destination, int index, bool animate)
        {
            cassette = data;
            name = "Cassette " + data.genre + " " + data.id.Substring(0, Mathf.Min(6, data.id.Length));
            cover = gameObject.AddComponent<SpriteRenderer>();
            cover.sprite = VhsSpriteFactory.Cassette(data.genre, data.isForeign);
            hitVertices = cover.sprite.vertices;
            hitTriangles = cover.sprite.triangles;
            var collider = gameObject.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(1.92f, 1.05f);
            collider.isTrigger = true;
            var shadow = new GameObject("Contact Shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(transform, false);
            shadow.transform.localPosition = new Vector3(0.08f, -0.23f, 0);
            shadow.sprite = VhsSpriteFactory.Shadow();
            transform.localPosition = animate ? source : destination;
            dropping = animate;
            SetTarget(destination, index);
            duration = animate ? 0.6f : 0;
        }

        public void SetTarget(Vector3 destination, int index)
        {
            stackIndex = index;
            from = transform.localPosition;
            target = destination;
            elapsed = 0;
            if (!dropping) duration = 0.24f;
            cover.sortingOrder = index * 2 + 1;
            transform.GetChild(0).GetComponent<SpriteRenderer>().sortingOrder = index * 2;
        }

        private void Update()
        {
            if (duration <= 0) { transform.localPosition = target; return; }
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.localPosition = Vector3.Lerp(from, target, Mathf.SmoothStep(0, 1, t));
            if (dropping) transform.localPosition += Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.7f);
            if (t >= 1) { dropping = false; duration = 0; }
        }
    }
}
