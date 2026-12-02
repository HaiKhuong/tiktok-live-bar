using System;
using System.IO;
using UnityEngine;

namespace TikTokLiveGame
{
    public sealed class DragonMapBuilder : MonoBehaviour
    {
        public const bool UseMergedSingleMap = false;
        private const string MergedMapFileName = "world_map_v3.jpg";

        public const int GridCols = 6;
        public const int GridRows = 4;
        public const float TileWidth = 50.16f / GridCols;
        public const float TileHeight = 28.215f / GridRows;

        private const int TilePxW = 256;
        private const int TilePxH = 216;
        private const int WorldPxW = GridCols * TilePxW; // 1536
        private const int WorldPxH = GridRows * TilePxH; // 864

        public Rect WorldBounds { get; private set; }
        public DragonMapTerrain Terrain { get; private set; }

        public void Build()
        {
            Shader unlitShader = Shader.Find("Unlit/Texture") ?? Shader.Find("Sprites/Default");
            string mapDir = Path.Combine(Application.streamingAssetsPath, "Map");

            if (!UseMergedSingleMap || !TryBuildMergedSingleMap(mapDir, unlitShader))
                BuildLegacyTiledMap(mapDir, unlitShader);

            Terrain = new DragonMapTerrain(WorldBounds);
        }

