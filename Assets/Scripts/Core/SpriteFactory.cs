using UnityEngine;

namespace AIAction
{
    /// <summary>
    /// Generates simple solid white sprites at runtime so the demo needs zero imported art.
    /// Tint a <see cref="SpriteRenderer"/> via its <c>color</c> and scale via the transform.
    /// Each sprite is authored at 1 world-unit; multiply transform.localScale by the desired size.
    /// </summary>
    public static class SpriteFactory
    {
        static Sprite _square;
        static Sprite _circle;

        /// <summary>1x1 unit white square (point-filtered).</summary>
        public static Sprite Square
        {
            get
            {
                if (_square == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                    var pixels = new Color32[16];
                    for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
                    tex.SetPixels32(pixels);
                    tex.Apply();
                    _square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                    _square.name = "WhiteSquare";
                }
                return _square;
            }
        }

        /// <summary>1x1 unit white circle with a transparent surround (bilinear-filtered).</summary>
        public static Sprite Circle
        {
            get
            {
                if (_circle == null)
                {
                    const int d = 64;
                    var tex = new Texture2D(d, d, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                    float r = d * 0.5f;
                    var pixels = new Color32[d * d];
                    for (int y = 0; y < d; y++)
                    {
                        for (int x = 0; x < d; x++)
                        {
                            float dx = x + 0.5f - r;
                            float dy = y + 0.5f - r;
                            bool inside = dx * dx + dy * dy <= r * r;
                            pixels[y * d + x] = inside
                                ? new Color32(255, 255, 255, 255)
                                : new Color32(255, 255, 255, 0);
                        }
                    }
                    tex.SetPixels32(pixels);
                    tex.Apply();
                    _circle = Sprite.Create(tex, new Rect(0, 0, d, d), new Vector2(0.5f, 0.5f), d);
                    _circle.name = "WhiteCircle";
                }
                return _circle;
            }
        }
    }
}
