using System;
using System.Collections.Generic;
using AtelierClothingClient.MapSystem.Core;
using UnityEngine;

namespace AtelierClothingClient.MapSystem.UI
{
    public class MapTextureFactory
    {
        public Sprite RoundedFill { get; private set; }
        public Sprite RoundedBorder { get; private set; }
        public Sprite Circle { get; private set; }
        public Sprite NavArrow { get; private set; }
        public Sprite GpsPin { get; private set; }
        public Sprite PersonalCar { get; private set; }
        public Sprite MiniMask { get; private set; }
        public Sprite MiniRim { get; private set; }
        public Sprite TurnStraight { get; private set; }
        public Sprite TurnRight { get; private set; }
        public Sprite TurnUTurn { get; private set; }

        private Sprite _fallbackMapSprite;
        private readonly Dictionary<string, Sprite> _gtaIcons = new Dictionary<string, Sprite>();
        private readonly List<UnityEngine.Object> _allocated = new List<UnityEngine.Object>();

        public void EnsureBuilt()
        {
            if (RoundedFill != null) return;

            RoundedFill = CreateSprite(CreateRoundedBoxTexture(64, 14, false), new Vector4(16, 16, 16, 16));
            RoundedBorder = CreateSprite(CreateRoundedBoxTexture(64, 14, true), new Vector4(16, 16, 16, 16));
            Circle = CreateSprite(CreateCircleTexture(64), Vector4.zero);
            NavArrow = CreateSprite(CreateNavArrowTexture(64), Vector4.zero);
            GpsPin = CreateSprite(CreateTaggedMarkerTexture(new Color(0.72f, 0.34f, 1.0f, 1f), "GPS"), Vector4.zero);
            PersonalCar = CreateSprite(CreateSymbolIconTexture("galeri", new Color(1.00f, 0.78f, 0.16f, 1f)), Vector4.zero);
            MiniMask = CreateSprite(CreateMinimapMaskTexture(520, 372, 28f), Vector4.zero);
            MiniRim = CreateSprite(CreateMinimapRimTexture(520, 372, 28f), Vector4.zero);
            TurnStraight = CreateSprite(CreateSupersampledShapeTexture(64, IsInsideStraightArrow), Vector4.zero);
            TurnRight = CreateSprite(CreateSupersampledShapeTexture(64, IsInsideRightTurnArrow), Vector4.zero);
            TurnUTurn = CreateSprite(CreateSupersampledShapeTexture(64, IsInsideUTurnArrow), Vector4.zero);

            for (int i = 0; i < MapIconHelper.ValidIconKeys.Length; i++)
            {
                string key = MapIconHelper.ValidIconKeys[i];
                _gtaIcons[key] = CreateSprite(CreateSymbolIconTexture(key, Color.white), Vector4.zero);
            }
        }

        public Sprite GetIconSprite(string key)
        {
            EnsureBuilt();
            if (_gtaIcons.TryGetValue(key ?? "", out Sprite sp)) return sp;
            return _gtaIcons["polis"];
        }

        public Sprite GetOrCreateFallbackMapSprite()
        {
            if (_fallbackMapSprite == null)
                _fallbackMapSprite = CreateSprite(CreateFallbackTerrainTexture(512), Vector4.zero);
            return _fallbackMapSprite;
        }

        private Sprite CreateSprite(Texture2D tex, Vector4 border)
        {
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            _allocated.Add(tex);
            _allocated.Add(sp);
            return sp;
        }

        public void Dispose()
        {
            for (int i = 0; i < _allocated.Count; i++)
                if (_allocated[i] != null) UnityEngine.Object.Destroy(_allocated[i]);
            _allocated.Clear();
            _gtaIcons.Clear();
            RoundedFill = RoundedBorder = Circle = NavArrow = GpsPin = PersonalCar = MiniMask = MiniRim = null;
            TurnStraight = TurnRight = TurnUTurn = _fallbackMapSprite = null;
        }