        private bool TryBuildMergedSingleMap(string mapDir, Shader unlitShader)
        {
            string path = Path.Combine(mapDir, MergedMapFileName);
            if (!File.Exists(path)) return false;

            byte[] data = File.ReadAllBytes(path);
            Texture2D tex = new(2, 2, TextureFormat.RGB24, true)
            {
                name = MergedMapFileName,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            if (!tex.LoadImage(data, true))
            {
                Destroy(tex);
                return false;
            }

            float totalW = GridCols * TileWidth;
            float totalH = totalW * (tex.height / (float)Mathf.Max(1, tex.width));
            WorldBounds = new Rect(-totalW * 0.5f, -totalH * 0.5f, totalW, totalH);

            GameObject mapObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            mapObj.name = "WorldMapSingle";
            mapObj.transform.SetParent(transform, false);
            Destroy(mapObj.GetComponent<Collider>());
            mapObj.transform.localPosition = new Vector3(0f, 0f, 2f);
            mapObj.transform.localScale = new Vector3(totalW, totalH, 1f);

            Renderer rend = mapObj.GetComponent<Renderer>();
            rend.sharedMaterial = new Material(unlitShader) { mainTexture = tex };
            return true;
        }

        private void BuildLegacyTiledMap(string mapDir, Shader unlitShader)
        {
            float totalW = GridCols * TileWidth;
            float totalH = GridRows * TileHeight;
            WorldBounds = new Rect(-totalW * 0.5f, -totalH * 0.5f, totalW, totalH);

            Color32[] fallbackCanvas = null;

            for (int row = 0; row < GridRows; row++)
            {
                for (int col = 0; col < GridCols; col++)
                {
                    Texture2D tex = LoadTileTexture(mapDir, row, col);
                    if (tex == null)
                    {
                        fallbackCanvas ??= GeneratePixelCitadelCanvas();
                        tex = SliceTile(fallbackCanvas, col, row);
                    }

                    GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    tile.name = $"MapTile_{row}_{col}";
                    tile.transform.SetParent(transform, false);
                    Destroy(tile.GetComponent<Collider>());

                    float x = WorldBounds.xMin + (col + 0.5f) * TileWidth;
                    float y = WorldBounds.yMax - (row + 0.5f) * TileHeight;
                    tile.transform.localPosition = new Vector3(x, y, 2f);
                    tile.transform.localScale = new Vector3(TileWidth + 0.02f, TileHeight + 0.02f, 1f);

                    Renderer rend = tile.GetComponent<Renderer>();
                    Material mat = new(unlitShader) { mainTexture = tex };
                    rend.sharedMaterial = mat;
                }
            }
        }

        private static Texture2D LoadTileTexture(string mapDir, int row, int col)
        {
            string fileName = $"r{row + 1:00}_c{col + 1:00}.jpg";
            string path = Path.Combine(mapDir, fileName);
            if (!File.Exists(path)) return null;

            byte[] data = File.ReadAllBytes(path);
            Texture2D tex = new(2, 2, TextureFormat.RGB24, true)
            {
                name = fileName,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            if (!tex.LoadImage(data, true))
            {
                Destroy(tex);
                return null;
            }
            return tex;
        }

        private static Texture2D SliceTile(Color32[] worldPixels, int col, int row)
        {
            // row=0 is top of world (yMax), Texture2D y=0 is bottom
            int startX = col * TilePxW;
            int startY = (GridRows - 1 - row) * TilePxH;

            Texture2D tex = new(TilePxW, TilePxH, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };

            Color32[] block = new Color32[TilePxW * TilePxH];
            for (int y = 0; y < TilePxH; y++)
            {
                Array.Copy(worldPixels, (startY + y) * WorldPxW + startX, block, y * TilePxW, TilePxW);
            }
            tex.SetPixels32(block);
            tex.Apply(false, true);
            return tex;
        }

        private static Color32[] GeneratePixelCitadelCanvas()
        {
            Color32[] px = new Color32[WorldPxW * WorldPxH];
            int cx = WorldPxW / 2;
            int cy = WorldPxH / 2;

            // Palette
            Color32 grassDark = new(34, 92, 52, 255);
            Color32 grassMid = new(48, 122, 66, 255);
            Color32 grassLight = new(70, 152, 78, 255);
            Color32 grassHighlight = new(96, 178, 92, 255);

            Color32 stoneDark = new(54, 58, 74, 255);
            Color32 stoneMid = new(78, 84, 104, 255);
            Color32 stoneLight = new(106, 114, 138, 255);
            Color32 stoneRim = new(136, 146, 172, 255);
            Color32 goldTrim = new(218, 172, 62, 255);
            Color32 goldBright = new(248, 214, 102, 255);

            Color32 basaltDark = new(36, 28, 34, 255);
            Color32 basaltMid = new(54, 42, 48, 255);
            Color32 lavaCore = new(252, 198, 64, 255);
            Color32 lavaMid = new(238, 98, 34, 255);
            Color32 lavaEdge = new(156, 42, 28, 255);

            Color32 waterDeep = new(24, 68, 128, 255);
            Color32 waterMid = new(38, 106, 176, 255);
            Color32 waterFoam = new(142, 214, 248, 255);
            Color32 frostGround = new(166, 210, 232, 255);
            Color32 frostShadow = new(124, 172, 204, 255);

            Color32 thunderDark = new(44, 38, 72, 255);
            Color32 thunderMid = new(66, 56, 102, 255);
            Color32 crystalGlow = new(104, 226, 252, 255);

            // Pass 1: Base terrain, biomes, central citadel courtyard, and cardinal roads
            for (int y = 0; y < WorldPxH; y++)
            {
                for (int x = 0; x < WorldPxW; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float n = ValueNoise(x * 0.032f, y * 0.032f);
                    float fine = ValueNoise(x * 0.14f + 17f, y * 0.14f + 31f);
                    float warpDist = dist + (n - 0.5f) * 34f;

                    bool onRoadH = Mathf.Abs(dy + (n - 0.5f) * 8f) < 26f && Mathf.Abs(dx) < 520f;
                    bool onRoadV = Mathf.Abs(dx + (n - 0.5f) * 8f) < 26f && Mathf.Abs(dy) < 320f;
                    bool inArena = warpDist < 178f;
                    bool onArenaRing = warpDist >= 166f && warpDist < 182f;

                    Color32 col;
                    if (inArena || onRoadH || onRoadV)
                    {
                        // Pixel-art cobblestone grid (12x12 px blocks)
                        int bx = x / 12;
                        int by = y / 12;
                        int lx = x % 12;
                        int ly = y % 12;
                        int stagger = (by & 1) == 1 ? 6 : 0;
                        int sx = (x + stagger) % 12;
                        bool isMortar = sx == 0 || ly == 0;
                        bool isHighlight = (sx == 1 || ly == 11) && !isMortar;
                        uint cellHash = Hash2D(bx + stagger / 6, by);

                        if (onArenaRing)
                        {
                            col = (Mathf.Abs(warpDist - 174f) < 3f) ? goldTrim : stoneRim;
                        }
                        else if (isMortar)
                        {
                            col = stoneDark;
                        }
                        else if (isHighlight)
                        {
                            col = (cellHash % 5 == 0) ? stoneRim : stoneLight;
                        }
                        else
                        {
                            col = (cellHash % 3 == 0) ? stoneLight : stoneMid;
                            if (fine > 0.78f && (cellHash % 4 == 0)) col = grassDark; // subtle moss
                        }

                        // Central Dragon Emblem inlays
                        if (dist < 62f)
                        {
                            if (Mathf.Abs(dist - 54f) < 3.2f || Mathf.Abs(dist - 28f) < 2.5f)
                                col = goldTrim;
                            else if (dist < 14f)
                                col = dist < 7f ? goldBright : goldTrim;
                            else if ((Mathf.Abs(dx) < 3f || Mathf.Abs(dy) < 3f) && dist > 14f && dist < 54f)
                                col = goldTrim;
                        }
                    }
                    else
                    {
                        // Determine 4 corner elemental biomes
                        bool left = x < cx;
                        bool top = y >= cy; // yMax is top

                        float cornerWeight = Mathf.Clamp01((warpDist - 230f) / 150f);
                        if (left && top && cornerWeight > 0.35f)
                        {
                            // Top-Left: Volcanic / Fire biome
                            float lavaPattern = ValueNoise(x * 0.045f + 5f, y * 0.045f + 9f);
                            if (cornerWeight > 0.65f && lavaPattern > 0.66f)
                            {
                                col = lavaPattern > 0.78f ? lavaCore : lavaPattern > 0.71f ? lavaMid : lavaEdge;
                            }
                            else
                            {
                                col = fine > 0.58f ? basaltMid : basaltDark;
                                if (lavaPattern > 0.60f && fine > 0.65f) col = lavaEdge;
                            }
                        }
                        else if (!left && top && cornerWeight > 0.35f)
                        {
                            // Top-Right: Frost / Water biome
                            float lakeNoise = ValueNoise(x * 0.038f + 12f, y * 0.038f + 4f);
                            if (cornerWeight > 0.60f && lakeNoise > 0.52f)
                            {
                                bool wave = ((x + y * 2) % 19 == 0) && fine > 0.55f;
                                col = lakeNoise < 0.56f ? waterFoam : wave ? waterFoam : (fine > 0.5f ? waterMid : waterDeep);
                            }
                            else
                            {
                                col = fine > 0.55f ? frostGround : frostShadow;
                            }
                        }
                        else if (!left && !top && cornerWeight > 0.35f)
                        {
                            // Bottom-Right: Thunder / Arcane Highland
                            col = fine > 0.56f ? thunderMid : thunderDark;
                            if (fine > 0.87f && (Hash2D(x / 3, y / 3) % 7 == 0))
                                col = crystalGlow;
                        }
                        else
                        {
                            // Lush Emerald Meadow (Bottom-Left + midlands)
                            float meadow = n * 0.65f + fine * 0.35f;
                            col = meadow > 0.72f ? grassHighlight
                                : meadow > 0.50f ? grassLight
                                : meadow > 0.28f ? grassMid
                                : grassDark;

                            // Tiny pixel flowers / clover
                            if ((x % 2 == 0) && (y % 2 == 0) && fine > 0.86f)
                            {
                                uint fh = Hash2D(x / 2, y / 2);
                                if (fh % 11 == 0) col = new Color32(246, 224, 94, 255);
                                else if (fh % 17 == 0) col = new Color32(238, 128, 152, 255);
                            }
                        }
                    }

                    px[y * WorldPxW + x] = col;
                }
            }

            // Pass 2: Pixel-art props (torches/braziers around arena, trees in meadow, crystals in thunder, rocks)
            DrawArenaBraziers(px, cx, cy);
            DrawBiomeProps(px, cx, cy);

            return px;
        }

        private static void DrawArenaBraziers(Color32[] px, int cx, int cy)
        {
            int[] offsets = { -186, 186 };
            for (int i = 0; i < offsets.Length; i++)
            {
                DrawPixelBrazier(px, cx + offsets[i], cy + 42);
                DrawPixelBrazier(px, cx + offsets[i], cy - 42);
                DrawPixelBrazier(px, cx + 42, cy + offsets[i]);
                DrawPixelBrazier(px, cx - 42, cy + offsets[i]);
            }
        }

        private static void DrawPixelBrazier(Color32[] px, int bx, int by)
        {
            Color32 baseDark = new(44, 46, 58, 255);
            Color32 baseMid = new(94, 100, 118, 255);
            Color32 fireOuter = new(236, 92, 28, 255);
            Color32 fireInner = new(254, 214, 78, 255);

            DrawDisk(px, bx, by - 3, 6, new Color32(20, 22, 30, 140));
            DrawRect(px, bx - 4, by - 4, 8, 6, baseDark);
            DrawRect(px, bx - 3, by - 3, 6, 4, baseMid);
            DrawDisk(px, bx, by + 3, 4, fireOuter);
            DrawDisk(px, bx, by + 4, 2, fireInner);
        }

        private static void DrawBiomeProps(Color32[] px, int cx, int cy)
        {
            for (int gy = 36; gy < WorldPxH - 36; gy += 48)
            {
                for (int gx = 36; gx < WorldPxW - 36; gx += 48)
                {
                    uint h = Hash2D(gx, gy);
                    int ox = gx + (int)(h % 21) - 10;
                    int oy = gy + (int)((h >> 5) % 21) - 10;
                    float dist = Vector2.Distance(new Vector2(ox, oy), new Vector2(cx, cy));
                    if (dist < 230f) continue;
                    if (Mathf.Abs(ox - cx) < 42 || Mathf.Abs(oy - cy) < 42) continue;

                    bool left = ox < cx;
                    bool top = oy >= cy;

                    if (left && !top && (h % 3 != 0))
                    {
                        DrawPixelTree(px, ox, oy);
                    }
                    else if (!left && !top && (h % 4 == 0))
                    {
                        DrawPixelCrystal(px, ox, oy, new Color32(96, 224, 252, 255), new Color32(196, 246, 255, 255));
                    }
                    else if (!left && top && (h % 4 == 0))
                    {
                        DrawPixelCrystal(px, ox, oy, new Color32(124, 198, 244, 255), new Color32(226, 248, 255, 255));
                    }
                    else if (h % 5 == 0)
                    {
                        DrawPixelRock(px, ox, oy, left && top);
                    }
                }
            }
        }

        private static void DrawPixelTree(Color32[] px, int tx, int ty)
        {
            Color32 shadow = new(24, 62, 36, 255);
            Color32 trunk = new(96, 62, 38, 255);
            Color32 leafDark = new(28, 88, 46, 255);
            Color32 leafMid = new(48, 128, 62, 255);
            Color32 leafLight = new(82, 168, 86, 255);

            DrawDisk(px, tx + 2, ty - 7, 9, shadow);
            DrawRect(px, tx - 2, ty - 7, 4, 7, trunk);
            DrawDisk(px, tx, ty + 2, 10, leafDark);
            DrawDisk(px, tx - 2, ty + 4, 8, leafMid);
            DrawDisk(px, tx - 3, ty + 6, 4, leafLight);
        }

        private static void DrawPixelCrystal(Color32[] px, int x, int y, Color32 body, Color32 tip)
        {
            for (int dy = -6; dy <= 7; dy++)
            {
                int halfW = dy < 0 ? 4 : Mathf.Max(1, 4 - dy / 2);
                for (int dx = -halfW; dx <= halfW; dx++)
                {
                    SetPx(px, x + dx, y + dy, dy >= 3 || dx == -halfW + 1 ? tip : body);
                }
            }
        }

        private static void DrawPixelRock(Color32[] px, int x, int y, bool dark)
        {
            Color32 cDark = dark ? new Color32(34, 26, 32, 255) : new Color32(58, 64, 76, 255);
            Color32 cLight = dark ? new Color32(74, 58, 62, 255) : new Color32(114, 122, 138, 255);
            DrawDisk(px, x, y, 6, cDark);
            DrawDisk(px, x - 1, y + 1, 4, cLight);
        }

        private static void DrawDisk(Color32[] px, int cx, int cy, int r, Color32 col)
        {
            int r2 = r * r;
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy <= r2)
                        SetPx(px, cx + dx, cy + dy, col);
                }
            }
        }

