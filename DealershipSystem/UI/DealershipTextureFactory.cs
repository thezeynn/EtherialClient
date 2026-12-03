using System.Collections.Generic;
using UnityEngine;

namespace AtelierClothingClient.DealershipSystem.UI
{
    public class DealershipTextureFactory
    {
        public Sprite RoundedFill { get; private set; }
        public Sprite RoundedBorder { get; private set; }
        private readonly List<Object> _allocated = new List<Object>();

        public void EnsureBuilt()
        {
            if (RoundedFill != null) return;
            RoundedFill = CreateSlicedSprite(CreateRoundedBoxTexture(64, 14, false), new Vector4(16, 16, 16, 16));
            RoundedBorder = CreateSlicedSprite(CreateRoundedBoxTexture(64, 14, true), new Vector4(16, 16, 16, 16));
        }

        private Sprite CreateSlicedSprite(Texture2D tex, Vector4 border)
        {
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            _allocated.Add(tex);
            _allocated.Add(sp);
            return sp;
        }

        private static Texture2D CreateRoundedBoxTexture(int size, int radius, bool borderOnly)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            Vector2 b = new Vector2(half - radius - 1f, half - radius - 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b;
                    float dist = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
                    float alpha = borderOnly ? Mathf.Clamp01(0.5f - Mathf.Abs(dist + 0.5f)) : Mathf.Clamp01(0.5f - dist);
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
        }
    }
}