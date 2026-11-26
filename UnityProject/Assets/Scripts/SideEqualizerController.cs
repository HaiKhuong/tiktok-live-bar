using UnityEngine;

namespace TikTokLiveGame
{
    /// <summary>
    /// Renders symmetrical 3D multi-column audio spectrum equalizers on both sides of the dance floor.
    /// Reacts in real time to AudioListener spectrum data with a beat-synced fallback.
    /// </summary>
    public sealed class SideEqualizerController : MonoBehaviour
    {
        private const int ColumnsPerSide = 5;
        private const int SegmentsPerColumn = 28;
        private const float ColumnSpacing = 3.44f;
        private const float SegmentWidth = 3.30f;
        private const float SegmentHeight = 0.165f;
        private const float SegmentStepY = 0.188f;
        private const float SegmentDepth = 0.36f;
        private const float BaseY = 0.08f;
        private const float FloorCenterZ = -0.48f;
        private const float FloorOuterHalfWidth = 10.32f;

        private static readonly int TileColorId = Shader.PropertyToID("_TileColor");
        private static readonly int GlowId = Shader.PropertyToID("_Glow");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

        private static readonly Color[] HeightGradient =
        {
            new(0.00f, 0.92f, 1.00f), // Electric Cyan (low)
            new(0.08f, 1.00f, 0.62f), // Neon Mint
            new(0.24f, 1.00f, 0.32f), // Laser Green
            new(1.00f, 0.88f, 0.10f), // Neon Yellow (mid)
            new(1.00f, 0.46f, 0.06f), // Amber Orange
            new(1.00f, 0.10f, 0.56f), // Hot Pink (peak)
            new(0.84f, 0.14f, 1.00f), // Vivid Magenta (top)
        };

        private readonly float[] spectrum = new float[64];
        private readonly float[] bandLevels = new float[ColumnsPerSide];
        private readonly float[] peakLevels = new float[ColumnsPerSide];
        private readonly float[] peakHoldTimers = new float[ColumnsPerSide];

        // [sideIndex (0=left, 1=right), column, segment]
        private Renderer[,,] segmentRenderers;
        private Transform[,,] segmentTransforms;
        private Vector3[,,] segmentBasePositions;
        private Material sharedMaterial;
        private MaterialPropertyBlock propertyBlock;

        public void BuildEqualizers()
        {
            Shader tileShader = Resources.Load<Shader>("Shaders/DiscoTile");
            if (tileShader == null) tileShader = Shader.Find("Custom/DiscoTile") ?? Shader.Find("Sprites/Default");

            sharedMaterial = new Material(tileShader)
            {
                name = "Side Equalizer LED Shared"
            };
            sharedMaterial.SetColor(TileColorId, HeightGradient[0]);
            sharedMaterial.SetFloat(GlowId, 1.0f);
            sharedMaterial.SetFloat(OpacityId, 0.95f);

            propertyBlock = new MaterialPropertyBlock();

            segmentRenderers = new Renderer[2, ColumnsPerSide, SegmentsPerColumn];
            segmentTransforms = new Transform[2, ColumnsPerSide, SegmentsPerColumn];
            segmentBasePositions = new Vector3[2, ColumnsPerSide, SegmentsPerColumn];

            BuildSide(0, -1f);
            BuildSide(1, 1f);
        }

        private void BuildSide(int sideIndex, float signX)
        {
            GameObject sideRoot = new(signX < 0f ? "Equalizer_Left" : "Equalizer_Right");
            sideRoot.transform.SetParent(transform, false);
            // Flush against the outer left & right edges of the 12x13 dance floor
            sideRoot.transform.localPosition = new Vector3(signX * (FloorOuterHalfWidth + SegmentDepth * 0.5f - 0.02f), 0f, FloorCenterZ);
            sideRoot.transform.localRotation = Quaternion.identity;

            float totalSpan = (ColumnsPerSide - 1) * ColumnSpacing;
            float startLocalZ = -totalSpan * 0.5f;

            // Dark pedestal bar sitting flush along the outer edge of the floor
            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pedestal.name = "Equalizer Pedestal";
            Destroy(pedestal.GetComponent<Collider>());
            pedestal.transform.SetParent(sideRoot.transform, false);
            pedestal.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            pedestal.transform.localScale = new Vector3(SegmentDepth + 0.12f, 0.16f, ColumnsPerSide * ColumnSpacing + 0.12f);
            pedestal.GetComponent<Renderer>().sharedMaterial = GameMaterials.Lit(
                new Color(0.025f, 0.03f, 0.045f), 0.75f, 0.5f, new Color(0.01f, 0.02f, 0.04f));

            for (int col = 0; col < ColumnsPerSide; col++)
            {
                // Mirror columns so bass (col 0) is toward the back/stage or center consistently
                float localZ = startLocalZ + col * ColumnSpacing;
                for (int seg = 0; seg < SegmentsPerColumn; seg++)
                {
                    Vector3 localPos = new(0f, BaseY + seg * SegmentStepY, localZ);
                    GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    block.name = $"EQ_{sideIndex}_{col}_{seg}";
                    Destroy(block.GetComponent<Collider>());
                    block.transform.SetParent(sideRoot.transform, false);
                    block.transform.localPosition = localPos;
                    block.transform.localScale = new Vector3(SegmentDepth, SegmentHeight, SegmentWidth);

                    Renderer rend = block.GetComponent<Renderer>();
                    rend.sharedMaterial = sharedMaterial;
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rend.receiveShadows = false;

                    segmentRenderers[sideIndex, col, seg] = rend;
                    segmentTransforms[sideIndex, col, seg] = block.transform;
                    segmentBasePositions[sideIndex, col, seg] = localPos;
                }
            }
        }

