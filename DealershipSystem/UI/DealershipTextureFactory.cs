using System.Collections.Generic;
using UnityEngine;

namespace AtelierClothingClient.DealershipSystem.UI
{
    public class DealershipTextureFactory
    {
        public Sprite RoundedFill { get; private set; }
        public Sprite RoundedBorder { get; private set; }
        public Sprite BadgeFill { get; private set; }
        public Sprite BadgeBorder { get; private set; }
        public Sprite CircleFill { get; private set; }
        public Sprite CircleBorder { get; private set; }
        private readonly List<Object> _allocated = new List<Object>();

        public void EnsureBuilt()
        {
            if (RoundedFill != null) return;
            RoundedFill   = CreateSlicedSprite(CreateRoundedBoxTexture(128, 22, false), new Vector4(26, 26, 26, 26), 160f);
            RoundedBorder = CreateSlicedSprite(CreateRoundedBoxTexture(128, 22, true),  new Vector4(26, 26, 26, 26), 160f);
            BadgeFill     = CreateSlicedSprite(CreateRoundedBoxTexture(128, 14, false), new Vector4(18, 18, 18, 18), 200f);
            BadgeBorder   = CreateSlicedSprite(CreateRoundedBoxTexture(128, 14, true),  new Vector4(18, 18, 18, 18), 200f);
            CircleFill    = CreateSlicedSprite(CreateCircleTexture(64, false), Vector4.zero, 100f);
            CircleBorder  = CreateSlicedSprite(CreateCircleTexture(64, true),  Vector4.zero, 100f);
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

        private static Texture2D CreateRoundedBoxTexture(int size, int radius, bool borderOnly)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            Vector2 b = new Vector2(half - radius - 2f, half - radius - 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b;
                    float dist = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
                    float alpha = borderOnly
                        ? Mathf.Clamp01(1.85f - Mathf.Abs(dist + 1.4f))
                        : Mathf.Clamp01(0.6f - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateCircleTexture(int size, bool borderOnly)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float rad = half - 2.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) - rad;
                    float alpha = borderOnly
                        ? Mathf.Clamp01(2.2f - Mathf.Abs(dist + 1.6f))
                        : Mathf.Clamp01(0.6f - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        public void Dispose()
        {
            for (int i = 0; i < _allocated.Count; i++)
                if (_allocated[i] != null) Object.Destroy(_allocated[i]);
            _allocated.Clear();
            RoundedFill = null;
            RoundedBorder = null;
            BadgeFill = null;
            BadgeBorder = null;
            CircleFill = null;
            CircleBorder = null;
        }
    }
}