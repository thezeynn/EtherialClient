using UnityEngine;
using UnityEngine.UI;

namespace AtelierClothingClient.RPSystem.HUD
{
    public class UIArcGaugeGraphic : MaskableGraphic
    {
        private float _fillAmount = 1f;
        private bool _enableGlow = true;

        public float FillAmount
        {
            get { return _fillAmount; }
            set
            {
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Abs(_fillAmount - clamped) > 0.002f)
                {
                    _fillAmount = clamped;
                    SetVerticesDirty();
                }
            }
        }

        public void Configure(Color c, float initialFill, bool enableGlow)
        {
            color = c;
            _fillAmount = Mathf.Clamp01(initialFill);
            _enableGlow = enableGlow;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_fillAmount <= 0.002f) return;

            Rect r = GetPixelAdjustedRect();
            float half = Mathf.Min(r.width, r.height) * 0.5f;
            if (half <= 2f) return;

            Vector2 center = r.center;
            float ringRad = half * 0.60f;
            float halfThick = Mathf.Max(1.5f, half * 0.078f);

            const float startDeg = -120f;
            float endDeg = -120f + 240f * _fillAmount;
            int segs = Mathf.Max(4, Mathf.CeilToInt(48 * _fillAmount));

            Color baseCol = color;

            if (_enableGlow)
            {
                float glowFade = Mathf.Clamp01(_fillAmount / 0.10f) * 0.20f;
                Color glowInner = new Color(baseCol.r, baseCol.g, baseCol.b, baseCol.a * glowFade);
                Color glowOuter = new Color(baseCol.r, baseCol.g, baseCol.b, 0f);
                DrawArcBand(vh, center, ringRad, halfThick, halfThick * 2.5f, startDeg, endDeg, segs, glowInner, glowOuter, false);
            }

            Color32 solidCol = baseCol;
            DrawArcBand(vh, center, ringRad, 0f, halfThick, startDeg, endDeg, segs, solidCol, solidCol, true);

            Color edgeZero = new Color(baseCol.r, baseCol.g, baseCol.b, 0f);
            float aaFeather = 1.25f;
            DrawArcBand(vh, center, ringRad + halfThick, 0f, aaFeather, startDeg, endDeg, segs, solidCol, edgeZero, false);
            DrawArcBand(vh, center, ringRad - halfThick, 0f, -aaFeather, startDeg, endDeg, segs, solidCol, edgeZero, false);
        }

        private static void DrawArcBand(
            VertexHelper vh,
            Vector2 center,
            float baseRadius,
            float offsetA,
            float offsetB,
            float startDeg,
            float endDeg,
            int segs,
            Color32 colA,
            Color32 colB,
            bool roundCaps)
        {
            float radA = offsetA == 0f && offsetB < 0f ? baseRadius + offsetB : baseRadius - (offsetB - offsetA);
            float radB = baseRadius + offsetB;

            if (colA.Equals(colB) && offsetA == 0f)
            {
                radA = baseRadius - offsetB;
                radB = baseRadius + offsetB;
            }
            else if (offsetB < 0f)
            {
                radA = baseRadius + offsetB;
                radB = baseRadius;
                Color32 tmp = colA;
                colA = colB;
                colB = tmp;
            }
            else
            {
                radA = baseRadius + offsetA;
                radB = baseRadius + offsetB;
            }

            int startVert = vh.currentVertCount;
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float rad = Mathf.Lerp(startDeg, endDeg, t) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));

                vh.AddVert(center + dir * radA, colA, Vector2.zero);
                vh.AddVert(center + dir * radB, colB, Vector2.zero);
            }

            for (int i = 0; i < segs; i++)
            {
                int v0 = startVert + i * 2;
                int v1 = v0 + 1;
                int v2 = v0 + 2;
                int v3 = v0 + 3;
                vh.AddTriangle(v0, v1, v3);
                vh.AddTriangle(v0, v3, v2);
            }

            if (roundCaps)
            {
                float capRadius = Mathf.Abs(radB - radA) * 0.5f;
                float midRad = (radA + radB) * 0.5f;
                float a0 = startDeg * Mathf.Deg2Rad;
                float a1 = endDeg * Mathf.Deg2Rad;
                AddHalfCap(vh, center + new Vector2(Mathf.Sin(a0), Mathf.Cos(a0)) * midRad, new Vector2(-Mathf.Cos(a0), Mathf.Sin(a0)), capRadius, colA);
                AddHalfCap(vh, center + new Vector2(Mathf.Sin(a1), Mathf.Cos(a1)) * midRad, new Vector2(Mathf.Cos(a1), -Mathf.Sin(a1)), capRadius, colA);
            }
        }

        private static void AddHalfCap(VertexHelper vh, Vector2 capCenter, Vector2 outwardDir, float radius, Color32 col)
        {
            const int steps = 5;
            int cIdx = vh.currentVertCount;
            vh.AddVert(capCenter, col, Vector2.zero);

            float baseAngle = Mathf.Atan2(outwardDir.y, outwardDir.x);
            for (int i = 0; i <= steps; i++)
            {
                float a = baseAngle - Mathf.PI * 0.5f + (i / (float)steps) * Mathf.PI;
                vh.AddVert(capCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, col, Vector2.zero);
            }

            for (int i = 0; i < steps; i++)
                vh.AddTriangle(cIdx, cIdx + 1 + i, cIdx + 2 + i);
        }
    }
}