        private static void DrawRect(Color32[] px, int x, int y, int w, int h, Color32 col)
        {
            for (int dy = 0; dy < h; dy++)
                for (int dx = 0; dx < w; dx++)
                    SetPx(px, x + dx, y + dy, col);
        }

        private static void SetPx(Color32[] px, int x, int y, Color32 col)
        {
            if ((uint)x >= WorldPxW || (uint)y >= WorldPxH) return;
            if (col.a < 255)
            {
                Color32 dst = px[y * WorldPxW + x];
                float a = col.a / 255f;
                px[y * WorldPxW + x] = new Color32(
                    (byte)Mathf.RoundToInt(Mathf.Lerp(dst.r, col.r, a)),
                    (byte)Mathf.RoundToInt(Mathf.Lerp(dst.g, col.g, a)),
                    (byte)Mathf.RoundToInt(Mathf.Lerp(dst.b, col.b, a)),
                    255);
                return;
            }
            px[y * WorldPxW + x] = col;
        }

        private static uint Hash2D(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                return h ^ (h >> 16);
            }
        }

        private static float ValueNoise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            float v00 = (Hash2D(ix, iy) & 1023) / 1023f;
            float v10 = (Hash2D(ix + 1, iy) & 1023) / 1023f;
            float v01 = (Hash2D(ix, iy + 1) & 1023) / 1023f;
            float v11 = (Hash2D(ix + 1, iy + 1) & 1023) / 1023f;

            return Mathf.Lerp(Mathf.Lerp(v00, v10, fx), Mathf.Lerp(v01, v11, fx), fy);
        }

        public Vector3 GetSlotPosition(int slotIndex)
        {
            // Distribute players across the central 4x4 tiles first, expanding outward cleanly
            int safeSlot = Mathf.Max(0, slotIndex);
            float angle = safeSlot * 2.39996f; // golden angle
            float radius = 1.4f * Mathf.Sqrt(safeSlot + 1);
            float x = Mathf.Cos(angle) * radius * 1.35f;
            float y = Mathf.Sin(angle) * radius * 0.85f;

            float padX = 2.5f;
            float padY = 1.4f;
            float topCeilingY = WorldBounds.yMax - WorldBounds.height * 0.20f;
            x = Mathf.Clamp(x, WorldBounds.xMin + padX, WorldBounds.xMax - padX);
            y = Mathf.Clamp(y, WorldBounds.yMin + padY, Mathf.Min(WorldBounds.yMax - padY, topCeilingY));
            return new Vector3(x, y, 0f);
        }
    }
}
