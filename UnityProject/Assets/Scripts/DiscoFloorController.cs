using UnityEngine;

namespace TikTokLiveGame
{
    public sealed class DiscoFloorController : MonoBehaviour
    {
        private const int Columns = 12;
        private const int Rows = 13;
        private const float TileSpacing = 1.72f;
        private const float TileSize = 1.722f;
        private const float TileHeight = 0.24f;
        private const float BaseY = -0.13f;
        private const float CenterZ = -0.48f;

        private static readonly int TileColorId = Shader.PropertyToID("_TileColor");
        private static readonly int GlowId = Shader.PropertyToID("_Glow");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

        private static readonly Color[] Palette =
        {
            new(1.00f, 0.10f, 0.52f), // Hot Pink
            new(0.00f, 0.92f, 1.00f), // Electric Cyan
            new(0.62f, 0.16f, 1.00f), // Neon Purple
            new(0.12f, 1.00f, 0.46f), // Laser Green
            new(1.00f, 0.72f, 0.06f), // Amber Gold
            new(0.14f, 0.46f, 1.00f), // Electric Blue
            new(1.00f, 0.22f, 0.10f), // Fiery Coral
            new(0.96f, 0.10f, 0.92f), // Magenta
            new(0.06f, 1.00f, 0.78f), // Mint Aqua
            new(1.00f, 0.92f, 0.16f), // Neon Yellow
        };

        private Transform[] tileTransforms;
        private Renderer[] tileRenderers;
        private Vector3[] basePositions;
        private Color[] currentColors;
        private Color[] targetColors;
        private float[] currentGlows;
        private float[] targetGlows;
        private float[] tilePhases;
        private Material sharedTileMaterial;
        private MaterialPropertyBlock propertyBlock;
        private int lastHalfBeat = -1;

        public void BuildFloor()
        {
            Shader tileShader = Resources.Load<Shader>("Shaders/DiscoTile");
            if (tileShader == null) tileShader = Shader.Find("Custom/DiscoTile") ?? Shader.Find("Sprites/Default");

            sharedTileMaterial = new Material(tileShader)
            {
                name = "Disco Floor Tile Shared"
            };
            sharedTileMaterial.SetColor(TileColorId, Palette[1]);
            sharedTileMaterial.SetFloat(GlowId, 1.0f);
            sharedTileMaterial.SetFloat(OpacityId, 0.92f);

            propertyBlock = new MaterialPropertyBlock();

            // Dark metallic base tray underneath the gaps between blocks
            float totalWidth = Columns * TileSpacing + 0.4f;
            float totalDepth = Rows * TileSpacing + 0.4f;
            GameObject baseTray = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseTray.name = "Disco Floor Base Tray";
            Destroy(baseTray.GetComponent<Collider>());
            baseTray.transform.SetParent(transform, false);
            baseTray.transform.localPosition = new Vector3(0f, BaseY - 0.07f, CenterZ);
            baseTray.transform.localScale = new Vector3(totalWidth, 0.08f, totalDepth);

            Material trayMaterial = new Material(tileShader)
            {
                name = "Disco Floor Tray",
                renderQueue = 2590
            };
            trayMaterial.SetColor(TileColorId, new Color(0.04f, 0.05f, 0.09f, 1f));
            trayMaterial.SetFloat(GlowId, 0.3f);
            trayMaterial.SetFloat(OpacityId, 0.94f);
            Renderer trayRenderer = baseTray.GetComponent<Renderer>();
            trayRenderer.sharedMaterial = trayMaterial;
            trayRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trayRenderer.receiveShadows = false;

            int count = Columns * Rows;
            tileTransforms = new Transform[count];
            tileRenderers = new Renderer[count];
            basePositions = new Vector3[count];
            currentColors = new Color[count];
            targetColors = new Color[count];
            currentGlows = new float[count];
            targetGlows = new float[count];
            tilePhases = new float[count];

            float startX = -(Columns - 1) * 0.5f * TileSpacing;
            float startZ = -(Rows - 1) * 0.5f * TileSpacing + CenterZ;

            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
            {
                int index = row * Columns + col;
                Vector3 pos = new(startX + col * TileSpacing, BaseY, startZ + row * TileSpacing);

                GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tile.name = $"Disco Tile {row}-{col}";
                Destroy(tile.GetComponent<Collider>());
                tile.transform.SetParent(transform, false);
                tile.transform.localPosition = pos;
                tile.transform.localScale = new Vector3(TileSize, TileHeight, TileSize);

                Renderer rend = tile.GetComponent<Renderer>();
                rend.sharedMaterial = sharedTileMaterial;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;

                tileTransforms[index] = tile.transform;
                tileRenderers[index] = rend;
                basePositions[index] = pos;
                tilePhases[index] = Hash01(col * 37 + row * 101 + 17) * Mathf.PI * 2f;

                Color initial = Palette[HashInt(col, row, 0) % Palette.Length];
                currentColors[index] = initial;
                targetColors[index] = initial;
                currentGlows[index] = 0.95f;
                targetGlows[index] = 0.95f;

                propertyBlock.SetColor(TileColorId, initial);
                propertyBlock.SetFloat(GlowId, 0.95f);
                propertyBlock.SetFloat(OpacityId, 0.92f);
                rend.SetPropertyBlock(propertyBlock);
            }

            Debug.Log($"DiscoFloor built: {count} square 3D blocks using shader '{tileShader.name}'.");
        }