        private void Update()
        {
            if (segmentRenderers == null || propertyBlock == null) return;

            AudioListener.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);

            float time = Time.time;
            float beat = ClubBeatClock.Beat;
            float beatFrac = beat - Mathf.Floor(beat);
            float beatKick = Mathf.Exp(-beatFrac * 5.2f);
            float dt = Time.deltaTime;

            float totalEnergy = 0f;
            for (int i = 0; i < 24; i++) totalEnergy += spectrum[i];
            bool hasLiveAudio = totalEnergy > 0.002f;

            for (int col = 0; col < ColumnsPerSide; col++)
            {
                float targetLevel = SampleBandLevel(col, hasLiveAudio, time, beat, beatKick);

                // Fast attack, smooth decay
                float speed = targetLevel > bandLevels[col] ? 24f : 9.5f;
                bandLevels[col] = Mathf.Lerp(bandLevels[col], targetLevel, 1f - Mathf.Exp(-dt * speed));

                if (bandLevels[col] >= peakLevels[col])
                {
                    peakLevels[col] = bandLevels[col];
                    peakHoldTimers[col] = 0.16f;
                }
                else
                {
                    if (peakHoldTimers[col] > 0f) peakHoldTimers[col] -= dt;
                    else peakLevels[col] = Mathf.Max(0f, peakLevels[col] - dt * 0.72f);
                }

                float activeHeight = bandLevels[col] * SegmentsPerColumn;
                int peakSegment = Mathf.Clamp(Mathf.RoundToInt(peakLevels[col] * (SegmentsPerColumn - 1)), 0, SegmentsPerColumn - 1);

                for (int seg = 0; seg < SegmentsPerColumn; seg++)
                {
                    float t = seg / (float)(SegmentsPerColumn - 1);
                    Color baseCol = SampleGradient(t);
                    // Subtle hue shift across columns & time for club vibe
                    Color altCol = SampleGradient(Mathf.Repeat(t + 0.12f * Mathf.Sin(time * 0.8f + col * 0.35f), 1f));
                    Color segColor = Color.Lerp(baseCol, altCol, 0.35f);

                    bool isLit = seg < activeHeight;
                    bool isPeak = seg == peakSegment && peakLevels[col] > 0.08f;

                    float glow;
                    float opacity;
                    float popScale = 1f;
                    if (isPeak)
                    {
                        segColor = Color.Lerp(segColor, Color.white, 0.65f);
                        glow = 1.75f;
                        opacity = 0.98f;
                        popScale = 1.08f;
                    }
                    else if (isLit)
                    {
                        float tipBoost = Mathf.Clamp01(1f - Mathf.Abs(activeHeight - seg) * 0.4f) * 0.45f;
                        glow = 1.05f + tipBoost + beatKick * 0.3f;
                        opacity = 0.94f;
                        popScale = 1.0f + tipBoost * 0.08f;
                    }
                    else
                    {
                        // Dim standby LED look when unlit
                        glow = 0.14f;
                        opacity = 0.32f;
                    }

                    for (int side = 0; side < 2; side++)
                    {
                        Transform tr = segmentTransforms[side, col, seg];
                        tr.localScale = new Vector3(SegmentDepth * popScale, SegmentHeight, SegmentWidth * popScale);

                        propertyBlock.SetColor(TileColorId, segColor);
                        propertyBlock.SetFloat(GlowId, glow);
                        propertyBlock.SetFloat(OpacityId, opacity);
                        segmentRenderers[side, col, seg].SetPropertyBlock(propertyBlock);
                    }
                }
            }
        }

        private float SampleBandLevel(int col, bool hasLiveAudio, float time, float beat, float beatKick)
        {
            // Beat-driven rhythmic wave so columns always groove cleanly
            float wave = Mathf.Sin(beat * Mathf.PI * 1.0f - col * 0.55f) * 0.5f + 0.5f;
            float subPulse = Mathf.Sin(time * (4.8f + col * 0.5f) + col * 1.1f) * 0.5f + 0.5f;
            float bassBias = 1f - col / (float)(ColumnsPerSide - 1) * 0.32f;
            float beatFallback = Mathf.Clamp01((0.22f + beatKick * 0.52f * bassBias + wave * 0.22f + subPulse * 0.14f));

            if (!hasLiveAudio) return beatFallback;

            // Map 10 columns logarithmically across FFT bins 0..36
            int binStart = Mathf.Clamp(Mathf.FloorToInt(Mathf.Pow(col / (float)ColumnsPerSide, 1.55f) * 28f), 0, 35);
            int binEnd = Mathf.Clamp(Mathf.FloorToInt(Mathf.Pow((col + 1) / (float)ColumnsPerSide, 1.55f) * 28f) + 1, binStart + 1, 36);
            float sum = 0f;
            for (int b = binStart; b < binEnd; b++) sum += spectrum[b];
            float avg = sum / (binEnd - binStart);

            // Boost higher frequencies slightly since music spectrum rolls off at high Hz
            float freqGain = Mathf.Lerp(5.8f, 22f, col / (float)(ColumnsPerSide - 1));
            float audioLevel = Mathf.Clamp01(Mathf.Sqrt(avg * freqGain));

            return Mathf.Clamp01(Mathf.Max(audioLevel, beatFallback * 0.45f));
        }

        private static Color SampleGradient(float t)
        {
            float scaled = Mathf.Clamp01(t) * (HeightGradient.Length - 1);
            int idx = Mathf.Min(HeightGradient.Length - 2, Mathf.FloorToInt(scaled));
            float frac = scaled - idx;
            return Color.Lerp(HeightGradient[idx], HeightGradient[idx + 1], frac);
        }
    }
}

