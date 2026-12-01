using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TikTokLiveGame
{
    public enum DragonQualityTier
    {
        Sd = 0,
        Hd = 1,
        Uhd = 2
    }

    public enum BossTitleKind
    {
        None = 0,
        ChienThan = 1,
        DoLong = 2
    }

    public static class DragonSpriteLibrary
    {
        private static readonly Dictionary<string, Sprite[]> FramesCache = new();
        private static readonly Dictionary<DragonElement, Sprite> EmperorBadgeCache = new();
        private static readonly Dictionary<BossTitleKind, Sprite> BossTitleBadgeCache = new();
        private static readonly Dictionary<int, Sprite> TopRankBadgeCache = new();
        private static readonly List<Texture2D> StreamingTexturesToRelease = new();
        private static bool? ultraHdMode;
        private static Sprite whiteSquareSprite;
        private static Sprite softGlowSprite;
        private static Sprite ringSprite;
        private static Sprite bubbleSprite;
        private static Sprite clashIconSprite;
        private static Sprite clashBladeLeftSprite;
        private static Sprite clashBladeRightSprite;
        private static Sprite thoughtBubbleSprite;
        private static Sprite topRadiantSprite;
        private static Sprite flameSprite;
        private static Sprite meteorRockSprite;
        private static Sprite vortexSwirlSprite;
        private static Sprite crystalSpearSprite;
        private static Sprite starFlareSprite;
        private static Sprite crescentSlashSprite;
        private static Texture2D heartIconTex;
        private static Sprite heartIconSprite;
        private static Sprite healPlusSprite;
        private static Sprite expUpArrowSprite;
        private static Texture2D commentIconTex;
        private static Texture2D giftIconTex;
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

        public static bool IsUltraHdMode
        {
            get
            {
                ultraHdMode ??= PlayerPrefs.GetInt("DragonUltraHdMode", 1) == 1;
                return ultraHdMode.Value;
            }
        }

        public static void SetUltraHdMode(bool ultra)
        {
            if (IsUltraHdMode == ultra) return;
            ultraHdMode = ultra;
            PlayerPrefs.SetInt("DragonUltraHdMode", ultra ? 1 : 0);
            PlayerPrefs.Save();
            if (!ultra)
                ReleaseAllUhdCache();
        }

        public static void ReleaseAllUhdCache()
        {
            List<string> uhdKeys = new();
            foreach (string k in FramesCache.Keys)
            {
                if (k.EndsWith("_uhd")) uhdKeys.Add(k);
            }
            for (int i = 0; i < uhdKeys.Count; i++)
                FramesCache.Remove(uhdKeys[i]);

            for (int i = 0; i < StreamingTexturesToRelease.Count; i++)
            {
                if (StreamingTexturesToRelease[i] != null)
                    Object.Destroy(StreamingTexturesToRelease[i]);
            }
            StreamingTexturesToRelease.Clear();
        }

        public static bool UsesCustomTierSheet(string speciesId, int tier = 1)
        {
            if (string.IsNullOrEmpty(speciesId)) return false;
            return FindOwnTierSheet(speciesId, tier, DragonQualityTier.Hd) != null;
        }

        public static float GetRecommendedFps(string speciesId, int tier = 1)
        {
            return 24f;
        }

        private static Texture2D FindOwnTierSheet(string speciesId, int tier, DragonQualityTier quality)
        {
            if (string.IsNullOrEmpty(speciesId)) return null;
            int[] fallbackTiers = { 1, 2, 3 };

            if (quality == DragonQualityTier.Uhd && IsUltraHdMode && tier >= 3)
            {
                Texture2D uhd = LoadStreamingTexture($"DragonsUHD/{speciesId}_tier{tier}.png");
                if (uhd != null) return uhd;
            }

            if (quality == DragonQualityTier.Sd && tier <= 2)
            {
                Texture2D sd = Resources.Load<Texture2D>($"DragonsSD/{speciesId}_tier{tier}");
                if (sd != null) return sd;
                for (int i = 0; i < fallbackTiers.Length; i++)
                {
                    int t = fallbackTiers[i];
                    if (t == tier || t > 2) continue;
                    sd = Resources.Load<Texture2D>($"DragonsSD/{speciesId}_tier{t}");
                    if (sd != null) return sd;
                }
            }

            Texture2D sheet = Resources.Load<Texture2D>($"Dragons/{speciesId}_tier{tier}")
                              ?? LoadStreamingTexture($"Dragons/{speciesId}_tier{tier}.png");
            if (sheet != null) return sheet;

            for (int i = 0; i < fallbackTiers.Length; i++)
            {
                int t = fallbackTiers[i];
                if (t == tier) continue;
                sheet = Resources.Load<Texture2D>($"Dragons/{speciesId}_tier{t}")
                        ?? LoadStreamingTexture($"Dragons/{speciesId}_tier{t}.png");
                if (sheet != null) return sheet;
            }
            return null;
        }

        private static Texture2D FindNewFallbackSheet(string speciesId, DragonQualityTier quality)
        {
            string folder = quality == DragonQualityTier.Sd ? "DragonsSD" : "Dragons";
            if (!string.IsNullOrEmpty(speciesId))
            {
                if (speciesId.StartsWith("hoa_"))
                    return Resources.Load<Texture2D>($"{folder}/hoa_2_tier1") ?? Resources.Load<Texture2D>("Dragons/hoa_2_tier1");
                if (speciesId.StartsWith("phong_"))
                    return Resources.Load<Texture2D>($"{folder}/phong_3_tier2") ?? Resources.Load<Texture2D>("Dragons/phong_3_tier2");
                if (speciesId.StartsWith("loi_"))
                    return Resources.Load<Texture2D>($"{folder}/loi_1_tier1") ?? Resources.Load<Texture2D>("Dragons/loi_1_tier1");
                if (speciesId.StartsWith("dia_"))
                    return Resources.Load<Texture2D>($"{folder}/dia_4_tier1") ?? Resources.Load<Texture2D>("Dragons/dia_4_tier1");
                if (speciesId.StartsWith("thuy_"))
                    return Resources.Load<Texture2D>($"{folder}/thuy_2_tier1") ?? Resources.Load<Texture2D>("Dragons/thuy_2_tier1");
                if (speciesId.StartsWith("quang_"))
                    return Resources.Load<Texture2D>($"{folder}/quang_1_tier1") ?? Resources.Load<Texture2D>("Dragons/quang_1_tier1");
                if (speciesId.StartsWith("am_"))
                    return Resources.Load<Texture2D>($"{folder}/am_2_tier2") ?? Resources.Load<Texture2D>("Dragons/am_2_tier2");
            }
            return Resources.Load<Texture2D>($"{folder}/dia_4_tier1")
                   ?? Resources.Load<Texture2D>("Dragons/dia_4_tier1")
                   ?? Resources.Load<Texture2D>("Dragons/hoa_2_tier1");
        }

        public static Sprite GetEmperorBadge(DragonElement element)
        {
            if (EmperorBadgeCache.TryGetValue(element, out Sprite cached)) return cached;

            string key = element switch
            {
                DragonElement.Hoa => "emperor_hoa",
                DragonElement.Am => "emperor_am",
                DragonElement.Thuy => "emperor_thuy",
                DragonElement.Loi => "emperor_loi",
                DragonElement.Quang => "emperor_quang",
                DragonElement.Dia => "emperor_dia",
                DragonElement.Phong => "emperor_phong",
                _ => null
            };
            if (string.IsNullOrEmpty(key)) return null;

            Texture2D tex = Resources.Load<Texture2D>($"UI/Badges/{key}");
            if (tex == null) return null;

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), Mathf.Max(tex.width, tex.height));
            EmperorBadgeCache[element] = sp;
            return sp;
        }

        public static Sprite GetBossTitleBadge(BossTitleKind kind)
        {
            if (kind == BossTitleKind.None) return null;
            if (BossTitleBadgeCache.TryGetValue(kind, out Sprite cached)) return cached;

            string key = kind switch
            {
                BossTitleKind.ChienThan => "boss_chien_than",
                BossTitleKind.DoLong => "boss_do_long",
                _ => null
            };
            if (string.IsNullOrEmpty(key)) return null;

            Texture2D tex = Resources.Load<Texture2D>($"UI/Badges/{key}");
            if (tex == null) return null;

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), Mathf.Max(tex.width, tex.height));
            BossTitleBadgeCache[kind] = sp;
            return sp;
        }

        public static Sprite GetTopRankBadge(int rank)
        {
            if (rank < 1 || rank > 3) return null;
            if (TopRankBadgeCache.TryGetValue(rank, out Sprite cached)) return cached;

            Texture2D tex = Resources.Load<Texture2D>($"UI/Badges/top_{rank}");
            if (tex == null) return null;

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), Mathf.Max(tex.width, tex.height));
            TopRankBadgeCache[rank] = sp;
            return sp;
        }

        public static Sprite[] GetDragonFrames(string speciesId = null, int tier = 1, DragonQualityTier quality = DragonQualityTier.Hd)
        {
            DragonQualityTier effectiveQ = quality;
            if (effectiveQ == DragonQualityTier.Uhd && (!IsUltraHdMode || tier < 3))
                effectiveQ = DragonQualityTier.Hd;
            if (effectiveQ == DragonQualityTier.Sd && tier >= 3)
                effectiveQ = DragonQualityTier.Hd;

            string qTag = effectiveQ switch
            {
                DragonQualityTier.Uhd => "uhd",
                DragonQualityTier.Sd => "sd",
                _ => "hd"
            };
            string key = string.IsNullOrEmpty(speciesId) ? $"default_{qTag}" : $"{speciesId}_tier{tier}_{qTag}";
            if (FramesCache.TryGetValue(key, out Sprite[] cached)) return cached;

            Texture2D sheet = FindOwnTierSheet(speciesId, tier, effectiveQ) ?? FindNewFallbackSheet(speciesId, effectiveQ);

            if (sheet == null)
            {
                Debug.LogWarning("[DragonSpriteLibrary] Missing new dragon sheets in Resources/Dragons/");
                return System.Array.Empty<Sprite>();
            }

            if (sheet.width < 1000 && sheet.height < 1000)
            {
                Sprite single = Sprite.Create(sheet, new Rect(0, 0, sheet.width, sheet.height), new Vector2(0.5f, 0.25f), 166f);
                Sprite[] singleFrames = { single };
                FramesCache[key] = singleFrames;
                return singleFrames;
            }

            int cols = (sheet.width == 3840 || sheet.width == 4800 || sheet.width == 1920) ? 6 : 8;
            int rows;
            int frameCount;
            if (sheet.width == 1920)
            {
                (rows, frameCount) = sheet.height switch
                {
                    900 => (5, 28),
                    1260 => (7, 40),
                    1440 => (8, 48),
                    1620 => (9, 52),
                    _ => (Mathf.Max(1, sheet.height / 180), Mathf.Max(1, sheet.height / 180) * 6)
                };
            }
            else if (sheet.width == 2560)
            {
                (rows, frameCount) = sheet.height switch
                {
                    720 => (4, 28),
                    900 => (5, 40),
                    1080 => (6, 48),
                    1260 => (7, 52),
                    _ => (Mathf.Max(1, sheet.height / 180), Mathf.Max(1, sheet.height / 180) * 8)
                };
            }
            else if (sheet.width == 3840)
            {
                (rows, frameCount) = sheet.height switch
                {
                    1800 => (5, 28),
                    2520 => (7, 40),
                    2880 => (8, 48),
                    3240 => (9, 52),
                    _ => (Mathf.Max(1, sheet.height / 360), Mathf.Max(1, sheet.height / 360) * 6)
                };
            }
            else if (sheet.width == 4800)
            {
                (rows, frameCount) = sheet.height switch
                {
                    2250 => (5, 28),
                    3150 => (7, 40),
                    3600 => (8, 48),
                    4050 => (9, 52),
                    _ => (Mathf.Max(1, sheet.height / 450), Mathf.Max(1, sheet.height / 450) * 6)
                };
            }
            else
            {
                rows = (sheet.width == 3200 && sheet.height == 900)
                    ? 4
                    : (sheet.width == 3200 && sheet.height == 1125)
                        ? 5
                        : (sheet.width == 3200 && sheet.height == 1350)
                            ? 6
                            : (sheet.width == 3200 && sheet.height == 1575) ? 7 : 8;
                frameCount = (sheet.width == 3200 && sheet.height == 900)
                    ? 28
                    : (sheet.width == 3200 && sheet.height == 1125)
                        ? 40
                        : (sheet.width == 3200 && sheet.height == 1350)
                            ? 48
                            : (sheet.width == 3200 && sheet.height == 1575)
                                ? 52
                                : (sheet.width == 3200 && sheet.height == 1800) ? 60 : cols * rows;
            }
            int fw = sheet.width / cols;
            int fh = sheet.height / rows;
            float ppu = fw >= 300 ? fw * (166f / 400f) : 100f;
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

        public static Sprite[] GetBossActionFrames(string actionName)
        {
            if (string.IsNullOrEmpty(actionName)) return System.Array.Empty<Sprite>();
            string key = $"boss_action_{actionName}";
            if (FramesCache.TryGetValue(key, out Sprite[] cached)) return cached;

            Texture2D sheet = Resources.Load<Texture2D>($"Dragons/{key}");
            if (sheet == null) return System.Array.Empty<Sprite>();

            const int cols = 8;
            const int rows = 6;
            const int frameCount = 48;
            int fw = sheet.width / cols;
            int fh = sheet.height / rows;
            float ppu = fw >= 300 ? fw * (166f / 400f) : 100f;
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
            StreamingTexturesToRelease.Add(tex);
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

        public static Sprite GetClashBladeLeftSprite()
        {
            if (clashBladeLeftSprite != null) return clashBladeLeftSprite;
            Texture2D tex = Resources.Load<Texture2D>("Banners/pk_clash_blade_left");
            if (tex != null)
            {
                clashBladeLeftSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
                return clashBladeLeftSprite;
            }
            return GetClashIconSprite();
        }

        public static Sprite GetClashBladeRightSprite()
        {
            if (clashBladeRightSprite != null) return clashBladeRightSprite;
            Texture2D tex = Resources.Load<Texture2D>("Banners/pk_clash_blade_right");
            if (tex != null)
            {
                clashBladeRightSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
                return clashBladeRightSprite;
            }
            return GetClashIconSprite();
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

        /// <summary>Teardrop roaring flame tongue pointing right (+X) for easy directional rotation.</summary>
        public static Sprite GetFlameSprite()
        {
            if (flameSprite != null) return flameSprite;
            const int w = 128;
            const int h = 96;
            Texture2D tex = new(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < h; y++)
            {
                float ny = (y - h * 0.5f) / (h * 0.46f); // -1..1
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1); // 0 = tail tip, 1 = head/base (or reverse: head at +X)
                    // Put round hot head at u ~ 0.72 and tapered flickering tail toward u = 0
                    float widthProfile = u < 0.72f
                        ? Mathf.Pow(u / 0.72f, 0.75f)
                        : Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((u - 0.72f) / 0.28f, 2f)));
                    float wobble = (Mathf.PerlinNoise(u * 5.5f + 1.7f, ny * 3.2f + 4.1f) - 0.5f) * 0.34f * (1f - u * 0.65f);
                    float dist = Mathf.Abs(ny + wobble * 0.55f) / Mathf.Max(0.04f, widthProfile);
                    float edgeNoise = Mathf.PerlinNoise(u * 9f + 7.3f, (ny + 1f) * 4.5f) * 0.22f * (1f - u * 0.5f);
                    float d = dist + edgeNoise;
                    if (d >= 1f || widthProfile <= 0.02f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - d), 1.35f);
                    // White-yellow hot core near head, orange-red outer tongue
                    float core = Mathf.Clamp01((1f - d * 1.45f) * Mathf.Lerp(0.45f, 1.15f, u));
                    Color outerCol = new(1f, 0.24f, 0.04f, alpha);
                    Color midCol = new(1f, 0.68f, 0.12f, alpha);
                    Color hotCol = new(1f, 0.98f, 0.82f, alpha);
                    Color col = core > 0.55f
                        ? Color.Lerp(midCol, hotCol, (core - 0.55f) / 0.45f)
                        : Color.Lerp(outerCol, midCol, core / 0.55f);
                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply(false, true);
            flameSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.68f, 0.5f), 96f);
            return flameSprite;
        }

        /// <summary>Craggy volcanic meteorite boulder with glowing molten magma veins.</summary>
        public static Sprite GetMeteorRockSprite()
        {
            if (meteorRockSprite != null) return meteorRockSprite;
            const int size = 96;
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Vector2 c = new(size * 0.5f, size * 0.5f);
            float maxR = size * 0.45f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c.x;
                    float dy = y - c.y;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) / maxR;
                    float ang = Mathf.Atan2(dy, dx);
                    // Angular craggy silhouette
                    float n1 = Mathf.PerlinNoise(Mathf.Cos(ang) * 2.1f + 3.1f, Mathf.Sin(ang) * 2.1f + 5.7f);
                    float n2 = Mathf.PerlinNoise(x * 0.09f + 11.2f, y * 0.09f + 2.4f);
                    float boundary = 0.74f + n1 * 0.24f + (n2 - 0.5f) * 0.12f;
                    if (dist >= boundary)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float edgeAa = Mathf.Clamp01((boundary - dist) * 14f);

                    // 3D rocky shading + glowing magma cracks (ridge noise)
                    float light = Mathf.Clamp01(0.55f + (-dx * 0.35f + dy * 0.45f) / maxR + (n2 - 0.5f) * 0.5f);
                    Color darkRock = new(0.20f, 0.13f, 0.10f, 1f);
                    Color litRock = new(0.52f, 0.36f, 0.24f, 1f);
                    Color rock = Color.Lerp(darkRock, litRock, light);

                    float crackNoise = Mathf.Abs(Mathf.PerlinNoise(x * 0.13f + 6.4f, y * 0.13f + 9.1f) - 0.5f);
                    float magma = Mathf.Pow(Mathf.Clamp01(1f - crackNoise * 9.5f), 2f);
                    float rimHeat = Mathf.Pow(Mathf.Clamp01(dist / boundary), 3.2f) * 0.55f;
                    float heat = Mathf.Clamp01(magma + rimHeat);
                    Color lava = Color.Lerp(new Color(1f, 0.35f, 0.05f, 1f), new Color(1f, 0.92f, 0.35f, 1f), magma);
                    Color finalCol = Color.Lerp(rock, lava, heat);
                    finalCol.a = edgeAa;
                    tex.SetPixel(x, y, finalCol);
                }
            }
            tex.Apply(false, true);
            meteorRockSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return meteorRockSprite;
        }

        /// <summary>4-arm logarithmic spiral cyclone / vortex shuriken.</summary>
        public static Sprite GetVortexSwirlSprite()
        {
            if (vortexSwirlSprite != null) return vortexSwirlSprite;
            const int size = 128;
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Vector2 c = new(size * 0.5f, size * 0.5f);
            float maxR = size * 0.48f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c.x;
                    float dy = y - c.y;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / maxR;
                    if (r >= 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float ang = Mathf.Atan2(dy, dx);
                    float spiral = ang + r * 5.2f;
                    float arms = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(spiral * 4f), 3.2f);
                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.52f) / 0.28f, 2f));
                    float eye = Mathf.Exp(-Mathf.Pow((r - 0.22f) / 0.08f, 2f)) * 0.7f;
                    float fadeOut = Mathf.Pow(1f - r, 0.75f);
                    float a = Mathf.Clamp01((arms * ring * 1.25f + eye) * fadeOut);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply(false, true);
            vortexSwirlSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return vortexSwirlSprite;
        }

        /// <summary>Sharp diamond-faceted ice/water crystal spear pointing right (+X).</summary>
        public static Sprite GetCrystalSpearSprite()
        {
            if (crystalSpearSprite != null) return crystalSpearSprite;
            const int w = 128;
            const int h = 48;
            Texture2D tex = new(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < h; y++)
            {
                float ny = Mathf.Abs(y - h * 0.5f) / (h * 0.46f);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    // Diamond lance: widest at u = 0.62, sharp tip at u = 1.0, tapered tail at u = 0
                    float halfW = u < 0.62f
                        ? Mathf.Pow(u / 0.62f, 1.15f) * 0.72f
                        : (1f - (u - 0.62f) / 0.38f) * 0.72f;
                    // Add side barbs near u = 0.58
                    float barb = Mathf.Exp(-Mathf.Pow((u - 0.56f) / 0.07f, 2f)) * 0.26f;
                    halfW += barb;
                    if (ny >= halfW || halfW <= 0.01f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float d = ny / halfW;
                    float spine = Mathf.Pow(Mathf.Clamp01(1f - d * 2.2f), 1.6f);
                    float edge = Mathf.Clamp01((1f - d) * 6f);
                    float a = Mathf.Clamp01(edge * Mathf.Lerp(0.45f, 1f, Mathf.Sqrt(u)));
                    Color facet = Color.Lerp(new Color(0.55f, 0.90f, 1f, a), Color.white.WithAlpha(a), spine * 0.85f);
                    facet.a = a;
                    tex.SetPixel(x, y, facet);
                }
            }
            tex.Apply(false, true);
            crystalSpearSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.62f, 0.5f), 96f);
            return crystalSpearSprite;
        }

        /// <summary>4-point divine star flare with diagonal sub-rays.</summary>
        public static Sprite GetStarFlareSprite()
        {
            if (starFlareSprite != null) return starFlareSprite;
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
                    float nx = Mathf.Abs(x - c.x) / maxR;
                    float ny = Mathf.Abs(y - c.y) / maxR;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r >= 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float mainCross = Mathf.Exp(-ny * 14f) * Mathf.Pow(1f - nx, 1.6f)
                                    + Mathf.Exp(-nx * 14f) * Mathf.Pow(1f - ny, 1.6f);
                    float diag = Mathf.Abs(nx - ny);
                    float subCross = Mathf.Exp(-diag * 16f) * Mathf.Pow(Mathf.Clamp01(1f - r * 1.35f), 2f) * 0.65f;
                    float core = Mathf.Pow(Mathf.Clamp01(1f - r * 2.2f), 2f);
                    float a = Mathf.Clamp01(mainCross + subCross + core);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply(false, true);
            starFlareSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return starFlareSprite;
        }

        /// <summary>Sharp crescent blade facing right (+X) for wind & dark slashes.</summary>
        public static Sprite GetCrescentSlashSprite()
        {
            if (crescentSlashSprite != null) return crescentSlashSprite;
            const int size = 128;
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Vector2 outerC = new(size * 0.42f, size * 0.5f);
            Vector2 innerC = new(size * 0.24f, size * 0.5f);
            float outerR = size * 0.46f;
            float innerR = size * 0.44f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dOut = Vector2.Distance(new Vector2(x, y), outerC) / outerR;
                    float dIn = Vector2.Distance(new Vector2(x, y), innerC) / innerR;
                    if (dOut >= 1f || dIn <= 1f || x < size * 0.28f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float outerFade = Mathf.Clamp01((1f - dOut) * 9f);
                    float innerFade = Mathf.Clamp01((dIn - 1f) * 7f);
                    float spine = Mathf.Clamp01(1f - Mathf.Abs(dOut - 0.92f) * 11f);
                    float a = Mathf.Clamp01(outerFade * innerFade);
                    Color col = Color.Lerp(new Color(1f, 1f, 1f, a * 0.85f), new Color(1f, 1f, 1f, a), spine);
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply(false, true);
            crescentSlashSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.55f, 0.5f), size);
            return crescentSlashSprite;
        }

        /// <summary>Glossy ruby-red heart icon texture for UI labels.</summary>
        public static Texture2D GetHeartIconTexture()
        {
            if (heartIconTex != null) return heartIconTex;
            const int size = 64;
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            static float HeartField(float nx, float ny)
            {
                float a = nx * nx + ny * ny - 1f;
                return a * a * a - nx * nx * ny * ny * ny;
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // 2x2 supersample on implicit heart curve for clean anti-aliased silhouette
                    int inside = 0;
                    int rimInside = 0;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float px = (x + 0.25f + sx * 0.5f - size * 0.5f) / (size * 0.38f);
                            float py = (y + 0.25f + sy * 0.5f - size * 0.45f) / (size * 0.38f);
                            if (HeartField(px, py) <= 0f) inside++;
                            if (HeartField(px * 0.90f, py * 0.90f) <= 0f) rimInside++;
                        }
                    }

                    if (inside == 0 && rimInside == 0)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float nx = (x - size * 0.5f) / (size * 0.38f);
                    float ny = (y - size * 0.45f) / (size * 0.38f);
                    float fillCov = inside * 0.25f;
                    float outerCov = rimInside * 0.25f;

                    Color bodyTop = new(1f, 0.24f, 0.42f, 1f);
                    Color bodyBot = new(0.80f, 0.06f, 0.20f, 1f);
                    Color body = Color.Lerp(bodyBot, bodyTop, Mathf.Clamp01((ny + 1f) * 0.48f));

                    // Glossy highlight on upper-left lobe
                    float hlDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.42f, 0.52f));
                    float gloss = Mathf.Pow(Mathf.Clamp01(1f - hlDist / 0.42f), 2f) * 0.78f;
                    body = Color.Lerp(body, Color.white, gloss);

                    Color outline = new(1f, 0.85f, 0.55f, 1f);
                    Color rgb = Color.Lerp(outline, body, fillCov);
                    rgb.a = Mathf.Clamp01(Mathf.Max(fillCov, outerCov * 0.95f));
                    tex.SetPixel(x, y, rgb);
                }
            }
            tex.Apply(false, true);
            heartIconTex = tex;
            return heartIconTex;
        }

        public static Sprite GetHeartIconSprite()
        {
            if (heartIconSprite != null) return heartIconSprite;
            Texture2D tex = GetHeartIconTexture();
            heartIconSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
            return heartIconSprite;
        }

        /// <summary>Glossy emerald-green "+" healing icon sprite for SK recovery rain.</summary>
        public static Sprite GetHealPlusSprite()
        {
            if (healPlusSprite != null) return healPlusSprite;
            const int size = 64;
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            const float halfArmLen = 0.72f;
            const float halfThick = 0.25f;
            const float rimPad = 0.09f;

            static bool InPlus(float nx, float ny, float pad)
            {
                float ax = Mathf.Abs(nx);
                float ay = Mathf.Abs(ny);
                bool horiz = ax <= halfArmLen + pad && ay <= halfThick + pad;
                bool vert = ay <= halfArmLen + pad && ax <= halfThick + pad;
                return horiz || vert;
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int inside = 0;
                    int rimInside = 0;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float px = (x + 0.25f + sx * 0.5f - size * 0.5f) / (size * 0.42f);
                            float py = (y + 0.25f + sy * 0.5f - size * 0.5f) / (size * 0.42f);
                            if (InPlus(px, py, 0f)) inside++;
                            if (InPlus(px, py, rimPad)) rimInside++;
                        }
                    }

                    if (inside == 0 && rimInside == 0)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float nx = (x - size * 0.5f) / (size * 0.42f);
                    float ny = (y - size * 0.5f) / (size * 0.42f);
                    float fillCov = inside * 0.25f;
                    float outerCov = rimInside * 0.25f;

                    Color bodyTop = new(0.32f, 1f, 0.58f, 1f);
                    Color bodyBot = new(0.08f, 0.72f, 0.36f, 1f);
                    Color body = Color.Lerp(bodyBot, bodyTop, Mathf.Clamp01((ny + 1f) * 0.5f));
                    float gloss = Mathf.Pow(Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.12f, 0.35f)) / 0.55f), 2f) * 0.55f;
                    body = Color.Lerp(body, Color.white, gloss);

                    Color outline = new(0.88f, 1f, 0.92f, 1f);
                    Color rgb = Color.Lerp(outline, body, fillCov);
                    rgb.a = Mathf.Clamp01(Mathf.Max(fillCov, outerCov * 0.95f));
                    tex.SetPixel(x, y, rgb);
                }
            }
            tex.Apply(false, true);
            healPlusSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return healPlusSprite;
        }

        /// <summary>Glossy green upward-pointing arrow sprite for EXP rain.</summary>
        public static Sprite GetExpUpArrowSprite()
        {
            if (expUpArrowSprite != null) return expUpArrowSprite;
            const int size = 64;
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            static bool InUpArrow(float nx, float ny, float pad)
            {
                float ax = Mathf.Abs(nx);
                // Arrow head: ny in [-0.05..0.82], triangular taper to tip at ny = 0.82
                bool inHead = ny >= -0.05f - pad && ny <= 0.82f + pad &&
                              ax <= Mathf.Max(0f, (0.82f + pad - ny) * 0.82f);
                // Arrow shaft: ny in [-0.78..-0.02], half-width 0.24
                bool inShaft = ny >= -0.78f - pad && ny <= -0.02f + pad && ax <= 0.24f + pad;
                return inHead || inShaft;
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int inside = 0;
                    int rimInside = 0;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float px = (x + 0.25f + sx * 0.5f - size * 0.5f) / (size * 0.44f);
                            float py = (y + 0.25f + sy * 0.5f - size * 0.5f) / (size * 0.44f);
                            if (InUpArrow(px, py, 0f)) inside++;
                            if (InUpArrow(px, py, 0.08f)) rimInside++;
                        }
                    }

                    if (inside == 0 && rimInside == 0)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float nx = (x - size * 0.5f) / (size * 0.44f);
                    float ny = (y - size * 0.5f) / (size * 0.44f);
                    float fillCov = inside * 0.25f;
                    float outerCov = rimInside * 0.25f;

                    Color bodyTop = new(0.38f, 1f, 0.45f, 1f);
                    Color bodyBot = new(0.08f, 0.72f, 0.22f, 1f);
                    Color body = Color.Lerp(bodyBot, bodyTop, Mathf.Clamp01((ny + 0.8f) * 0.62f));
                    float gloss = Mathf.Pow(Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.12f, 0.35f)) / 0.55f), 2f) * 0.52f;
                    body = Color.Lerp(body, Color.white, gloss);

                    Color outline = new(0.88f, 1f, 0.90f, 1f);
                    Color rgb = Color.Lerp(outline, body, fillCov);
                    rgb.a = Mathf.Clamp01(Mathf.Max(fillCov, outerCov * 0.95f));
                    tex.SetPixel(x, y, rgb);
                }
            }
            tex.Apply(false, true);
            expUpArrowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return expUpArrowSprite;
        }

        /// <summary>Glossy sky-blue speech bubble icon with 3 white dots for chat command rows.</summary>
        public static Texture2D GetCommentIconTexture()
        {
            if (commentIconTex != null) return commentIconTex;
            const int size = 64;
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            static float SegDistSq(Vector2 p, Vector2 a, Vector2 b)
            {
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                return (p - (a + ab * t)).sqrMagnitude;
            }

            static float TriSdf(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
            {
                float d = Mathf.Min(Mathf.Min(SegDistSq(p, a, b), SegDistSq(p, b, c)), SegDistSq(p, c, a));
                float s1 = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
                float s2 = (c.x - b.x) * (p.y - b.y) - (c.y - b.y) * (p.x - b.x);
                float s3 = (a.x - c.x) * (p.y - c.y) - (a.y - c.y) * (p.x - c.x);
                bool inside = (s1 >= 0f && s2 >= 0f && s3 >= 0f) || (s1 <= 0f && s2 <= 0f && s3 <= 0f);
                return (inside ? -1f : 1f) * Mathf.Sqrt(d);
            }

            static float BubbleSdf(float px, float py)
            {
                Vector2 q = new(Mathf.Abs(px) - 0.56f, Mathf.Abs(py - 0.14f) - 0.36f);
                float dBox = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - 0.34f;
                float dTail = TriSdf(new Vector2(px, py),
                    new Vector2(-0.50f, -0.40f),
                    new Vector2(-0.72f, -0.88f),
                    new Vector2(-0.10f, -0.50f)) - 0.04f;
                return Mathf.Min(dBox, dTail);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int inside = 0;
                    int rimInside = 0;
                    int dotInside = 0;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float px = (x + 0.25f + sx * 0.5f - size * 0.5f) / (size * 0.40f);
                            float py = (y + 0.25f + sy * 0.5f - size * 0.5f) / (size * 0.40f);
                            float d = BubbleSdf(px, py);
                            if (d <= 0f) inside++;
                            if (d <= 0.11f) rimInside++;

                            float dDot = Mathf.Min(
                                Vector2.Distance(new Vector2(px, py), new Vector2(-0.44f, 0.14f)),
                                Mathf.Min(
                                    Vector2.Distance(new Vector2(px, py), new Vector2(0f, 0.14f)),
                                    Vector2.Distance(new Vector2(px, py), new Vector2(0.44f, 0.14f))));
                            if (dDot <= 0.135f) dotInside++;
                        }
                    }

                    if (inside == 0 && rimInside == 0)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float ny = (y - size * 0.5f) / (size * 0.40f);
                    float fillCov = inside * 0.25f;
                    float outerCov = rimInside * 0.25f;
                    float dotCov = dotInside * 0.25f;

                    Color bodyTop = new(0.32f, 0.86f, 1f, 1f);
                    Color bodyBot = new(0.08f, 0.48f, 0.95f, 1f);
                    Color body = Color.Lerp(bodyBot, bodyTop, Mathf.Clamp01((ny + 0.6f) * 0.7f));
                    body = Color.Lerp(body, Color.white, dotCov);

                    Color outline = new(1f, 0.90f, 0.55f, 1f);
                    Color rgb = Color.Lerp(outline, body, fillCov);
                    rgb.a = Mathf.Clamp01(Mathf.Max(fillCov, outerCov * 0.95f));
                    tex.SetPixel(x, y, rgb);
                }
            }
            tex.Apply(false, true);
            commentIconTex = tex;
            return commentIconTex;
        }

        /// <summary>Glossy magenta-red gift box icon with golden ribbon and bow.</summary>
        public static Texture2D GetGiftIconTexture()
        {
            if (giftIconTex != null) return giftIconTex;
            const int size = 64;
            Texture2D tex = new(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            static float BoxSdf(Vector2 p, Vector2 c, Vector2 b, float r)
            {
                Vector2 q = new(Mathf.Abs(p.x - c.x) - b.x, Mathf.Abs(p.y - c.y) - b.y);
                return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
            }

            static float RingLoopSdf(Vector2 p, Vector2 c, float radius, float thick)
            {
                return Mathf.Abs(Vector2.Distance(p, c) - radius) - thick;
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int inside = 0;
                    int rimInside = 0;
                    int ribbonInside = 0;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float px = (x + 0.25f + sx * 0.5f - size * 0.5f) / (size * 0.40f);
                            float py = (y + 0.25f + sy * 0.5f - size * 0.5f) / (size * 0.40f);
                            Vector2 p = new(px, py);

                            float dBase = BoxSdf(p, new Vector2(0f, -0.28f), new Vector2(0.58f, 0.44f), 0.10f);
                            float dLid = BoxSdf(p, new Vector2(0f, 0.22f), new Vector2(0.68f, 0.12f), 0.08f);
                            float dBowL = RingLoopSdf(p, new Vector2(-0.26f, 0.56f), 0.20f, 0.09f);
                            float dBowR = RingLoopSdf(p, new Vector2(0.26f, 0.56f), 0.20f, 0.09f);
                            float dShape = Mathf.Min(Mathf.Min(dBase, dLid), Mathf.Min(dBowL, dBowR));

                            if (dShape <= 0f) inside++;
                            if (dShape <= 0.10f) rimInside++;

                            bool onVertRibbon = Mathf.Abs(px) <= 0.16f && py >= -0.80f && py <= 0.40f;
                            bool onHorizRibbon = Mathf.Abs(py - 0.22f) <= 0.08f && Mathf.Abs(px) <= 0.76f;
                            bool onBow = dBowL <= 0.02f || dBowR <= 0.02f;
                            if (dShape <= 0f && (onVertRibbon || onHorizRibbon || onBow))
                                ribbonInside++;
                        }
                    }

                    if (inside == 0 && rimInside == 0)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float ny = (y - size * 0.5f) / (size * 0.40f);
                    float fillCov = inside * 0.25f;
                    float outerCov = rimInside * 0.25f;
                    float ribCov = ribbonInside * 0.25f;

                    Color boxTop = new(1f, 0.30f, 0.62f, 1f);
                    Color boxBot = new(0.72f, 0.08f, 0.38f, 1f);
                    Color boxCol = Color.Lerp(boxBot, boxTop, Mathf.Clamp01((ny + 0.8f) * 0.65f));
                    Color goldRibbon = Color.Lerp(new Color(1f, 0.72f, 0.12f, 1f), new Color(1f, 0.96f, 0.55f, 1f), Mathf.Clamp01((ny + 0.5f) * 0.7f));
                    Color body = Color.Lerp(boxCol, goldRibbon, ribCov);

                    Color outline = new(1f, 0.90f, 0.50f, 1f);
                    Color rgb = Color.Lerp(outline, body, fillCov);
                    rgb.a = Mathf.Clamp01(Mathf.Max(fillCov, outerCov * 0.95f));
                    tex.SetPixel(x, y, rgb);
                }
            }
            tex.Apply(false, true);
            giftIconTex = tex;
            return giftIconTex;
        }
    }
}