        private void Update()
        {
            if (tileRenderers == null || propertyBlock == null) return;

            float time = Time.time;
            float beat = ClubBeatClock.Beat;
            int halfBeat = Mathf.FloorToInt(beat * 2f);
            float beatFrac = beat - Mathf.Floor(beat);
            float beatKick = Mathf.Exp(-beatFrac * 5.5f);

            if (halfBeat != lastHalfBeat)
            {
                lastHalfBeat = halfBeat;
                RetargetTiles(halfBeat);
            }

            int mode = (Mathf.FloorToInt(beat / 16f)) % 4;
            float colorLerp = 1f - Mathf.Exp(-Time.deltaTime * 11f);
            float glowLerp = 1f - Mathf.Exp(-Time.deltaTime * 14f);

            float centerCol = (Columns - 1) * 0.5f;
            float centerRow = (Rows - 1) * 0.5f;

            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
            {
                int index = row * Columns + col;
                currentColors[index] = Color.Lerp(currentColors[index], targetColors[index], colorLerp);
                currentGlows[index] = Mathf.Lerp(currentGlows[index], targetGlows[index], glowLerp);

                float localTwinkle = Mathf.Sin(time * 6.2f + tilePhases[index]) * 0.5f + 0.5f;
                float waveBoost = 0f;
                if (mode == 2)
                {
                    float dist = Mathf.Abs(col - centerCol) + Mathf.Abs(row - centerRow);
                    float ring = Mathf.Sin(dist * 0.85f - beat * Mathf.PI * 1.5f);
                    waveBoost = Mathf.Max(0f, ring) * 0.48f;
                }
                else if (mode == 3)
                {
                    float diag = Mathf.Sin((col + row) * 0.65f - beat * Mathf.PI * 1.4f);
                    waveBoost = Mathf.Max(0f, diag) * 0.42f;
                }

                float finalGlow = currentGlows[index] * (0.75f + localTwinkle * 0.35f + beatKick * 0.38f) + waveBoost;
                finalGlow = Mathf.Clamp(finalGlow, 0.25f, 1.9f);

                // Subtle 3D block pop-up on active flashing tiles
                float lift = Mathf.Clamp01((finalGlow - 0.55f) * 0.7f) * 0.05f;
                Vector3 basePos = basePositions[index];
                tileTransforms[index].localPosition = new Vector3(basePos.x, basePos.y + lift, basePos.z);

                propertyBlock.SetColor(TileColorId, currentColors[index]);
                propertyBlock.SetFloat(GlowId, finalGlow);
                propertyBlock.SetFloat(OpacityId, Mathf.Lerp(0.82f, 0.95f, Mathf.Clamp01(finalGlow * 0.65f)));
                tileRenderers[index].SetPropertyBlock(propertyBlock);
            }
        }

        private void RetargetTiles(int halfBeat)
        {
            int beatIndex = halfBeat / 2;
            int mode = (beatIndex / 16) % 4;
            bool isFullBeat = (halfBeat & 1) == 0;
            float centerCol = (Columns - 1) * 0.5f;
            float centerRow = (Rows - 1) * 0.5f;

            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
            {
                int index = row * Columns + col;
                int h = HashInt(col, row, halfBeat);

                switch (mode)
                {
                    case 0:
                    {
                        if (isFullBeat || (h % 3 == 0))
                        {
                            targetColors[index] = Palette[h % Palette.Length];
                            bool hotFlash = (h % 7) == 0;
                            bool dimDip = (h % 5) == 1;
                            targetGlows[index] = hotFlash ? 1.6f : dimDip ? 0.4f : 1.02f;
                        }
                        break;
                    }
                    case 1:
                    {
                        int parity = (col + row + beatIndex) & 1;
                        int palA = (beatIndex * 2 + (col % 3)) % Palette.Length;
                        int palB = (palA + 5 + (row % 2)) % Palette.Length;
                        targetColors[index] = Palette[parity == 0 ? palA : palB];
                        bool sparkle = (h % 9) == 0;
                        targetGlows[index] = sparkle ? 1.65f : (parity == 0 ? 1.25f : 0.48f);
                        break;
                    }
                    case 2:
                    {
                        int ring = Mathf.RoundToInt(Mathf.Abs(col - centerCol) + Mathf.Abs(row - centerRow));
                        int colorIdx = (ring + Palette.Length * 4 - (beatIndex % Palette.Length) + (h % 2)) % Palette.Length;
                        targetColors[index] = Palette[colorIdx];
                        targetGlows[index] = ((ring + beatIndex) % 3 == 0) ? 1.4f : 0.7f;
                        break;
                    }
                    default:
                    {
                        int band = (col + row + beatIndex * 2) % Palette.Length;
                        targetColors[index] = Palette[(band + (h % 2)) % Palette.Length];
                        targetGlows[index] = ((h % 4) == 0) ? 1.5f : 0.85f;
                        break;
                    }
                }
            }
        }

        private static int HashInt(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (int)(h & 0x7FFFFFFFu);
            }
        }

        private static float Hash01(int seed)
        {
            return (HashInt(seed, 91, 7) % 10000) / 10000f;
        }
    }
}