        private static Texture2D CreateSupersampledShapeTexture(int size, Func<Vector2, bool> predicate)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float rad = size * 0.42f;

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < 3; sy++)
                    {
                        float py = y + (sy + 0.5f) / 3f;
                        for (int sx = 0; sx < 3; sx++)
                        {
                            float px = x + (sx + 0.5f) / 3f;
                            Vector2 uv = new Vector2((px - half) / rad, (py - half) / rad);
                            if (predicate(uv)) hits++;
                        }
                    }
                    float a = hits / 9f;
                    tex.SetPixel(x, y, a > 0.001f ? new Color(1f, 1f, 1f, a) : Color.clear);
                }

            tex.Apply();
            return tex;
        }

        private static bool IsInsideStraightArrow(Vector2 uv)
        {
            if (Mathf.Abs(uv.x) <= 0.14f && uv.y >= -0.72f && uv.y <= 0.30f) return true;
            return PointInTriangle(uv, new Vector2(0f, 0.80f), new Vector2(-0.48f, 0.20f), new Vector2(0.48f, 0.20f));
        }

        private static bool IsInsideRightTurnArrow(Vector2 uv)
        {
            if (DistToSegment(uv, new Vector2(-0.26f, -0.72f), new Vector2(-0.26f, 0.20f)) <= 0.14f) return true;
            if (DistToSegment(uv, new Vector2(-0.26f, 0.20f), new Vector2(0.32f, 0.20f)) <= 0.14f) return true;
            return PointInTriangle(uv, new Vector2(0.80f, 0.20f), new Vector2(0.24f, 0.64f), new Vector2(0.24f, -0.24f));
        }

        private static bool IsInsideUTurnArrow(Vector2 uv)
        {
            if (DistToSegment(uv, new Vector2(0.32f, -0.70f), new Vector2(0.32f, 0.18f)) <= 0.13f) return true;
            if (uv.y >= 0.18f)
            {
                float d = Vector2.Distance(uv, new Vector2(0f, 0.18f));
                if (Mathf.Abs(d - 0.32f) <= 0.13f) return true;
            }
            if (DistToSegment(uv, new Vector2(-0.32f, 0.18f), new Vector2(-0.32f, -0.18f)) <= 0.13f) return true;
            return PointInTriangle(uv, new Vector2(-0.32f, -0.66f), new Vector2(-0.68f, -0.12f), new Vector2(0.04f, -0.12f));
        }

        private static Texture2D CreateRoundedBoxTexture(int size, int radius, bool borderOnly)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            Vector2 b = new Vector2(half - radius - 1f, half - radius - 1f);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b;
                    float dist = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
                    float alpha = borderOnly ? Mathf.Clamp01(0.5f - Mathf.Abs(dist + 0.5f)) : Mathf.Clamp01(0.5f - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateCircleTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.46f;
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((r - d) * 1.2f)));
                }
            tex.Apply();
            return tex;
        }

        private static float RoundedRectSdf(float px, float py, int w, int h, float radius)
        {
            float hx = w * 0.5f, hy = h * 0.5f;
            Vector2 p = new Vector2(px - hx, py - hy);
            Vector2 b = new Vector2(hx - radius, hy - radius);
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b;
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        private static Texture2D CreateMinimapMaskTexture(int w, int h, float radius)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = RoundedRectSdf(x + 0.5f, y + 0.5f, w, h, radius);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, d <= -0.8f ? 1f : 0f));
                }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateMinimapRimTexture(int w, int h, float radius)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color glassCol = new Color(0.86f, 0.90f, 0.96f, 1f);

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = RoundedRectSdf(x + 0.5f, y + 0.5f, w, h, radius);
                    if (d < -2.6f || d > 1.0f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - (Mathf.Abs(d + 0.8f) / 1.8f))) * 0.90f;
                    tex.SetPixel(x, y, new Color(glassCol.r, glassCol.g, glassCol.b, alpha));
                }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateNavArrowTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float[,] fillCov = new float[size, size];
            float[,] whiteCov = new float[size, size];
            float half = size * 0.5f, radius = 22f;

            Vector2 tip = new Vector2(0f, 0.84f), leftW = new Vector2(-0.62f, -0.64f), notch = new Vector2(0f, -0.28f), rightW = new Vector2(0.62f, -0.64f);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int fHits = 0, wHits = 0;
                    for (int sy = 0; sy < 3; sy++)
                    {
                        float dy = (y + (sy + 0.5f) / 3f - half) / radius;
                        for (int sx = 0; sx < 3; sx++)
                        {
                            float dx = (x + (sx + 0.5f) / 3f - half) / radius;
                            Vector2 uv = new Vector2(dx, dy);

                            bool inCore = PointInTriangle(uv, tip, leftW, notch) || PointInTriangle(uv, tip, notch, rightW);
                            if (inCore) fHits++;

                            float dEdge = Mathf.Min(
                                Mathf.Min(DistToSegment(uv, tip, leftW), DistToSegment(uv, leftW, notch)),
                                Mathf.Min(DistToSegment(uv, notch, rightW), DistToSegment(uv, rightW, tip)));
                            if (inCore || dEdge <= 0.13f) wHits++;
                        }
                    }
                    fillCov[x, y] = fHits / 9f;
                    whiteCov[x, y] = wHits / 9f;
                }

            Color cyanCol = new Color(0.08f, 0.90f, 1.0f, 1f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float fc = fillCov[x, y], wc = whiteCov[x, y], minDist = 99f;
                    if (wc < 0.99f)
                    {
                        int y0 = Mathf.Max(0, y - 3), y1 = Mathf.Min(size - 1, y + 3);
                        int x0 = Mathf.Max(0, x - 3), x1 = Mathf.Min(size - 1, x + 3);
                        for (int ny = y0; ny <= y1; ny++)
                            for (int nx = x0; nx <= x1; nx++)
                                if (whiteCov[nx, ny] >= 0.45f)
                                {
                                    float d = Mathf.Sqrt((nx - x) * (nx - x) + (ny - y) * (ny - y));
                                    if (d < minDist) minDist = d;
                                }
                    }
                    else minDist = 0f;

                    float shAlpha = minDist <= 2.4f ? Mathf.Clamp01((2.4f - minDist) * 1.2f) * 0.92f : 0f;
                    if (wc <= 0.001f && shAlpha <= 0.001f) { tex.SetPixel(x, y, Color.clear); continue; }

                    Color inner = Color.Lerp(Color.white, cyanCol, fc);
                    float outA = wc + shAlpha * (1f - wc);
                    float fgMix = wc / Mathf.Max(0.001f, outA);
                    Color finalCol = Color.Lerp(new Color(0.02f, 0.03f, 0.06f, 1f), inner, fgMix);
                    finalCol.a = outA;
                    tex.SetPixel(x, y, finalCol);
                }

            tex.Apply();
            return tex;
        }

        private static Texture2D CreateTaggedMarkerTexture(Color fillColor, string labelText)
        {
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int i = 0; i < size * size; i++) tex.SetPixel(i % size, i / size, Color.clear);

            Vector2 center = new Vector2(size * 0.5f, 44f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    if (d <= 26f)
                    {
                        Color col = new Color(0.03f, 0.05f, 0.09f, Mathf.Clamp01((26f - d) * 1.4f));
                        if (d <= 22f) col = Color.white;
                        if (d <= 17f) col = fillColor;
                        if (d <= 5.5f) col = Color.white;
                        tex.SetPixel(x, y, col);
                    }
                }

            DrawBitmapLabel(tex, labelText, 64, 83, 3, Color.white, new Color(0.02f, 0.03f, 0.05f, 0.96f));
            tex.Apply();
            return tex;
        }

        private static void DrawBitmapLabel(Texture2D tex, string text, int centerX, int bottomY, int scale, Color fg, Color outline)
        {
            int glyphW = 5 * scale, gap = 3;
            int startX = centerX - (text.Length * glyphW + (text.Length - 1) * gap) / 2;

            for (int pass = 0; pass < 2; pass++)
                for (int idx = 0; idx < text.Length; idx++)
                {
                    string[] rows = GetGlyph5x7(text[idx]);
                    int gx = startX + idx * (glyphW + gap);
                    for (int r = 0; r < 7; r++)
                        for (int c = 0; c < 5; c++)
                        {
                            if (rows[r][c] != '1') continue;
                            int py = bottomY + (6 - r) * scale, px = gx + c * scale;
                            int minO = pass == 0 ? -2 : 0, maxO = pass == 0 ? scale + 2 : scale;
                            Color col = pass == 0 ? outline : fg;
                            for (int oy = minO; oy < maxO; oy++)
                                for (int ox = minO; ox < maxO; ox++)
                                    if (px + ox >= 0 && px + ox < tex.width && py + oy >= 0 && py + oy < tex.height)
                                        tex.SetPixel(px + ox, py + oy, col);
                        }
                }
        }

        private static string[] GetGlyph5x7(char ch)
        {
            switch (ch)
            {
                case 'S': return new[] { "01110", "10001", "10000", "01110", "00001", "10001", "01110" };
                case 'G': return new[] { "01110", "10001", "10000", "10111", "10001", "10001", "01110" };
                case 'P': return new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" };
                default: return new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" };
            }
        }

        private static Texture2D CreateSymbolIconTexture(string iconKey, Color fgColor)
        {
            int size = 96;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float[,] fillCoverage = new float[size, size];
            float half = size * 0.5f, iconRadius = 37f;

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < 3; sy++)
                    {
                        float py = y + (sy + 0.5f) / 3f;
                        for (int sx = 0; sx < 3; sx++)
                        {
                            float px = x + (sx + 0.5f) / 3f;
                            Vector2 uv = new Vector2((px - half) / iconRadius, (py - half) / iconRadius);
                            if (Mathf.Abs(uv.x) <= 1.15f && Mathf.Abs(uv.y) <= 1.15f && IsInsideGtaSymbol(iconKey, uv))
                                hits++;
                        }
                    }
                    fillCoverage[x, y] = hits / 9f;
                }

            const int outlineRad = 4;
            const float maxOutlineDist = 3.2f;

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float fg = fillCoverage[x, y], minDist = 99f;
                    if (fg < 0.99f)
                    {
                        int y0 = Mathf.Max(0, y - outlineRad), y1 = Mathf.Min(size - 1, y + outlineRad);
                        int x0 = Mathf.Max(0, x - outlineRad), x1 = Mathf.Min(size - 1, x + outlineRad);
                        for (int ny = y0; ny <= y1; ny++)
                            for (int nx = x0; nx <= x1; nx++)
                                if (fillCoverage[nx, ny] >= 0.40f)
                                {
                                    float d = Mathf.Sqrt((nx - x) * (nx - x) + (ny - y) * (ny - y));
                                    if (d < minDist) minDist = d;
                                }
                    }
                    else minDist = 0f;

                    float outlineAlpha = minDist <= maxOutlineDist ? Mathf.Clamp01((maxOutlineDist - minDist) * 1.20f) * 0.96f : 0f;
                    if (fg <= 0.001f && outlineAlpha <= 0.001f) tex.SetPixel(x, y, Color.clear);
                    else
                    {
                        float outA = fg + outlineAlpha * (1f - fg);
                        float rgb = fg / Mathf.Max(0.001f, outA);
                        tex.SetPixel(x, y, new Color(
                            Mathf.Lerp(0.02f, fgColor.r, rgb),
                            Mathf.Lerp(0.03f, fgColor.g, rgb),
                            Mathf.Lerp(0.05f, fgColor.b, rgb),
                            outA));
                    }
                }

            tex.Apply();
            return tex;
        }

        private static bool IsInsideGtaSymbol(string key, Vector2 uv)
        {
            float ax = Mathf.Abs(uv.x);
            switch (key)
            {
                case "ucak":
                    if (DistToSegment(uv, new Vector2(0f, -0.72f), new Vector2(0f, 0.76f)) < 0.13f) return true;
                    if (PointInTriangle(uv, new Vector2(0f, 0.36f), new Vector2(-0.84f, -0.24f), new Vector2(0f, -0.02f))) return true;
                    if (PointInTriangle(uv, new Vector2(0f, 0.36f), new Vector2(0.84f, -0.24f), new Vector2(0f, -0.02f))) return true;
                    if (PointInTriangle(uv, new Vector2(0f, -0.36f), new Vector2(-0.40f, -0.72f), new Vector2(0f, -0.56f))) return true;
                    if (PointInTriangle(uv, new Vector2(0f, -0.36f), new Vector2(0.40f, -0.72f), new Vector2(0f, -0.56f))) return true;
                    return false;
                case "polis":
                    bool inShield = false;
                    if (uv.y >= 0.06f && uv.y <= 0.68f && ax <= 0.58f) inShield = true;
                    else if (uv.y < 0.06f && uv.y >= -0.74f) inShield = ax <= 0.58f * ((uv.y + 0.74f) / 0.80f);
                    if (!inShield) return false;
                    if (uv.y > 0.34f && uv.y < 0.44f && ax < 0.34f) return false;
                    return true;
                case "hastane":
                    return (ax < 0.25f && Mathf.Abs(uv.y) < 0.72f) || (Mathf.Abs(uv.y) < 0.25f && ax < 0.72f);
                case "belediye":
                    if (PointInTriangle(uv, new Vector2(0f, 0.72f), new Vector2(-0.74f, 0.26f), new Vector2(0.74f, 0.26f))) return true;
                    if (uv.y >= -0.42f && uv.y <= 0.22f && (ax < 0.10f || Mathf.Abs(ax - 0.40f) < 0.10f)) return true;
                    return uv.y >= -0.66f && uv.y <= -0.42f && ax <= 0.72f;
                case "banka":
                    return DistToSegment(uv, new Vector2(0f, -0.74f), new Vector2(0f, 0.74f)) < 0.10f ||
                           DistToSegment(uv, new Vector2(0.38f, 0.40f), new Vector2(-0.30f, 0.40f)) < 0.125f ||
                           DistToSegment(uv, new Vector2(-0.30f, 0.40f), new Vector2(-0.30f, 0.05f)) < 0.125f ||
                           DistToSegment(uv, new Vector2(-0.30f, 0.05f), new Vector2(0.34f, -0.05f)) < 0.125f ||
                           DistToSegment(uv, new Vector2(0.34f, -0.05f), new Vector2(0.34f, -0.42f)) < 0.125f ||
                           DistToSegment(uv, new Vector2(0.34f, -0.42f), new Vector2(-0.36f, -0.42f)) < 0.125f;
                case "galeri":
                    if (Vector2.Distance(uv, new Vector2(-0.42f, -0.30f)) < 0.13f || Vector2.Distance(uv, new Vector2(0.42f, -0.30f)) < 0.13f) return false;
                    if (uv.y > 0.08f && uv.y < 0.36f && ax < 0.40f && ax > 0.04f) return false;
                    if (uv.y >= -0.28f && uv.y <= 0.08f && ax <= 0.76f) return true;
                    if (uv.y >= 0.08f && uv.y <= 0.46f) return ax <= Mathf.Lerp(0.58f, 0.36f, (uv.y - 0.08f) / 0.38f);
                    return Vector2.Distance(uv, new Vector2(-0.42f, -0.30f)) < 0.23f || Vector2.Distance(uv, new Vector2(0.42f, -0.30f)) < 0.23f;
                case "benzin":
                    if (uv.x > -0.34f && uv.x < 0.10f && uv.y > 0.08f && uv.y < 0.40f) return false;
                    if (uv.x >= -0.48f && uv.x <= 0.22f && uv.y >= -0.64f && uv.y <= 0.58f) return true;
                    return DistToSegment(uv, new Vector2(0.22f, 0.30f), new Vector2(0.52f, 0.15f)) < 0.095f ||
                           DistToSegment(uv, new Vector2(0.52f, 0.15f), new Vector2(0.52f, -0.44f)) < 0.095f ||
                           DistToSegment(uv, new Vector2(0.52f, -0.44f), new Vector2(0.22f, -0.44f)) < 0.095f;
                case "kargo":
                    if ((Mathf.Abs(uv.y - 0.04f) < 0.065f && ax < 0.58f) || (ax < 0.065f && uv.y > 0.04f && uv.y < 0.56f)) return false;
                    return ax <= 0.58f && Mathf.Abs(uv.y) <= 0.56f;
                case "maden":
                    return DistToSegment(uv, new Vector2(-0.60f, -0.60f), new Vector2(0.42f, 0.42f)) < 0.11f ||
                           DistToSegment(uv, new Vector2(-0.20f, 0.68f), new Vector2(0.44f, 0.44f)) < 0.14f ||
                           DistToSegment(uv, new Vector2(0.44f, 0.44f), new Vector2(0.68f, -0.20f)) < 0.14f;
                case "illegal":
                    if (Vector2.Distance(uv, new Vector2(-0.21f, 0.18f)) < 0.13f || Vector2.Distance(uv, new Vector2(0.21f, 0.18f)) < 0.13f) return false;
                    if (ax < 0.065f && uv.y > -0.10f && uv.y < 0.05f) return false;
                    if (uv.y < -0.36f && (Mathf.Abs(ax - 0.11f) < 0.032f)) return false;
                    return Vector2.Distance(uv, new Vector2(0f, 0.16f)) < 0.52f || (uv.y >= -0.60f && uv.y <= -0.16f && ax <= 0.27f);
                default: return false;
            }
        }

        private static Texture2D CreateFallbackTerrainTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color water = new Color(0.06f, 0.10f, 0.16f);
            Color shallow = new Color(0.09f, 0.15f, 0.23f);
            Color sand = new Color(0.24f, 0.23f, 0.19f);
            Color grass = new Color(0.14f, 0.19f, 0.16f);
            Color hill = new Color(0.18f, 0.22f, 0.20f);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)size, ny = y / (float)size;
                    float n = Mathf.PerlinNoise(nx * 5f + 2f, ny * 5f + 3f);
                    float d = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.5f)) + (n - 0.5f) * 0.25f;
                    Color c = water;
                    if (d < 0.42f) c = d > 0.39f ? shallow : (d > 0.37f ? sand : (n > 0.58f ? hill : grass));
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            return tex;
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float l2 = ab.sqrMagnitude;
            if (l2 < 0.0001f) return Vector2.Distance(p, a);
            return Vector2.Distance(p, a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2));
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float s1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float s2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float s3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            return !(((s1 < 0f) || (s2 < 0f) || (s3 < 0f)) && ((s1 > 0f) || (s2 > 0f) || (s3 > 0f)));
        }
    }
}