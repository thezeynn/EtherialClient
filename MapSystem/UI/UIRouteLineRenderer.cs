using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.MapSystem.UI
{
    public class UIRouteLineRenderer : MaskableGraphic
    {
        private readonly List<Vector2> _normPoints = new List<Vector2>();
        private readonly List<Vector2> _localPoints = new List<Vector2>();

        private float _thickness = 5.2f;
        private Color _coreColor = new Color(0.78f, 0.32f, 1.00f, 0.96f);

        public void SetStyle(float thickness, float outlineWidth = 0f)
        {
            if (Mathf.Abs(_thickness - thickness) < 0.05f) return;
            _thickness = thickness;
            SetVerticesDirty();
        }

        public void SetPoints(List<Vector2> normalizedPoints)
        {
            _normPoints.Clear();
            if (normalizedPoints != null && normalizedPoints.Count >= 2)
                _normPoints.AddRange(normalizedPoints);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_normPoints.Count < 2) return;

            Rect r = GetPixelAdjustedRect();
            if (r.width <= 1f || r.height <= 1f) return;

            _localPoints.Clear();
            for (int i = 0; i < _normPoints.Count; i++)
            {
                Vector2 np = _normPoints[i];
                Vector2 lp = new Vector2(r.xMin + np.x * r.width, r.yMin + np.y * r.height);
                if (_localPoints.Count == 0 || (_localPoints[_localPoints.Count - 1] - lp).sqrMagnitude >= 0.64f)
                    _localPoints.Add(lp);
            }

            if (_localPoints.Count < 2) return;

            DrawPolylinePass(vh, _thickness * 0.5f, _coreColor);
        }

        private void DrawPolylinePass(VertexHelper vh, float halfW, Color32 col)
        {
            if (halfW <= 0.1f) return;

            int ptCount = _localPoints.Count;
            for (int i = 0; i < ptCount - 1; i++)
            {
                Vector2 a = _localPoints[i];
                Vector2 b = _localPoints[i + 1];
                Vector2 diff = b - a;
                float len = diff.magnitude;
                if (len < 0.01f) continue;

                Vector2 dir = diff / len;
                Vector2 perp = new Vector2(-dir.y, dir.x) * halfW;

                int baseIdx = vh.currentVertCount;
                vh.AddVert(a - perp, col, Vector2.zero);
                vh.AddVert(a + perp, col, Vector2.zero);
                vh.AddVert(b + perp, col, Vector2.zero);
                vh.AddVert(b - perp, col, Vector2.zero);

                vh.AddTriangle(baseIdx, baseIdx + 1, baseIdx + 2);
                vh.AddTriangle(baseIdx, baseIdx + 2, baseIdx + 3);

                AddRoundCap(vh, a, halfW, col);
            }

            AddRoundCap(vh, _localPoints[ptCount - 1], halfW, col);
        }

        private static void AddRoundCap(VertexHelper vh, Vector2 center, float radius, Color32 col)
        {
            const int sides = 6;
            int centerIdx = vh.currentVertCount;
            vh.AddVert(center, col, Vector2.zero);

            float step = Mathf.PI * 2f / sides;
            for (int i = 0; i < sides; i++)
            {
                float ang = i * step;
                vh.AddVert(center + new Vector2(Mathf.Cos(ang) * radius, Mathf.Sin(ang) * radius), col, Vector2.zero);
            }

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                vh.AddTriangle(centerIdx, centerIdx + 1 + next, centerIdx + 1 + i);
            }
        }
    }
}