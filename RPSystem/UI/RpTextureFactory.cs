using System;
using System.Collections.Generic;
using UnityEngine;

namespace AtelierClothingClient.RPSystem.UI
{
    public enum BankIconType
    {
        Banka,
        Kapat,
        Panel,
        YatirCek,
        Havale,
        Gecmis,
        Kredi,
        Cuzdan,
        Nakit,
        Bilgi,
        Yenile,
        SolOk,
        SagOk,
        Onay
    }

    public enum HudIconType
    {
        Heart,
        Apple,
        Droplet,
        Bolt,
        Oxygen
    }

    public class RpTextureFactory
    {
        private const int HudTotalSteps = 100;
        private const float HudRingNormRadius = 0.60f;
        private const float HudRingNormHalfThick = 0.075f;

        public Sprite RoundedFill { get; private set; }
        public Sprite RoundedTopFill { get; private set; }
        public Sprite RoundedBottomLeftFill { get; private set; }
        public Sprite RoundedBottomRightFill { get; private set; }
        public Sprite RoundedBorder { get; private set; }
        public Sprite CircleFill { get; private set; }

        public Sprite HudTrack { get; private set; }
        public Sprite[] HudArcSteps { get; private set; }

        private readonly Dictionary<BankIconType, Sprite> _bankIcons = new Dictionary<BankIconType, Sprite>();
        private readonly Dictionary<HudIconType, Sprite> _hudIcons = new Dictionary<HudIconType, Sprite>();
        private readonly List<UnityEngine.Object> _allocated = new List<UnityEngine.Object>();

        public void EnsureBuilt()
        {
            if (RoundedFill != null) return;

            RoundedFill = CreateSlicedSprite(CreateRoundedBoxTexture(true, true, true, true), new Vector4(20, 20, 20, 20), 200f);
            RoundedTopFill = CreateSlicedSprite(CreateRoundedBoxTexture(true, true, false, false), new Vector4(20, 20, 20, 20), 200f);
            RoundedBottomLeftFill = CreateSlicedSprite(CreateRoundedBoxTexture(false, false, true, false), new Vector4(20, 20, 20, 20), 200f);
            RoundedBottomRightFill = CreateSlicedSprite(CreateRoundedBoxTexture(false, false, false, true), new Vector4(20, 20, 20, 20), 200f);
            RoundedBorder = CreateSlicedSprite(CreateRoundedBorderTexture(), new Vector4(20, 20, 20, 20), 200f);
            CircleFill = CreateSimpleSprite(CreateCircleTexture(), 200f);
        }

        public void EnsureHudBuilt()
        {
            EnsureBuilt();
            if (HudTrack != null && HudArcSteps != null) return;

            HudTrack = CreateMipmappedSprite(CreateHudTrackTexture(256, HudRingNormRadius, HudRingNormHalfThick), 100f);
            HudArcSteps = CreateHudArcStepAtlasSprites(128, HudTotalSteps, HudRingNormRadius, HudRingNormHalfThick);

            GetHudIcon(HudIconType.Heart);
            GetHudIcon(HudIconType.Apple);
            GetHudIcon(HudIconType.Droplet);
            GetHudIcon(HudIconType.Bolt);
            GetHudIcon(HudIconType.Oxygen);
        }

        public Sprite GetBankIcon(BankIconType type)
        {
            EnsureBuilt();
            if (!_bankIcons.TryGetValue(type, out Sprite sp) || sp == null)
            {
                sp = CreateSimpleSprite(CreateBankIconTexture(type), 200f);
                _bankIcons[type] = sp;
            }
            return sp;
        }

        public Sprite GetHudIcon(HudIconType type)
        {
            EnsureBuilt();
            if (!_hudIcons.TryGetValue(type, out Sprite sp) || sp == null)
            {
                Texture2D tex;
                switch (type)
                {
                    case HudIconType.Heart: tex = CreateHeartTexture(256); break;
                    case HudIconType.Apple: tex = CreateAppleTexture(256); break;
                    case HudIconType.Droplet: tex = CreateDropletTexture(256); break;
                    case HudIconType.Bolt: tex = CreateBoltTexture(256); break;
                    default: tex = CreateOxygenTexture(256); break;
                }
                sp = CreateMipmappedSprite(tex, 100f);
                _hudIcons[type] = sp;
            }
            return sp;
        }

