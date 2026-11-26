using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TikTokLiveGame
{
    public static class DragonSpriteLibrary
    {
        private static readonly Dictionary<string, Sprite[]> FramesCache = new();
        private static Sprite whiteSquareSprite;
        private static Sprite softGlowSprite;
        private static Sprite ringSprite;
        private static Sprite bubbleSprite;
        private static Sprite clashIconSprite;
        private static Sprite thoughtBubbleSprite;
        private static Sprite topRadiantSprite;
        private static Font gameFont;
        private static Font dragonInfoFont;

        public static Font GetGameFont()
        {
            if (gameFont != null) return gameFont;
            gameFont = Resources.Load<Font>("Fonts/SVN-Ziclets");
            if (gameFont == null)
            {
                gameFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Segoe UI Black", "Tahoma Bold", "Trebuchet MS Bold", "Arial Black", "Arial Bold" }, 40);
            }
            return gameFont;
        }

        public static Font GetDragonInfoFont()
        {
            if (dragonInfoFont != null) return dragonInfoFont;
            dragonInfoFont = Resources.Load<Font>("Fonts/FC-Digitalt");
            return dragonInfoFont != null ? dragonInfoFont : GetGameFont();
        }

        public static Sprite[] GetDragonFrames(string speciesId = null, int tier = 0)
        {
            string key = string.IsNullOrEmpty(speciesId) ? "default" : $"{speciesId}_tier{tier}";
            if (FramesCache.TryGetValue(key, out Sprite[] cached)) return cached;

            Texture2D sheet = null;
            if (!string.IsNullOrEmpty(speciesId))
            {
                sheet = Resources.Load<Texture2D>($"Dragons/{speciesId}_tier{tier}")
                        ?? LoadStreamingTexture($"Dragons/{speciesId}_tier{tier}.png")
                        ?? Resources.Load<Texture2D>($"Dragons/{speciesId}")
                        ?? LoadStreamingTexture($"Dragons/{speciesId}.png");
            }
            if (sheet == null && tier > 0)
                sheet = Resources.Load<Texture2D>($"Dragons/tier{tier}")
                        ?? LoadStreamingTexture($"Dragons/tier{tier}.png");

            if (sheet == null && !string.IsNullOrEmpty(speciesId))
            {
                if (speciesId.StartsWith("loi_"))
                    sheet = Resources.Load<Texture2D>("Dragons/loi_sheet");
                else if (speciesId.StartsWith("quang_"))
                    sheet = Resources.Load<Texture2D>("Dragons/quang_sheet");
                else if (speciesId.StartsWith("am_"))
                    sheet = Resources.Load<Texture2D>("Dragons/am_sheet");
                else if (speciesId.StartsWith("phong_"))
                    sheet = Resources.Load<Texture2D>("Dragons/phong_sheet");
            }

            if (sheet == null)
            {
                if (FramesCache.TryGetValue("default", out Sprite[] defaultFrames))
                {
                    FramesCache[key] = defaultFrames;
                    return defaultFrames;
                }
                sheet = Resources.Load<Texture2D>("Dragons/dragon_sheet");
            }

            if (sheet == null)
            {
                Debug.LogWarning("[DragonSpriteLibrary] Missing Resources/Dragons/dragon_sheet.png");
                return System.Array.Empty<Sprite>();
            }

            if (sheet.width < 1000 && sheet.height < 1000)
            {
                Sprite single = Sprite.Create(sheet, new Rect(0, 0, sheet.width, sheet.height), new Vector2(0.5f, 0.25f), 166f);
                Sprite[] singleFrames = { single };
                FramesCache[key] = singleFrames;
                return singleFrames;
            }

            const int cols = 8;
            int rows = (sheet.width == 3200 && sheet.height == 1125) ? 5 : 8;
            int fw = sheet.width / cols;
            int fh = sheet.height / rows;
            int frameCount = (sheet.width == 3200 && sheet.height == 1125)
                ? 40
                : (sheet.width == 3200 && sheet.height == 1800) ? 60 : cols * rows;
            float ppu = fw >= 350 ? 166f : 100f;
            Sprite[] frames = new Sprite[frameCount];

            for (int i = 0; i < frameCount; i++)
            {
                int col = i % cols;
                int rowFromTop = i / cols;
                int rowFromBottom = (rows - 1) - rowFromTop;
                Rect rect = new(col * fw, rowFromBottom * fh, fw, fh);
                frames[i] = Sprite.Create(sheet, rect, new Vector2(0.5f, 0.25f), ppu);
            }

            FramesCache[key] = frames;
            if (!FramesCache.ContainsKey("default") && sheet.name == "dragon_sheet")
                FramesCache["default"] = frames;
            return frames;
        }

        private static Texture2D LoadStreamingTexture(string relativePath)
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, relativePath);
            if (!File.Exists(fullPath)) return null;
            byte[] bytes = File.ReadAllBytes(fullPath);
            Texture2D tex = new(2, 2, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            tex.LoadImage(bytes);
            tex.Apply(false, true);
            return tex;
        }

        public static Sprite GetWhiteSquare()
        {
            if (whiteSquareSprite != null) return whiteSquareSprite;
            Texture2D tex = new(2, 2, TextureFormat.RGBA32, false);
            Color[] px = { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(px);
            tex.Apply(false, true);
            whiteSquareSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            return whiteSquareSprite;
        }

        public static Sprite GetSoftGlow()
        {
            if (softGlowSprite != null) return softGlowSprite;
            const int size = 64;
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Vector2 center = new(size * 0.5f, size * 0.5f);
            float maxR = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / maxR;
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 2.2f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply(false, true);
            softGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return softGlowSprite;
        }

        public static Sprite GetRingSprite()
        {
            if (ringSprite != null) return ringSprite;
            const int size = 128;
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Vector2 center = new(size * 0.5f, size * 0.5f);
            float maxR = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / maxR;
                    float ring = Mathf.Exp(-Mathf.Pow((dist - 0.82f) / 0.1f, 2f));
                    float innerFill = Mathf.Clamp01(1f - dist) * 0.25f;
                    float alpha = Mathf.Clamp01(ring + innerFill);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply(false, true);
            ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return ringSprite;
        }

        public static Sprite GetBubbleSprite()
        {
            if (bubbleSprite != null) return bubbleSprite;
            const int size = 32;
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Vector2 center = new(size * 0.5f, size * 0.5f);
            float maxR = size * 0.48f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / maxR;
                    if (d >= 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float alpha = d <= 0.6f ? 1f : Mathf.SmoothStep(1f, 0f, (d - 0.6f) / 0.4f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply(false, true);
            bubbleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return bubbleSprite;
        }

        public static Sprite GetClashIconSprite()
        {
            if (clashIconSprite != null) return clashIconSprite;
            Texture2D custom = Resources.Load<Texture2D>("Banners/pk_clash_icon");
            if (custom != null)
            {
                clashIconSprite = Sprite.Create(custom, new Rect(0, 0, custom.width, custom.height), new Vector2(0.5f, 0.5f), custom.width);
                return clashIconSprite;
            }
            const int size = 96;
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Vector2 c = new(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new(x - c.x, y - c.y);
                    float dist = p.magnitude / (size * 0.46f);
                    float burst = Mathf.Pow(Mathf.Clamp01(1f - dist), 1.8f) * 0.65f;

                    // Crossed blades (y = x and y = -x diagonals)
                    float d1 = Mathf.Abs(p.x - p.y);
                    float d2 = Mathf.Abs(p.x + p.y);
                    bool inSpan = Mathf.Abs(p.x) < size * 0.34f && Mathf.Abs(p.y) < size * 0.34f;
                    float blade = inSpan && (d1 < 3.6f || d2 < 3.6f) ? 1f : 0f;

                    float alpha = Mathf.Clamp01(burst + blade);
                    Color col = blade > 0.5f
                        ? new Color(1f, 0.96f, 0.65f, alpha)
                        : new Color(1f, 0.35f, 0.12f, alpha);
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply(false, true);
            clashIconSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return clashIconSprite;
        }

        public static Sprite GetThoughtBubbleSprite()
        {
            if (thoughtBubbleSprite != null) return thoughtBubbleSprite;
            const int w = 192;
            const int h = 96;
            Texture2D tex = new(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            // Cloud lobes (cx, cy, rx, ry)
            Vector4[] lobes =
            {
                new(96f, 48f, 64f, 32f),
                new(52f, 46f, 34f, 26f),
                new(140f, 46f, 34f, 26f),
                new(74f, 60f, 36f, 26f),
                new(118f, 60f, 36f, 26f),
                new(76f, 34f, 34f, 22f),
                new(116f, 34f, 34f, 22f)
            };

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float minNorm = 99f;
                    for (int i = 0; i < lobes.Length; i++)
                    {
                        float dx = (x - lobes[i].x) / lobes[i].z;
                        float dy = (y - lobes[i].y) / lobes[i].w;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d < minNorm) minNorm = d;
                    }

                    if (minNorm >= 1.0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (minNorm > 0.90f)
                    {
                        float edgeA = Mathf.SmoothStep(1.0f, 0.90f, minNorm);
                        tex.SetPixel(x, y, new Color(0.82f, 0.85f, 0.92f, edgeA));
                    }
                    else
                    {
                        tex.SetPixel(x, y, new Color(1f, 0.99f, 0.96f, 0.97f));
                    }
                }
            }
            tex.Apply(false, true);
            thoughtBubbleSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 96f);
            return thoughtBubbleSprite;
        }

        public static Sprite GetTopRadiantSprite()
        {
            if (topRadiantSprite != null) return topRadiantSprite;
            const int size = 128;
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Vector2 c = new(size * 0.5f, size * 0.5f);
            float maxR = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c.x;
                    float dy = y - c.y;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) / maxR;
                    if (dist >= 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float angle = Mathf.Atan2(dy, dx);
                    float rays = 0.55f + 0.45f * Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 6f)), 3f);
                    float radial = Mathf.Pow(1f - dist, 1.75f);
                    float core = Mathf.Pow(Mathf.Clamp01(1f - dist * 1.45f), 2f) * 0.65f;
                    float a = Mathf.Clamp01(radial * rays + core);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply(false, true);
            topRadiantSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return topRadiantSprite;
        }
    }
}