        private Sprite CreateSlicedSprite(Texture2D tex, Vector4 border, float ppu)
        {
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
            _allocated.Add(tex);
            _allocated.Add(sp);
            return sp;
        }

        private Sprite CreateSimpleSprite(Texture2D tex, float ppu)
        {
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            _allocated.Add(tex);
            _allocated.Add(sp);
            return sp;
        }

        private Sprite CreateMipmappedSprite(Texture2D tex, float ppu)
        {
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.mipMapBias = -0.35f;
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            _allocated.Add(tex);
            _allocated.Add(sp);
            return sp;
        }

        public void Dispose()
        {
            for (int i = 0; i < _allocated.Count; i++)
                if (_allocated[i] != null) UnityEngine.Object.Destroy(_allocated[i]);
            _allocated.Clear();
            _bankIcons.Clear();
            _hudIcons.Clear();
            RoundedFill = RoundedTopFill = RoundedBottomLeftFill = RoundedBottomRightFill = RoundedBorder = CircleFill = null;
            HudTrack = null;
            HudArcSteps = null;
        }

        private static float SmoothStep01(float edge0, float edge1, float x)
        {
            float u = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return u * u * (3f - 2f * u);
        }

        private static Texture2D CreateHudTrackTexture(int size, float ringRadius, float halfThick)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color32[] pixels = new Color32[size * size];
            float aa = 6.5f / size;
            float halfSweepRad = 120f * Mathf.Deg2Rad;
            Vector2 endPt = new Vector2(Mathf.Sin(halfSweepRad), Mathf.Cos(halfSweepRad)) * ringRadius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    Vector2 q = new Vector2(Mathf.Abs(p.x), p.y);
                    float theta = Mathf.Atan2(q.x, q.y);
                    float dist = theta <= halfSweepRad
                        ? Mathf.Abs(q.magnitude - ringRadius)
                        : Vector2.Distance(q, endPt);
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - (dist - halfThick) / aa) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(true, false);
            return tex;
        }

        private Sprite[] CreateHudArcStepAtlasSprites(int cellSize, int totalSteps, float ringRadius, float halfThick)
        {
            const int cols = 10;
            const int rows = 10;
            int atlasW = cellSize * cols;
            int atlasH = cellSize * rows;

            Texture2D atlas = new Texture2D(atlasW, atlasH, TextureFormat.RGBA32, true);
            atlas.wrapMode = TextureWrapMode.Clamp;
            atlas.filterMode = FilterMode.Trilinear;
            atlas.mipMapBias = -0.35f;

            Color32[] pixels = new Color32[atlasW * atlasH];
            float aa = 3.8f / cellSize;
            float a0 = -120f * Mathf.Deg2Rad;
            Vector2 pt0 = new Vector2(Mathf.Sin(a0), Mathf.Cos(a0)) * ringRadius;
            float minR2 = (ringRadius - halfThick - 0.16f) * (ringRadius - halfThick - 0.16f);
            float maxR2 = (ringRadius + halfThick + 0.24f) * (ringRadius + halfThick + 0.24f);

            for (int step = 1; step <= totalSteps; step++)
            {
                int idx = step - 1;
                int col = idx % cols;
                int row = idx / cols;
                int baseX = col * cellSize;
                int baseY = row * cellSize;

                float ratio = step / (float)totalSteps;
                float a1 = (-120f + ratio * 240f) * Mathf.Deg2Rad;
                Vector2 pt1 = new Vector2(Mathf.Sin(a1), Mathf.Cos(a1)) * ringRadius;
                float glowFade = Mathf.Clamp01(ratio / 0.10f) * 0.22f;

                for (int y = 0; y < cellSize; y++)
                {
                    float py = (y + 0.5f) / cellSize * 2f - 1f;
                    int rowOffset = (baseY + y) * atlasW + baseX;

                    for (int x = 0; x < cellSize; x++)
                    {
                        float px = (x + 0.5f) / cellSize * 2f - 1f;
                        float r2 = px * px + py * py;
                        if (r2 < minR2 || r2 > maxR2)
                        {
                            pixels[rowOffset + x] = new Color32(255, 255, 255, 0);
                            continue;
                        }

                        Vector2 p = new Vector2(px, py);
                        float theta = Mathf.Atan2(px, py);
                        float dist = (theta >= a0 && theta <= a1)
                            ? Mathf.Abs(Mathf.Sqrt(r2) - ringRadius)
                            : Mathf.Min(Vector2.Distance(p, pt0), Vector2.Distance(p, pt1));

                        float sd = dist - halfThick;
                        float coreAlpha = Mathf.Clamp01(0.5f - sd / aa);

                        float dGlow = Mathf.Max(0f, sd);
                        float radialFade = 1f - SmoothStep01(0.08f, 0.22f, dGlow);
                        float boxEdge = Mathf.Max(Mathf.Abs(px), Mathf.Abs(py));
                        float borderFade = 1f - SmoothStep01(0.83f, 0.94f, boxEdge);
                        float glowAlpha = glowFade * Mathf.Exp(-dGlow * 22f) * radialFade * borderFade;

                        byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(coreAlpha + glowAlpha * (1f - coreAlpha)) * 255f);
                        pixels[rowOffset + x] = new Color32(255, 255, 255, a);
                    }
                }
            }

            atlas.SetPixels32(pixels);
            atlas.Apply(true, false);
            _allocated.Add(atlas);

            Sprite[] sprites = new Sprite[totalSteps];
            for (int i = 0; i < totalSteps; i++)
            {
                int col = i % cols;
                int row = i / cols;
                Sprite sp = Sprite.Create(
                    atlas,
                    new Rect(col * cellSize, row * cellSize, cellSize, cellSize),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0,
                    SpriteMeshType.FullRect);
                _allocated.Add(sp);
                sprites[i] = sp;
            }
            return sprites;
        }

        private static Texture2D CreateRoundedBoxTexture(bool topLeft, bool topRight, bool botLeft, bool botRight)
        {
            const int size = 128;
            const float r = 20f;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                bool top = y >= size / 2;
                for (int x = 0; x < size; x++)
                {
                    bool right = x >= size / 2;
                    bool round = top ? (right ? topRight : topLeft) : (right ? botRight : botLeft);
                    float a = 1f;
                    if (round)
                    {
                        float cx = Mathf.Min(x + 0.5f, size - x - 0.5f);
                        float cy = Mathf.Min(y + 0.5f, size - y - 0.5f);
                        if (cx < r && cy < r)
                            a = Mathf.Clamp01(r - Mathf.Sqrt((r - cx) * (r - cx) + (r - cy) * (r - cy)) + 0.5f);
                    }
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D CreateRoundedBorderTexture()
        {
            const int size = 128;
            const float r = 20f;
            float half = size * 0.5f;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) - half;
                for (int x = 0; x < size; x++)
                {
                    float pxCoord = (x + 0.5f) - half;
                    float d = SdBox(pxCoord, py, half, half, r);
                    float outer = Mathf.Clamp01(0.5f - d);
                    float inner = Mathf.Clamp01(d + 2.4f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(outer * inner * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D CreateCircleTexture()
        {
            const int size = 128;
            float half = size * 0.5f;
            float r = half - 2f;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) - half;
                for (int x = 0; x < size; x++)
                {
                    float pxCoord = (x + 0.5f) - half;
                    float d = Mathf.Sqrt(pxCoord * pxCoord + py * py) - r;
                    float a = Mathf.Clamp01(0.5f - d);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D CreateBankIconTexture(BankIconType tip)
        {
            const int s = 128;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[s * s];

            for (int y = 0; y < s; y++)
            {
                float ny = ((y + 0.5f) / s) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) / s) * 2f - 1f;
                    float d = BankIconSdf(tip, nx, ny);
                    float a = Mathf.Clamp01(0.5f - d * 42f);
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static float BankIconSdf(BankIconType tip, float x, float y)
        {
            switch (tip)
            {
                case BankIconType.Banka:
                    return Mathf.Min(
                        Mathf.Min(SdTriangle(x, y, -0.72f, 0.16f, 0.72f, 0.16f, 0f, 0.68f) - 0.03f, SdBox(x, y + 0.52f, 0.68f, 0.10f, 0.04f)),
                        Mathf.Min(SdBox(x + 0.38f, y + 0.14f, 0.09f, 0.28f, 0.03f), Mathf.Min(SdBox(x, y + 0.14f, 0.09f, 0.28f, 0.03f), SdBox(x - 0.38f, y + 0.14f, 0.09f, 0.28f, 0.03f))));
                case BankIconType.Kapat:
                    return Mathf.Min(SdSegment(x, y, -0.42f, -0.42f, 0.42f, 0.42f) - 0.13f, SdSegment(x, y, -0.42f, 0.42f, 0.42f, -0.42f) - 0.13f);
                case BankIconType.Panel:
                    return Mathf.Min(
                        Mathf.Min(SdBox(x + 0.31f, y - 0.31f, 0.23f, 0.23f, 0.07f), SdBox(x - 0.31f, y - 0.31f, 0.23f, 0.23f, 0.07f)),
                        Mathf.Min(SdBox(x + 0.31f, y + 0.31f, 0.23f, 0.23f, 0.07f), SdBox(x - 0.31f, y + 0.31f, 0.23f, 0.23f, 0.07f)));
                case BankIconType.YatirCek:
                    return Mathf.Min(
                        Mathf.Min(SdSegment(x, y, -0.46f, 0.24f, 0.38f, 0.24f) - 0.08f, SdTriangle(x, y, 0.24f, 0.46f, 0.62f, 0.24f, 0.24f, 0.02f)),
                        Mathf.Min(SdSegment(x, y, -0.38f, -0.24f, 0.46f, -0.24f) - 0.08f, SdTriangle(x, y, -0.24f, -0.02f, -0.62f, -0.24f, -0.24f, -0.46f)));
                case BankIconType.Havale:
                    return Mathf.Max(SdTriangle(x, y, -0.62f, 0.46f, 0.66f, 0f, -0.62f, -0.46f) - 0.03f, -SdTriangle(x, y, -0.68f, 0.14f, -0.10f, 0f, -0.68f, -0.14f));
                case BankIconType.Gecmis:
                    return Mathf.Min(Mathf.Abs(SdCircle(x, y, 0.56f)) - 0.09f, Mathf.Min(SdSegment(x, y, 0f, 0f, 0f, 0.34f) - 0.075f, SdSegment(x, y, 0f, 0f, 0.26f, -0.14f) - 0.075f));
                case BankIconType.Kredi:
                    return Mathf.Max(SdBox(x, y, 0.66f, 0.44f, 0.10f), -Mathf.Min(SdBox(x, y - 0.15f, 0.66f, 0.08f, 0.01f), SdBox(x + 0.34f, y + 0.14f, 0.12f, 0.09f, 0.03f)));
                case BankIconType.Cuzdan:
                    return Mathf.Max(SdBox(x, y, 0.64f, 0.48f, 0.13f), -Mathf.Min(SdBox(x + 0.06f, y - 0.22f, 0.42f, 0.055f, 0.02f), SdCircle(x - 0.30f, y + 0.06f, 0.11f)));
                case BankIconType.Nakit:
                    return Mathf.Max(SdBox(x, y, 0.68f, 0.42f, 0.08f), -SdCircle(x, y, 0.20f));
                case BankIconType.Bilgi:
                    return Mathf.Max(SdCircle(x, y, 0.64f), -Mathf.Min(SdCircle(x, y - 0.30f, 0.10f), SdSegment(x, y, 0f, 0.04f, 0f, -0.34f) - 0.09f));
                case BankIconType.Yenile:
                    return Mathf.Min(Mathf.Max(Mathf.Abs(SdCircle(x, y, 0.46f)) - 0.11f, -SdBox(x - 0.42f, y - 0.14f, 0.28f, 0.24f, 0f)), SdTriangle(x, y, 0.20f, 0.28f, 0.58f, 0.46f, 0.54f, 0.06f));
                case BankIconType.SolOk:
                    return Mathf.Min(SdSegment(x, y, 0.20f, 0.40f, -0.22f, 0f) - 0.11f, SdSegment(x, y, -0.22f, 0f, 0.20f, -0.40f) - 0.11f);
                case BankIconType.SagOk:
                    return Mathf.Min(SdSegment(x, y, -0.20f, 0.40f, 0.22f, 0f) - 0.11f, SdSegment(x, y, 0.22f, 0f, -0.20f, -0.40f) - 0.11f);
                case BankIconType.Onay:
                    return Mathf.Min(SdSegment(x, y, -0.44f, -0.02f, -0.10f, -0.36f) - 0.11f, SdSegment(x, y, -0.10f, -0.36f, 0.48f, 0.34f) - 0.11f);
                default:
                    return 1f;
            }
        }

        private static Texture2D CreateHeartTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color32[] pixels = new Color32[size * size];
            float aa = 16.0f / size;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float v = (y + 0.5f) / size;
                    Vector2 p = new Vector2(Mathf.Abs((u - 0.5f) * 1.85f), (v - 0.14f) * 1.55f);

                    float d;
                    if (p.y + p.x > 1.0f)
                    {
                        Vector2 q = p - new Vector2(0.25f, 0.75f);
                        d = Mathf.Sqrt(Vector2.Dot(q, q)) - 0.35355339f;
                    }
                    else
                    {
                        Vector2 q1 = p - new Vector2(0f, 1f);
                        Vector2 q2 = p - 0.5f * Mathf.Max(p.x + p.y, 0f) * Vector2.one;
                        d = Mathf.Sqrt(Mathf.Min(Vector2.Dot(q1, q1), Vector2.Dot(q2, q2))) * Mathf.Sign(p.x - p.y);
                    }
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d / aa) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true, false);
            return tex;
        }

        private static Texture2D CreateAppleTexture(int size)
        {
            Vector2[] ctrl =
            {
                new Vector2(0.00f, 0.34f), new Vector2(0.28f, 0.48f), new Vector2(0.62f, 0.24f),
                new Vector2(0.62f, -0.22f), new Vector2(0.32f, -0.68f), new Vector2(0.00f, -0.58f),
                new Vector2(-0.32f, -0.68f), new Vector2(-0.62f, -0.22f), new Vector2(-0.62f, 0.24f),
                new Vector2(-0.28f, 0.48f)
            };

            List<Vector2> poly = SampleClosedCatmullRom(ctrl, 8);
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color32[] pixels = new Color32[size * size];
            float aa = 18.0f / size;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    float dBody = DistanceToPolygon(p, poly, out bool inside);
                    float sdBody = inside ? -dBody : dBody;
                    float dStem = SdSegment(p.x, p.y, 0f, 0.36f, 0.18f, 0.72f) - 0.08f;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - Mathf.Min(sdBody, dStem) / aa) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true, false);
            return tex;
        }

        private static Texture2D CreateDropletTexture(int size)
        {
            Vector2[] ctrl =
            {
                new Vector2(0.00f, 0.78f), new Vector2(0.26f, 0.24f), new Vector2(0.54f, -0.18f),
                new Vector2(0.42f, -0.60f), new Vector2(0.00f, -0.76f), new Vector2(-0.42f, -0.60f),
                new Vector2(-0.54f, -0.18f), new Vector2(-0.26f, 0.24f)
            };
            return RasterizePolygon(SampleClosedCatmullRom(ctrl, 8), size);
        }

        private static Texture2D CreateBoltTexture(int size)
        {
            List<Vector2> poly = new List<Vector2>
            {
                new Vector2(0.16f, 0.80f), new Vector2(-0.46f, -0.05f), new Vector2(-0.02f, -0.05f),
                new Vector2(-0.16f, -0.80f), new Vector2(0.46f, 0.05f), new Vector2(0.02f, 0.05f)
            };
            return RasterizePolygon(poly, size);
        }

        private static Texture2D CreateOxygenTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color32[] pixels = new Color32[size * size];
            float aa = 18.0f / size;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    float b1 = Mathf.Abs(Vector2.Distance(p, new Vector2(-0.24f, -0.24f)) - 0.30f) - 0.08f;
                    float b2 = Mathf.Abs(Vector2.Distance(p, new Vector2(0.30f, 0.08f)) - 0.22f) - 0.075f;
                    float b3 = Mathf.Abs(Vector2.Distance(p, new Vector2(0.02f, 0.54f)) - 0.14f) - 0.07f;
                    float sd = Mathf.Min(b1, Mathf.Min(b2, b3));
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - sd / aa) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true, false);
            return tex;
        }

        private static Texture2D RasterizePolygon(List<Vector2> poly, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color32[] pixels = new Color32[size * size];
            float aa = 18.0f / size;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    float minDist = DistanceToPolygon(p, poly, out bool inside);
                    float sd = inside ? -minDist : minDist;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - sd / aa) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true, false);
            return tex;
        }

        private static List<Vector2> SampleClosedCatmullRom(Vector2[] pts, int samplesPerSegment)
        {
            List<Vector2> result = new List<Vector2>();
            int n = pts.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = pts[(i - 1 + n) % n];
                Vector2 p1 = pts[i];
                Vector2 p2 = pts[(i + 1) % n];
                Vector2 p3 = pts[(i + 2) % n];

                for (int s = 0; s < samplesPerSegment; s++)
                {
                    float t = s / (float)samplesPerSegment;
                    float t2 = t * t;
                    float t3 = t2 * t;
                    result.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            return result;
        }

        private static float DistanceToPolygon(Vector2 p, List<Vector2> poly, out bool inside)
        {
            float minDistSq = float.MaxValue;
            inside = false;
            int n = poly.Count;

            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = poly[j];
                Vector2 b = poly[i];

                if (((a.y > p.y) != (b.y > p.y)) &&
                    (p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y + 1e-6f) + a.x))
                    inside = !inside;

                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / (Vector2.Dot(ab, ab) + 1e-6f));
                Vector2 proj = a + t * ab;
                float dSq = Vector2.Dot(p - proj, p - proj);
                if (dSq < minDistSq) minDistSq = dSq;
            }
            return Mathf.Sqrt(minDistSq);
        }

        private static float SdCircle(float x, float y, float r) => Mathf.Sqrt(x * x + y * y) - r;

        private static float SdBox(float x, float y, float bx, float by, float r)
        {
            float dx = Mathf.Abs(x) - (bx - r);
            float dy = Mathf.Abs(y) - (by - r);
            float ox = Mathf.Max(dx, 0f);
            float oy = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
        }

        private static float SdSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float pax = px - ax, pay = py - ay;
            float bax = bx - ax, bay = by - ay;
            float lenSq = bax * bax + bay * bay;
            float h = lenSq > 1e-6f ? Mathf.Clamp01((pax * bax + pay * bay) / lenSq) : 0f;
            float dx = pax - bax * h, dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float SdTriangle(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float e0x = bx - ax, e0y = by - ay;
            float e1x = cx - bx, e1y = cy - by;
            float e2x = ax - cx, e2y = ay - cy;

            float v0x = px - ax, v0y = py - ay;
            float v1x = px - bx, v1y = py - by;
            float v2x = px - cx, v2y = py - cy;

            float h0 = Mathf.Clamp01((v0x * e0x + v0y * e0y) / (e0x * e0x + e0y * e0y));
            float h1 = Mathf.Clamp01((v1x * e1x + v1y * e1y) / (e1x * e1x + e1y * e1y));
            float h2 = Mathf.Clamp01((v2x * e2x + v2y * e2y) / (e2x * e2x + e2y * e2y));

            float p0x = v0x - e0x * h0, p0y = v0y - e0y * h0;
            float p1x = v1x - e1x * h1, p1y = v1y - e1y * h1;
            float p2x = v2x - e2x * h2, p2y = v2y - e2y * h2;

            float s = Mathf.Sign(e0x * e2y - e0y * e2x);
            float d0 = p0x * p0x + p0y * p0y;
            float d1 = p1x * p1x + p1y * p1y;
            float d2 = p2x * p2x + p2y * p2y;

            float c0 = s * (v0x * e0y - v0y * e0x);
            float c1 = s * (v1x * e1y - v1y * e1x);
            float c2 = s * (v2x * e2y - v2y * e2x);

            return -Mathf.Sqrt(Mathf.Min(d0, Mathf.Min(d1, d2))) * Mathf.Sign(Mathf.Min(c0, Mathf.Min(c1, c2)));
        }
    }
}