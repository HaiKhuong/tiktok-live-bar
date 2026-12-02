using UnityEngine;

namespace TikTokLiveGame
{
    public sealed class DragonActor : MonoBehaviour
    {
        public DragonPlayerData Data { get; private set; }
        public Vector3 HomePosition { get; private set; }

        private Transform visualRoot;
        private SpriteRenderer dragonRenderer;
        private SpriteFlipbook flipbook;
        private SpriteRenderer auraRenderer;
        private SpriteRenderer topGlowRing;
        private SpriteRenderer topGlowBack;
        private SpriteRenderer[] topPulseRings;
        private SpriteRenderer[] topDots;
        private Vector2[] topDotDirs;
        private float[] topDotPhases;
        private float[] topDotSpeeds;
        private float[] topDotSizes;
        private int topRank;
        private SpriteRenderer avatarRenderer;
        private SpriteRenderer emperorBadgeRenderer;
        private SpriteRenderer bossTitleRenderer;
        private SpriteRenderer topBadgeRenderer;
        private DragonElement? activeEmperorElement;
        private BossTitleKind activeBossTitle;
        private float lastTopOfDragonY = 1.34f;
        private SpriteRenderer skBarBack;
        private SpriteRenderer skBarFill;
        private SpriteRenderer expBarBack;
        private SpriteRenderer expBarFill;
        private TextMesh nameLabel;
        private TextMesh statsLabel;
        private TextMesh floatingText;
        private GameObject hungryBubbleObj;
        private SpriteRenderer[] hungryBubbleSprites;
        private MeshRenderer hungryBubbleTextRenderer;
        private GameObject pkHudObj;
        private SpriteRenderer pkHpBack;
        private SpriteRenderer pkHpFill;
        private TextMesh pkMultLabel;
        private SpriteRenderer bossRageBack;
        private SpriteRenderer bossRageFill;
        private TextMesh bossRageLabel;
        private GameObject bossSkillCircleObj;
        private MeshRenderer bossSkillCircleRenderer;
        private MaterialPropertyBlock bossSkillCircleProps;
        private bool isDimmed;
        private bool isFocusedOrder;
        private bool isBossCompact;

        private Rect worldBounds;
        private DragonMapTerrain mapTerrain;
        private SpriteRenderer shadowRenderer;
        private readonly System.Collections.Generic.List<Vector2> pathWaypoints = new(32);
        private int pathWaypointIdx;
        private float stridePhase;
        private float currentElevation;
        private int lastDepthOrder = -1;
        private Vector3 roamTarget;
        private float roamPauseUntil;
        private float roamDeadline;
        private float nextEdgeRepickAt;
        private float roamSpeed = 2.0f;
        private float phase;
        private float lungeUntil;
        private Vector3 lungeTarget;
        private float burstUntil;
        private float floatingTextUntil;
        private bool floatingTextBelowFeet;
        private bool floatingTextBlink;
        private Color floatingTextBaseColor = Color.yellow;
        private readonly System.Collections.Generic.List<TextMesh> activeStackedPopups = new();
        private float freezeMoveUntil;
        private bool pkOverrideActive;
        private Vector3 pkOverridePos;
        private bool pkOverrideFaceRight;
        private float victoryScaleMult = 1f;
        private GameObject overheadPkIconObj;
        private float overheadPkUntil;
        private bool isWorldBoss;
        private Vector3 bossAnchorPos;
        private float nextBossTurnAt;
        private float bossTurnPopStartAt = -10f;
        private Vector3? bossLookTarget;
        private bool bossHpHudActive;
        private float bossHpHudPct = 1f;
        private bool bossHpHudWounded;

        private static readonly System.Collections.Generic.List<DragonActor> ActiveActors = new();

        private void OnEnable()
        {
            if (!ActiveActors.Contains(this))
                ActiveActors.Add(this);
        }

        private void OnDisable()
        {
            ActiveActors.Remove(this);
        }
        private float bossActionRevertAt = -1f;
        private int lastShownCdTenths = -1;
        private string loadedSpriteKey;
        private DragonQualityTier targetQualityTier = DragonQualityTier.Sd;

        // PK combat animation state (applied as a local offset on visualRoot)
        private float dashStartAt = -10f;
        private float dashDuration = 0.6f;
        private Vector3 dashOffsetTarget;
        private float nextAfterimageAt;
        private Vector3 knockOffset;
        private float hitFlashUntil;
        private Color hitFlashColor = Color.white;
        private Color hitFlashBaseColor = Color.white;
        private bool hitFlashing;

        public float VisualScale => visualRoot != null ? visualRoot.localScale.x : 1.2f;
        public Color CurrentSkBarColor => skBarFill != null ? skBarFill.color : new Color(0.2f, 0.85f, 0.45f);
        public Vector3 VisualCenter =>
            (visualRoot != null ? visualRoot.position : transform.position) + new Vector3(0f, VisualScale * 0.42f, 0f);
        public bool FacingRight => dragonRenderer != null && dragonRenderer.flipX;
        public bool IsWorldBoss => isWorldBoss;
        public bool IsDimmed => isDimmed;

        /// <summary>Random point spread over the dragon body, including feet/ground level on the giant World Boss.</summary>
        public Vector3 GetRandomHitPoint()
        {
            float s = VisualScale;
            if (isWorldBoss)
            {
                Vector3 basePos = visualRoot != null ? visualRoot.position : transform.position;
                float rx = Random.Range(-0.38f, 0.38f) * s;
                // Include feet/claws/ground zone (-0.05..0.22*s) as well as torso/head/wings (0.22..0.68*s)
                float ry = (Random.value < 0.38f
                    ? Random.Range(-0.05f, 0.22f)
                    : Random.Range(0.22f, 0.68f)) * s;
                return basePos + new Vector3(rx, ry, 0f);
            }
            Vector2 r = Random.insideUnitCircle;
            return VisualCenter + new Vector3(r.x * s * 0.14f, r.y * s * 0.12f, 0f);
        }

        public void SetMapTerrain(DragonMapTerrain terrain)
        {
            mapTerrain = terrain;
            pathWaypoints.Clear();
            pathWaypointIdx = 0;
            if (mapTerrain != null && !isWorldBoss)
                currentElevation = mapTerrain.SampleElevation(HomePosition);
        }

        public void Initialize(DragonPlayerData data, Vector3 homePos, Rect bounds)
        {
            Data = data;
            HomePosition = homePos;
            worldBounds = bounds;
            roamTarget = homePos;
            roamPauseUntil = Time.time + Random.Range(0.8f, 2.5f);
            roamDeadline = Time.time + Random.Range(5.0f, 8.5f);
            roamSpeed = Random.Range(0.45f, 0.95f);
            transform.position = homePos;
            phase = Random.value * Mathf.PI * 2f;

            GameObject root = new("Visual");
            root.transform.SetParent(transform, false);
            visualRoot = root.transform;

            GameObject shadowObj = new("GroundShadow");
            shadowObj.transform.SetParent(transform, false);
            shadowObj.transform.localPosition = new Vector3(0f, -0.06f, 0.05f);
            shadowObj.transform.localScale = new Vector3(1.18f, 0.38f, 1f);
            shadowRenderer = shadowObj.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = DragonSpriteLibrary.GetSoftGlow();
            shadowRenderer.color = new Color(0f, 0f, 0f, 0.42f);
            shadowRenderer.sortingOrder = 2;

            GameObject topRingObj = new("TopGlowRing");
            topRingObj.transform.SetParent(visualRoot, false);
            topRingObj.transform.localPosition = new Vector3(0f, 0.45f, 0.09f);
            topGlowRing = topRingObj.AddComponent<SpriteRenderer>();
            topGlowRing.sprite = DragonSpriteLibrary.GetSoftGlow();
            topGlowRing.sortingOrder = 3;
            topRingObj.SetActive(false);

            GameObject topRaysObj = new("TopGlowRays");
            topRaysObj.transform.SetParent(visualRoot, false);
            topRaysObj.transform.localPosition = new Vector3(0f, 0.45f, 0.08f);
            topGlowBack = topRaysObj.AddComponent<SpriteRenderer>();
            topGlowBack.sprite = DragonSpriteLibrary.GetTopRadiantSprite();
            topGlowBack.sortingOrder = 4;
            topRaysObj.SetActive(false);

            const int topRingCount = 3;
            topPulseRings = new SpriteRenderer[topRingCount];
            for (int i = 0; i < topRingCount; i++)
            {
                GameObject rObj = new($"TopPulseRing_{i}");
                rObj.transform.SetParent(visualRoot, false);
                rObj.transform.localPosition = new Vector3(0f, 0.45f, 0.085f);
                SpriteRenderer sr = rObj.AddComponent<SpriteRenderer>();
                sr.sprite = DragonSpriteLibrary.GetRingSprite();
                sr.sortingOrder = 4;
                rObj.SetActive(false);
                topPulseRings[i] = sr;
            }

            const int topDotCount = 14;
            topDots = new SpriteRenderer[topDotCount];
            topDotDirs = new Vector2[topDotCount];
            topDotPhases = new float[topDotCount];
            topDotSpeeds = new float[topDotCount];
            topDotSizes = new float[topDotCount];
            for (int i = 0; i < topDotCount; i++)
            {
                GameObject dObj = new($"TopDot_{i}");
                dObj.transform.SetParent(visualRoot, false);
                dObj.transform.localPosition = new Vector3(0f, 0.45f, 0.06f);
                SpriteRenderer sr = dObj.AddComponent<SpriteRenderer>();
                sr.sprite = DragonSpriteLibrary.GetBubbleSprite();
                sr.sortingOrder = 6;
                dObj.SetActive(false);
                topDots[i] = sr;

                float ang = (i / (float)topDotCount) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                topDotDirs[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.8f + 0.12f).normalized;
                topDotPhases[i] = i / (float)topDotCount;
                topDotSpeeds[i] = Random.Range(0.32f, 0.52f);
                topDotSizes[i] = Random.Range(0.11f, 0.22f);
            }

            GameObject auraObj = new("Aura");
            auraObj.transform.SetParent(visualRoot, false);
            auraObj.transform.localPosition = new Vector3(0f, 0.45f, 0.05f);
            auraRenderer = auraObj.AddComponent<SpriteRenderer>();
            auraRenderer.sprite = DragonSpriteLibrary.GetSoftGlow();
            auraRenderer.sortingOrder = 5;

            GameObject dragonObj = new("DragonSprite");
            dragonObj.transform.SetParent(visualRoot, false);
            dragonRenderer = dragonObj.AddComponent<SpriteRenderer>();
            dragonRenderer.sortingOrder = 10;
            flipbook = dragonObj.AddComponent<SpriteFlipbook>();
            int initialTier = DragonCatalog.GetTierForLevel(Data.level);
            DragonQualityTier initQ = GetEffectiveQualityForTier(initialTier);
            loadedSpriteKey = $"{Data.speciesId}_tier{initialTier}_{initQ}";
            flipbook.SetFrames(
                DragonSpriteLibrary.GetDragonFrames(Data.speciesId, initialTier, initQ),
                DragonSpriteLibrary.GetRecommendedFps(Data.speciesId, initialTier));

            GameObject avatarObj = new("Avatar");
            avatarObj.transform.SetParent(transform, false);
            avatarObj.transform.localPosition = new Vector3(-0.95f, 1.55f, 0f);
            avatarObj.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
            avatarRenderer = avatarObj.AddComponent<SpriteRenderer>();
            avatarRenderer.sharedMaterial = GameMaterials.CircularAvatar();
            avatarRenderer.sortingOrder = 22;
            avatarRenderer.enabled = false;

            GameObject badgeObj = new("EmperorBadge");
            badgeObj.transform.SetParent(transform, false);
            badgeObj.transform.localPosition = new Vector3(0f, 2.46f, -0.02f);
            badgeObj.transform.localScale = new Vector3(2.37f, 2.37f, 1f);
            emperorBadgeRenderer = badgeObj.AddComponent<SpriteRenderer>();
            emperorBadgeRenderer.sortingOrder = 22;
            badgeObj.SetActive(false);

            GameObject bossTitleObj = new("BossTitleBadge");
            bossTitleObj.transform.SetParent(transform, false);
            bossTitleObj.transform.localPosition = new Vector3(0f, 2.46f, -0.02f);
            bossTitleObj.transform.localScale = new Vector3(2.37f, 2.37f, 1f);
            bossTitleRenderer = bossTitleObj.AddComponent<SpriteRenderer>();
            bossTitleRenderer.sortingOrder = 22;
            bossTitleObj.SetActive(false);

            GameObject topBadgeObj = new("TopRankBadge");
            topBadgeObj.transform.SetParent(transform, false);
            topBadgeObj.transform.localPosition = new Vector3(0f, 2.46f, -0.02f);
            topBadgeObj.transform.localScale = new Vector3(2.37f, 2.37f, 1f);
            topBadgeRenderer = topBadgeObj.AddComponent<SpriteRenderer>();
            topBadgeRenderer.sortingOrder = 22;
            topBadgeObj.SetActive(false);

            nameLabel = CreateText("OwnerName", new Vector3(0f, 1.24f, 0f), 40, Color.white, 20, true, 0.056f);
            statsLabel = CreateText("Stats", new Vector3(0f, 0.88f, 0f), 40, Color.white, 20, true, 0.052f);
            floatingText = CreateText("FloatingText", new Vector3(0f, 1.88f, 0f), 40, Color.yellow, 30, true, 0.062f);
            floatingText.gameObject.SetActive(false);

            hungryBubbleObj = new GameObject("HungryBubble");
            hungryBubbleObj.transform.SetParent(transform, false);
            hungryBubbleObj.transform.localPosition = new Vector3(0f, 1.54f, 0f);
            GameObject bubbleBg = new("ThoughtCloud");
            bubbleBg.transform.SetParent(hungryBubbleObj.transform, false);
            bubbleBg.transform.localScale = new Vector3(1.15f, 0.95f, 1f);
            SpriteRenderer bubbleSr = bubbleBg.AddComponent<SpriteRenderer>();
            bubbleSr.sprite = DragonSpriteLibrary.GetThoughtBubbleSprite();
            bubbleSr.sortingOrder = 23;

            GameObject dot2 = new("ThoughtDot2");
            dot2.transform.SetParent(hungryBubbleObj.transform, false);
            dot2.transform.localPosition = new Vector3(-0.22f, -0.44f, 0f);
            dot2.transform.localScale = Vector3.one * 0.22f;
            SpriteRenderer dot2Sr = dot2.AddComponent<SpriteRenderer>();
            dot2Sr.sprite = DragonSpriteLibrary.GetBubbleSprite();
            dot2Sr.color = new Color(1f, 0.99f, 0.96f, 0.97f);
            dot2Sr.sortingOrder = 23;

            GameObject dot1 = new("ThoughtDot1");
            dot1.transform.SetParent(hungryBubbleObj.transform, false);
            dot1.transform.localPosition = new Vector3(-0.36f, -0.60f, 0f);
            dot1.transform.localScale = Vector3.one * 0.13f;
            SpriteRenderer dot1Sr = dot1.AddComponent<SpriteRenderer>();
            dot1Sr.sprite = DragonSpriteLibrary.GetBubbleSprite();
            dot1Sr.color = new Color(1f, 0.99f, 0.96f, 0.97f);
            dot1Sr.sortingOrder = 23;

            TextMesh hungryTm = CreateText("HungryText", new Vector3(0f, 0.02f, -0.01f), 32, new Color(0.78f, 0.14f, 0.14f), 24, false, 0.044f);
            hungryTm.transform.SetParent(hungryBubbleObj.transform, false);
            hungryTm.transform.localPosition = new Vector3(0f, 0.02f, -0.01f);
            hungryTm.text = "Đói quá!\nCần ăn!";
            hungryBubbleSprites = new[] { bubbleSr, dot2Sr, dot1Sr };
            hungryBubbleTextRenderer = hungryTm.GetComponent<MeshRenderer>();
            hungryBubbleObj.SetActive(false);

            GameObject skBackObj = new("SkBack");
            skBackObj.transform.SetParent(transform, false);
            skBackObj.transform.localPosition = new Vector3(0f, 1.18f, 0f);
            skBackObj.transform.localScale = new Vector3(1.5f, 0.14f, 1f);
            skBarBack = skBackObj.AddComponent<SpriteRenderer>();
            skBarBack.sprite = DragonSpriteLibrary.GetWhiteSquare();
            skBarBack.color = new Color(0.08f, 0.1f, 0.15f, 0.85f);
            skBarBack.sortingOrder = 19;

            GameObject skFillObj = new("SkFill");
            skFillObj.transform.SetParent(skBackObj.transform, false);
            skFillObj.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            skBarFill = skFillObj.AddComponent<SpriteRenderer>();
            skBarFill.sprite = DragonSpriteLibrary.GetWhiteSquare();
            skBarFill.sortingOrder = 20;

            GameObject expBackObj = new("ExpBack");
            expBackObj.transform.SetParent(transform, false);
            expBackObj.transform.localPosition = new Vector3(0f, 1.04f, 0f);
            expBackObj.transform.localScale = new Vector3(1.5f, 0.08f, 1f);
            expBarBack = expBackObj.AddComponent<SpriteRenderer>();
            expBarBack.sprite = DragonSpriteLibrary.GetWhiteSquare();
            expBarBack.color = new Color(0.08f, 0.1f, 0.15f, 0.85f);
            expBarBack.sortingOrder = 19;

            GameObject expFillObj = new("ExpFill");
            expFillObj.transform.SetParent(expBackObj.transform, false);
            expFillObj.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            expBarFill = expFillObj.AddComponent<SpriteRenderer>();
            expBarFill.sprite = DragonSpriteLibrary.GetWhiteSquare();
            expBarFill.sortingOrder = 20;

            pkHudObj = new GameObject("PkHud");
            pkHudObj.transform.SetParent(transform, false);
            pkHudObj.transform.localPosition = new Vector3(0f, -0.40f, 0f);

            GameObject pkBackObj = new("PkHpBack");
            pkBackObj.transform.SetParent(pkHudObj.transform, false);
            pkBackObj.transform.localScale = new Vector3(1.85f, 0.16f, 1f);
            pkHpBack = pkBackObj.AddComponent<SpriteRenderer>();
            pkHpBack.sprite = DragonSpriteLibrary.GetWhiteSquare();
            pkHpBack.color = new Color(0.06f, 0.08f, 0.12f, 0.92f);
            pkHpBack.sortingOrder = 19;

            GameObject pkFillObj = new("PkHpFill");
            pkFillObj.transform.SetParent(pkBackObj.transform, false);
            pkFillObj.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            pkHpFill = pkFillObj.AddComponent<SpriteRenderer>();
            pkHpFill.sprite = DragonSpriteLibrary.GetWhiteSquare();
            pkHpFill.color = new Color(0.25f, 0.92f, 0.45f);
            pkHpFill.sortingOrder = 20;

            pkMultLabel = CreateText("PkMult", new Vector3(-0.92f, 0.12f, -0.01f), 38, new Color(1f, 0.88f, 0.25f), 20, true, 0.048f);
            pkMultLabel.transform.SetParent(pkHudObj.transform, false);
            pkMultLabel.transform.localPosition = new Vector3(-0.92f, 0.12f, -0.01f);
            pkMultLabel.anchor = TextAnchor.LowerLeft;
            pkMultLabel.alignment = TextAlignment.Left;
            pkHudObj.SetActive(false);

            bossSkillCircleObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bossSkillCircleObj.name = "BossSkillCircle";
            Destroy(bossSkillCircleObj.GetComponent<Collider>());
            bossSkillCircleObj.transform.SetParent(transform, false);
            bossSkillCircleObj.transform.localPosition = new Vector3(0.95f, 1.11f, -0.01f);
            bossSkillCircleObj.transform.localScale = new Vector3(0.28f, 0.28f, 1f);
            bossSkillCircleRenderer = bossSkillCircleObj.GetComponent<MeshRenderer>();
            Shader radialShader = Resources.Load<Shader>("Shaders/RadialProgress") ?? Shader.Find("Custom/RadialProgress");
            if (radialShader != null)
            {
                Material radialMat = new(radialShader) { renderQueue = 3205 };
                bossSkillCircleRenderer.sharedMaterial = radialMat;
            }
            bossSkillCircleRenderer.sortingOrder = 21;
            bossSkillCircleProps = new MaterialPropertyBlock();
            bossSkillCircleObj.SetActive(false);

            RefreshVisuals();
            LoadAvatar();
        }

        public void SetHomePosition(Vector3 pos)
        {
            HomePosition = pos;
        }

        public void SetFocusedOrder(bool focused)
        {
            if (isFocusedOrder == focused) return;
            isFocusedOrder = focused;
            ApplySortingOrders();
        }

        public void SetDimmed(bool dimmed)
        {
            isDimmed = dimmed;
            float a = dimmed ? 0.25f : 1f;
            if (dragonRenderer != null)
            {
                Color c = dragonRenderer.color;
                c.a = a;
                dragonRenderer.color = c;
            }
            if (auraRenderer != null)
            {
                auraRenderer.gameObject.SetActive(!isWorldBoss);
                Color c = auraRenderer.color;
                c.a = isWorldBoss ? 0f : (dimmed ? 0.05f : 0.4f);
                auraRenderer.color = c;
            }
            if (skBarBack != null) skBarBack.gameObject.SetActive(!dimmed && !isBossCompact);
            if (expBarBack != null) expBarBack.gameObject.SetActive(!dimmed && !isBossCompact);
            if (nameLabel != null) nameLabel.gameObject.SetActive(!dimmed || isBossCompact);
            if (statsLabel != null) statsLabel.gameObject.SetActive(!dimmed && !isBossCompact);
            if (avatarRenderer != null && avatarRenderer.sprite != null) avatarRenderer.enabled = !dimmed && !isBossCompact;
            if (emperorBadgeRenderer != null)
            {
                emperorBadgeRenderer.enabled = !dimmed;
                Color c = emperorBadgeRenderer.color;
                c.a = a;
                emperorBadgeRenderer.color = c;
            }
            if (bossTitleRenderer != null)
            {
                bossTitleRenderer.enabled = !dimmed;
                Color c = bossTitleRenderer.color;
                c.a = a;
                bossTitleRenderer.color = c;
            }
            if (topBadgeRenderer != null)
            {
                topBadgeRenderer.enabled = !dimmed;
                Color c = topBadgeRenderer.color;
                c.a = a;
                topBadgeRenderer.color = c;
            }
            if (hungryBubbleObj != null)
                hungryBubbleObj.SetActive(!dimmed && Data != null && DragonCatalog.GetSkState(Data.sk) == SkState.Exhausted);
            UpdateTopGlowVisual();
            ApplySortingOrders();
        }

        public void SetEmperorBadge(DragonElement? element)
        {
            activeEmperorElement = element;
            if (emperorBadgeRenderer != null)
            {
                emperorBadgeRenderer.sprite = element.HasValue
                    ? DragonSpriteLibrary.GetEmperorBadge(element.Value)
                    : null;
            }
            UpdateOverheadBadgesVisibility();
        }

        public void SetBossTitleBadge(BossTitleKind kind)
        {
            activeBossTitle = kind;
            if (bossTitleRenderer != null)
            {
                bossTitleRenderer.sprite = kind != BossTitleKind.None
                    ? DragonSpriteLibrary.GetBossTitleBadge(kind)
                    : null;
            }
            UpdateOverheadBadgesVisibility();
        }

        private void UpdateOverheadBadgesVisibility()
        {
            bool hidden = isWorldBoss || isBossCompact;
            // Priority: TOP (1/2/3) > Chiến Thần / Đồ Long > Đế Hệ
            bool showTopBadge = !hidden && topRank is >= 1 and <= 3 && topBadgeRenderer != null && topBadgeRenderer.sprite != null;
            bool showBossTitle = !hidden && !showTopBadge && activeBossTitle != BossTitleKind.None && bossTitleRenderer != null && bossTitleRenderer.sprite != null;
            bool showEmperor = !hidden && !showTopBadge && !showBossTitle && activeEmperorElement.HasValue && emperorBadgeRenderer != null && emperorBadgeRenderer.sprite != null;

            if (topBadgeRenderer != null)
            {
                topBadgeRenderer.transform.localPosition = new Vector3(0f, lastTopOfDragonY + 1.12f, -0.02f);
                topBadgeRenderer.gameObject.SetActive(showTopBadge);
            }
            if (bossTitleRenderer != null)
            {
                bossTitleRenderer.transform.localPosition = new Vector3(0f, lastTopOfDragonY + 1.12f, -0.02f);
                bossTitleRenderer.gameObject.SetActive(showBossTitle);
            }
            if (emperorBadgeRenderer != null)
            {
                emperorBadgeRenderer.transform.localPosition = new Vector3(0f, lastTopOfDragonY + 1.12f, -0.02f);
                emperorBadgeRenderer.gameObject.SetActive(showEmperor);
            }
        }

        public void SetTopRank(int rank)
        {
            if (topRank == rank) return;
            topRank = rank;
            if (topBadgeRenderer != null)
            {
                topBadgeRenderer.sprite = rank is >= 1 and <= 3
                    ? DragonSpriteLibrary.GetTopRankBadge(rank)
                    : null;
            }
            UpdateTopGlowVisual();
            UpdateOverheadBadgesVisibility();
        }

        private void UpdateTopGlowVisual()
        {
            bool show = !isWorldBoss && topRank is >= 1 and <= 3 && !isDimmed;
            if (topGlowRing != null) topGlowRing.gameObject.SetActive(show);
            if (topGlowBack != null) topGlowBack.gameObject.SetActive(show);
            if (topPulseRings != null)
            {
                for (int i = 0; i < topPulseRings.Length; i++)
                    if (topPulseRings[i] != null) topPulseRings[i].gameObject.SetActive(show);
            }
            if (topDots != null)
            {
                for (int i = 0; i < topDots.Length; i++)
                    if (topDots[i] != null) topDots[i].gameObject.SetActive(show);
            }
            if (!show) return;

            Color rayCol = topRank switch
            {
                1 => new Color(1f, 0.86f, 0.20f, 0.92f),
                2 => new Color(0.75f, 0.92f, 1f, 0.84f),
                _ => new Color(1f, 0.58f, 0.22f, 0.80f)
            };
            Color ringCol = topRank switch
            {
                1 => new Color(1f, 0.94f, 0.50f, 0.58f),
                2 => new Color(0.82f, 0.96f, 1f, 0.50f),
                _ => new Color(1f, 0.72f, 0.35f, 0.46f)
            };
            float baseScale = topRank switch { 1 => 3.9f, 2 => 3.4f, _ => 3.0f };
            if (topGlowBack != null)
            {
                topGlowBack.color = rayCol;
                topGlowBack.transform.localScale = Vector3.one * baseScale;
            }
            if (topGlowRing != null)
            {
                topGlowRing.color = ringCol;
                topGlowRing.transform.localScale = Vector3.one * (baseScale * 0.92f);
            }
        }

        private void ApplySortingOrders()
        {
            if (isDimmed)
            {
                if (shadowRenderer != null) shadowRenderer.sortingOrder = 1;
                if (dragonRenderer != null) dragonRenderer.sortingOrder = 1;
                if (auraRenderer != null) auraRenderer.sortingOrder = 0;
                if (emperorBadgeRenderer != null) emperorBadgeRenderer.sortingOrder = 1;
                if (bossTitleRenderer != null) bossTitleRenderer.sortingOrder = 1;
                if (topBadgeRenderer != null) topBadgeRenderer.sortingOrder = 1;
                if (nameLabel != null)
                {
                    MeshRenderer mr = nameLabel.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sortingOrder = 1;
                }
                if (statsLabel != null)
                {
                    MeshRenderer mr = statsLabel.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sortingOrder = 1;
                }
                if (floatingText != null)
                {
                    MeshRenderer mr = floatingText.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sortingOrder = 1;
                }
                return;
            }

            int depthOrder = (!isFocusedOrder && !isWorldBoss && worldBounds.height > 0.1f)
                ? Mathf.Clamp(Mathf.RoundToInt((worldBounds.yMax - HomePosition.y) * 4f), 0, 120)
                : 0;
            lastDepthOrder = depthOrder;
            int boost = (isFocusedOrder ? 5000 : 0) + depthOrder * 30;
            if (shadowRenderer != null) shadowRenderer.sortingOrder = 2 + boost;
            if (topGlowRing != null) topGlowRing.sortingOrder = 3 + boost;
            if (topGlowBack != null) topGlowBack.sortingOrder = 4 + boost;
            if (topPulseRings != null)
            {
                for (int i = 0; i < topPulseRings.Length; i++)
                    if (topPulseRings[i] != null) topPulseRings[i].sortingOrder = 4 + boost;
            }
            if (topDots != null)
            {
                for (int i = 0; i < topDots.Length; i++)
                    if (topDots[i] != null) topDots[i].sortingOrder = 6 + boost;
            }
            if (auraRenderer != null) auraRenderer.sortingOrder = 5 + boost;
            if (dragonRenderer != null) dragonRenderer.sortingOrder = 10 + boost;
            if (skBarBack != null) skBarBack.sortingOrder = 19 + boost;
            if (expBarBack != null) expBarBack.sortingOrder = 19 + boost;
            if (skBarFill != null) skBarFill.sortingOrder = 20 + boost;
            if (expBarFill != null) expBarFill.sortingOrder = 20 + boost;
            if (nameLabel != null)
            {
                MeshRenderer mr = nameLabel.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 20 + boost;
            }
            if (statsLabel != null)
            {
                MeshRenderer mr = statsLabel.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 20 + boost;
            }
            if (avatarRenderer != null) avatarRenderer.sortingOrder = 22 + boost;
            if (emperorBadgeRenderer != null) emperorBadgeRenderer.sortingOrder = 22 + boost;
            if (bossTitleRenderer != null) bossTitleRenderer.sortingOrder = 22 + boost;
            if (topBadgeRenderer != null) topBadgeRenderer.sortingOrder = 22 + boost;
            if (hungryBubbleSprites != null)
            {
                for (int i = 0; i < hungryBubbleSprites.Length; i++)
                {
                    if (hungryBubbleSprites[i] != null) hungryBubbleSprites[i].sortingOrder = 23 + boost;
                }
            }
            if (hungryBubbleTextRenderer != null) hungryBubbleTextRenderer.sortingOrder = 24 + boost;
            if (floatingText != null)
            {
                MeshRenderer mr = floatingText.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 30 + boost;
            }
            if (pkHpBack != null) pkHpBack.sortingOrder = 19 + boost;
            if (pkHpFill != null) pkHpFill.sortingOrder = 20 + boost;
            if (pkMultLabel != null)
            {
                MeshRenderer mr = pkMultLabel.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 20 + boost;
            }
            if (bossRageBack != null) bossRageBack.sortingOrder = 19 + boost;
            if (bossRageFill != null) bossRageFill.sortingOrder = 20 + boost;
            if (bossRageLabel != null)
            {
                MeshRenderer mr = bossRageLabel.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 20 + boost;
            }
            if (bossSkillCircleRenderer != null) bossSkillCircleRenderer.sortingOrder = 21 + boost;
        }

        public void SetBossCompactMode(bool compact)
        {
            if (isWorldBoss) return;
            if (isBossCompact == compact) return;
            isBossCompact = compact;
            if (compact)
            {
                if (visualRoot != null) visualRoot.gameObject.SetActive(false);
                if (statsLabel != null) statsLabel.gameObject.SetActive(false);
                if (skBarBack != null) skBarBack.gameObject.SetActive(false);
                if (expBarBack != null) expBarBack.gameObject.SetActive(false);
                if (avatarRenderer != null) avatarRenderer.enabled = false;
                if (emperorBadgeRenderer != null) emperorBadgeRenderer.gameObject.SetActive(false);
                if (bossTitleRenderer != null) bossTitleRenderer.gameObject.SetActive(false);
                if (topBadgeRenderer != null) topBadgeRenderer.gameObject.SetActive(false);
                if (hungryBubbleObj != null) hungryBubbleObj.SetActive(false);
                if (bossSkillCircleObj != null) bossSkillCircleObj.SetActive(false);
                if (nameLabel != null) nameLabel.gameObject.SetActive(true);
            }
            else
            {
                SetActorVisible(true);
                UpdateOverheadBadgesVisibility();
                RefreshVisuals();
            }
        }

        public void SetActorVisible(bool visible)
        {
            if (!visible)
            {
                isBossCompact = false;
                if (bossSkillCircleObj != null) bossSkillCircleObj.SetActive(false);
            }
            if (visualRoot != null) visualRoot.gameObject.SetActive(visible && !isBossCompact);
            if (nameLabel != null) nameLabel.gameObject.SetActive(visible);
            if (statsLabel != null) statsLabel.gameObject.SetActive(visible && !isBossCompact);
            if (skBarBack != null) skBarBack.gameObject.SetActive(visible && !isBossCompact);
            if (expBarBack != null) expBarBack.gameObject.SetActive(visible && !isBossCompact);
            if (avatarRenderer != null && avatarRenderer.sprite != null) avatarRenderer.enabled = visible && !isBossCompact;
            if (hungryBubbleObj != null)
                hungryBubbleObj.SetActive(visible && !isBossCompact && Data != null && DragonCatalog.GetSkState(Data.sk) == SkState.Exhausted);
        }

        public void LoadAvatar()
        {
            if (AvatarService.Instance == null || string.IsNullOrWhiteSpace(Data.avatar)) return;
            AvatarService.Instance.Load(Data.avatar, sprite =>
            {
                if (this == null || avatarRenderer == null || sprite == null) return;
                avatarRenderer.sprite = sprite;
                avatarRenderer.enabled = true;
            });
        }

        private DragonQualityTier GetEffectiveQualityForTier(int tier)
        {
            if (isWorldBoss) return DragonQualityTier.Hd;
            if (tier >= 3)
                return (targetQualityTier == DragonQualityTier.Uhd && DragonSpriteLibrary.IsUltraHdMode)
                    ? DragonQualityTier.Uhd
                    : DragonQualityTier.Hd;
            return targetQualityTier == DragonQualityTier.Sd ? DragonQualityTier.Sd : DragonQualityTier.Hd;
        }

        public void SetQualityTier(DragonQualityTier quality)
        {
            if (targetQualityTier == quality) return;
            targetQualityTier = quality;
            ReloadSpriteFrames();
        }

        public void ReloadSpriteFrames()
        {
            loadedSpriteKey = null;
            RefreshVisuals();
        }

        public void RefreshVisuals()
        {
            if (Data == null) return;
            DragonSpecies species = DragonCatalog.GetSpecies(Data.speciesId);
            DragonEvolutionStage stage = DragonCatalog.GetEvolutionStage(Data.level);
            SkState skState = DragonCatalog.GetSkState(Data.sk);

            int tier = DragonCatalog.GetTierForLevel(Data.level);
            DragonQualityTier q = GetEffectiveQualityForTier(tier);
            string nextKey = isWorldBoss ? "boss_default_claw" : $"{Data.speciesId}_tier{tier}_{q}";
            if (loadedSpriteKey != nextKey && bossActionRevertAt < 0f)
            {
                bool sameTierSwap = !string.IsNullOrEmpty(loadedSpriteKey) && loadedSpriteKey.StartsWith($"{Data.speciesId}_tier{tier}_");
                loadedSpriteKey = nextKey;
                if (isWorldBoss)
                {
                    flipbook.SetFrames(
                        DragonSpriteLibrary.GetBossActionFrames("claw"),
                        DragonSpriteLibrary.GetRecommendedFps(Data.speciesId, tier),
                        preserveStride: false);
                }
                else
                {
                    flipbook.SetFrames(
                        DragonSpriteLibrary.GetDragonFrames(Data.speciesId, tier, q),
                        DragonSpriteLibrary.GetRecommendedFps(Data.speciesId, tier),
                        preserveStride: sameTierSwap);
                }
            }

            float stageBonus = stage switch
            {
                DragonEvolutionStage.ThieuLong => 0.25f,
                DragonEvolutionStage.CuLong => 0.50f,
                _ => 0f
            };
            float levelScale = isWorldBoss
                ? victoryScaleMult
                : (1.2f + Mathf.Clamp(Data.level - 1, 0, DragonCatalog.MaxLevel - 1) * 0.02f + stageBonus) * victoryScaleMult;
            visualRoot.localScale = Vector3.one * levelScale;

            float topOfDragonY = levelScale * 1.02f;
            float feetBottomY = -levelScale * 0.36f - 0.14f;
            if (pkHudObj != null)
            {
                pkHudObj.transform.localPosition = new Vector3(0f, feetBottomY, 0f);
                float hudScale = isWorldBoss
                    ? 2.35f
                    : Mathf.Clamp(0.95f + (levelScale - 1.2f) * 0.25f, 0.95f, 1.55f);
                pkHudObj.transform.localScale = Vector3.one * hudScale;
            }
            lastTopOfDragonY = topOfDragonY;
            avatarRenderer.transform.localPosition = new Vector3(-0.95f, topOfDragonY + 0.50f, 0f);
            UpdateOverheadBadgesVisibility();
            nameLabel.transform.localPosition = new Vector3(0f, topOfDragonY + 0.62f, 0f);
            statsLabel.transform.localPosition = new Vector3(0f, topOfDragonY + 0.38f, 0f);
            skBarBack.transform.localPosition = new Vector3(0f, topOfDragonY + 0.19f, 0f);
            if (expBarBack != null) expBarBack.transform.localPosition = new Vector3(0f, topOfDragonY + 0.07f, 0f);
            if (bossSkillCircleObj != null)
            {
                bossSkillCircleObj.transform.localPosition = isBossCompact && nameLabel != null
                    ? new Vector3(0f, nameLabel.transform.localPosition.y - 0.25f, -0.01f)
                    : new Vector3(0.95f, topOfDragonY + 0.13f, -0.01f);
            }
            floatingText.transform.localPosition = new Vector3(0f, floatingTextBelowFeet ? feetBottomY - 0.08f : topOfDragonY + 1.08f, 0f);
            if (hungryBubbleObj != null)
            {
                hungryBubbleObj.transform.localPosition = new Vector3(0f, topOfDragonY + 1.38f, 0f);
                hungryBubbleObj.SetActive(!pkOverrideActive && skState == SkState.Exhausted && (visualRoot == null || visualRoot.gameObject.activeSelf));
            }

            Color baseTint = (isWorldBoss || DragonSpriteLibrary.UsesCustomTierSheet(Data.speciesId, tier)) ? Color.white : species.BodyTint;
            dragonRenderer.color = skState == SkState.Exhausted
                ? Color.Lerp(baseTint, Color.gray, 0.6f)
                : baseTint;

            if (auraRenderer != null)
            {
                auraRenderer.gameObject.SetActive(!isWorldBoss);
                if (!isWorldBoss)
                {
                    bool isLongThan = Data.level >= DragonCatalog.MaxLevel;
                    float auraSize = stage == DragonEvolutionStage.AuLong ? 1.8f : stage == DragonEvolutionStage.ThieuLong ? 2.4f : 3.0f;
                    if (isLongThan) auraSize *= 1.32f;
                    if (skState >= SkState.Excited) auraSize *= 1.20f;
                    auraRenderer.transform.localScale = Vector3.one * auraSize;
                    Color baseAura = isLongThan
                        ? Color.Lerp(species.AuraColor, new Color(1f, 0.88f, 0.32f), 0.45f)
                        : species.AuraColor;
                    float auraAlpha = skState == SkState.Exhausted
                        ? 0.1f
                        : isLongThan
                            ? 0.85f
                            : skState >= SkState.Frenzied
                                ? 0.65f
                                : 0.35f;
                    auraRenderer.color = new Color(baseAura.r, baseAura.g, baseAura.b, auraAlpha);
                }
            }

            flipbook.SetPlaybackSpeed(skState switch
            {
                SkState.Exhausted => 0.55f,
                SkState.Weak => 0.78f,
                SkState.Tired => 0.90f,
                SkState.Excited => 1.15f,
                SkState.Strong => 1.28f,
                SkState.Frenzied => 1.45f,
                SkState.Fierce => 1.65f,
                SkState.Awakened => 1.85f,
                _ => 1.0f
            });

            string elName = DragonCatalog.FormatElements(species);
            string elHex = ColorUtility.ToHtmlStringRGB(Color.Lerp(species.AuraColor, Color.white, 0.25f));
            string rawOwner = string.IsNullOrWhiteSpace(Data.nickname) ? Data.uniqueId : Data.nickname;
            string owner = DragonNameFilter.MaskBanned(rawOwner);
            if (isWorldBoss)
            {
                flipbook.SetPlaybackSpeed(0.7f);
                if (nameLabel != null) nameLabel.gameObject.SetActive(false);
                if (statsLabel != null) statsLabel.gameObject.SetActive(false);
                if (skBarBack != null) skBarBack.gameObject.SetActive(false);
                if (expBarBack != null) expBarBack.gameObject.SetActive(false);
                if (hungryBubbleObj != null) hungryBubbleObj.SetActive(false);
                return;
            }
            if (nameLabel != null) nameLabel.gameObject.SetActive(true);
            if (statsLabel != null) statsLabel.gameObject.SetActive(!isBossCompact);
            nameLabel.text = $"<color=#FFFFFF>{owner}</color> <color=#FFD700>Lv.{Data.level}</color>";

            int maxHp = DragonCatalog.GetMaxHp(Data);
            int atk = DragonCatalog.GetEffectiveAtk(Data);
            statsLabel.text = $"<color=#{elHex}>[{elName}]</color> <color=#4DFF9E>HP {maxHp}</color>  <color=#FF785A>ATK {atk}</color>";

            float skRatio = Data.sk <= 100 ? Mathf.Clamp01(Data.sk / 100f) : 1f;
            skBarFill.transform.localScale = new Vector3(Mathf.Max(0.02f, skRatio), 0.72f, 1f);
            skBarFill.transform.localPosition = new Vector3((skRatio - 1f) * 0.5f, 0f, -0.01f);
            skBarFill.color = skState switch
            {
                SkState.Exhausted => new Color(0.45f, 0.45f, 0.5f),
                SkState.Weak => new Color(0.85f, 0.32f, 0.25f),
                SkState.Tired => new Color(0.92f, 0.62f, 0.22f),
                SkState.Normal => new Color(0.2f, 0.85f, 0.45f),
                SkState.Excited => new Color(1f, 0.85f, 0.2f),
                SkState.Strong => new Color(1f, 0.68f, 0.16f),
                SkState.Frenzied => new Color(1f, 0.48f, 0.1f),
                SkState.Fierce => new Color(0.96f, 0.28f, 0.18f),
                SkState.Awakened => new Color(0.95f, 0.16f, 0.55f),
                _ => Color.green
            };

            if (expBarFill != null)
            {
                if (bossHpHudActive)
                {
                    float hpRatio = Mathf.Clamp01(bossHpHudPct);
                    expBarFill.transform.localScale = new Vector3(Mathf.Max(0.02f, hpRatio), 0.72f, 1f);
                    expBarFill.transform.localPosition = new Vector3((hpRatio - 1f) * 0.5f, 0f, -0.01f);
                    expBarFill.color = bossHpHudWounded
                        ? new Color(0.55f, 0.55f, 0.6f)
                        : hpRatio > 0.4f
                            ? new Color(0.95f, 0.28f, 0.25f)
                            : new Color(1f, 0.48f, 0.14f);
                }
                else
                {
                    bool isMaxLv = Data.level >= DragonCatalog.MaxLevel;
                    int expNeeded = DragonCatalog.GetExpToNextLevel(Data.level);
                    float expRatio = isMaxLv ? 1f : Mathf.Clamp01((float)Data.exp / Mathf.Max(1, expNeeded));
                    expBarFill.transform.localScale = new Vector3(Mathf.Max(0.02f, expRatio), 0.72f, 1f);
                    expBarFill.transform.localPosition = new Vector3((expRatio - 1f) * 0.5f, 0f, -0.01f);
                    expBarFill.color = isMaxLv
                        ? new Color(1f, 0.85f, 0.2f)
                        : new Color(0.22f, 0.78f, 1f);
                }
            }
        }

        private float GetOverheadStackBaseY()
        {
            float scale = visualRoot != null ? visualRoot.localScale.x : 1.2f;
            float yPos = nameLabel != null && nameLabel.gameObject.activeSelf
                ? nameLabel.transform.localPosition.y + 0.28f
                : scale * 1.02f + 0.86f;
            if (emperorBadgeRenderer != null && emperorBadgeRenderer.gameObject.activeSelf)
            {
                yPos = Mathf.Max(yPos, emperorBadgeRenderer.transform.localPosition.y + 0.36f);
            }
            if (bossTitleRenderer != null && bossTitleRenderer.gameObject.activeSelf)
            {
                yPos = Mathf.Max(yPos, bossTitleRenderer.transform.localPosition.y + 0.38f);
            }
            if (topBadgeRenderer != null && topBadgeRenderer.gameObject.activeSelf)
            {
                yPos = Mathf.Max(yPos, topBadgeRenderer.transform.localPosition.y + 0.38f);
            }
            return yPos;
        }

        private void PushOverheadStackedText(string text, Color color, float duration, bool blink, int fontSize, float charSize, int baseOrder)
        {
            if (floatingText != null && floatingText.gameObject.activeSelf)
                floatingText.gameObject.SetActive(false);

            float scale = visualRoot != null ? visualRoot.localScale.x : 1.2f;
            float yPos = GetOverheadStackBaseY();

            // Prune destroyed popups and push existing ones up so new text stacks cleanly (cũ trên > mới dưới)
            for (int i = activeStackedPopups.Count - 1; i >= 0; i--)
            {
                if (activeStackedPopups[i] == null)
                    activeStackedPopups.RemoveAt(i);
            }

            const int maxStacked = 4;
            while (activeStackedPopups.Count >= maxStacked)
            {
                TextMesh oldest = activeStackedPopups[0];
                activeStackedPopups.RemoveAt(0);
                if (oldest != null) Destroy(oldest.gameObject);
            }

            float stackStepY = isWorldBoss ? 0.18f : 0.13f;
            for (int i = 0; i < activeStackedPopups.Count; i++)
            {
                TextMesh existing = activeStackedPopups[i];
                if (existing != null)
                {
                    Vector3 p = existing.transform.localPosition;
                    p.y += stackStepY;
                    existing.transform.localPosition = p;
                }
            }

            float popupDuration = isWorldBoss ? Mathf.Max(3.0f, duration) : duration;
            float spreadX = isWorldBoss ? Mathf.Max(1.4f, scale * 0.32f) : 0.10f;
            float jitterX = Random.Range(-spreadX, spreadX);
            float jitterY = isWorldBoss ? Random.Range(-0.14f, 0.28f) : 0f;
            int order = isDimmed ? 1 : (isFocusedOrder ? Mathf.Max(130, baseOrder) : baseOrder);

            TextMesh popup = CreateText(
                "StackedFloatingText",
                new Vector3(jitterX, yPos + jitterY, -0.05f),
                fontSize,
                color,
                order,
                true,
                charSize
            );
            popup.text = text;
            activeStackedPopups.Add(popup);

            if (isWorldBoss)
                StartCoroutine(AnimateBouncingFloatingText(popup, popupDuration, blink));
            else
                StartCoroutine(AnimateStackedFloatingText(popup, popupDuration, blink));
        }

        public void ShowFloatingText(string text, Color color, float duration = 2.4f, bool belowFeet = false, bool blink = false)
        {
            PushOverheadStackedText(text, color, duration, blink, 42, 0.064f, 32);
        }

        private System.Collections.IEnumerator AnimateStackedFloatingText(TextMesh tm, float duration, bool blink)
        {
            if (tm == null) yield break;
            Color baseCol = tm.color;
            float elapsed = 0f;
            float prevRise = 0f;

            while (elapsed < duration && tm != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.2f, duration));

                // Smooth upward float applied incrementally so stack-bumps are preserved
                float targetRise = t * 0.42f;
                float deltaRise = targetRise - prevRise;
                prevRise = targetRise;
                Vector3 pos = tm.transform.localPosition;
                pos.y += deltaRise;
                tm.transform.localPosition = pos;

                // Crisp pop-in like floating damage numbers
                float pop = t < 0.12f
                    ? Mathf.Lerp(0.7f, 1.24f, t / 0.12f)
                    : t < 0.26f
                        ? Mathf.Lerp(1.24f, 1.0f, (t - 0.12f) / 0.14f)
                        : 1.0f;
                tm.transform.localScale = Vector3.one * pop;

                float alpha = t > 0.72f ? Mathf.Clamp01(1f - (t - 0.72f) / 0.28f) : 1f;
                if (blink)
                    alpha *= 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(elapsed * 9f));
                tm.color = new Color(baseCol.r, baseCol.g, baseCol.b, alpha);

                yield return null;
            }

            if (tm != null)
            {
                activeStackedPopups.Remove(tm);
                Destroy(tm.gameObject);
            }
        }

        private System.Collections.IEnumerator AnimateBouncingFloatingText(TextMesh tm, float duration, bool blink)
        {
            if (tm == null) yield break;
            Vector3 startPos = tm.transform.localPosition;
            Color baseCol = tm.color;
            float driftX = Random.Range(-0.28f, 0.28f);
            float elapsed = 0f;

            while (elapsed < duration && tm != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.2f, duration));
                // Bouncy "nhảy tưng tưng" arc (2-3 decaying hops + gentle upward drift)
                float bounce = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.6f)) * (1f - t) * 0.48f;
                float rise = t * 0.45f;
                tm.transform.localPosition = startPos + new Vector3(driftX * t, bounce + rise, 0f);

                float pop = t < 0.12f ? Mathf.Lerp(0.75f, 1.15f, t / 0.12f) : Mathf.Lerp(1.15f, 1.0f, (t - 0.12f) / 0.88f);
                tm.transform.localScale = Vector3.one * pop;

                float alpha = t > 0.72f ? Mathf.Clamp01(1f - (t - 0.72f) / 0.28f) : 1f;
                if (blink)
                    alpha *= 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(elapsed * 9f));
                tm.color = new Color(baseCol.r, baseCol.g, baseCol.b, alpha);

                yield return null;
            }

            if (tm != null)
            {
                activeStackedPopups.Remove(tm);
                Destroy(tm.gameObject);
            }
        }

        public void PlayGiftBurst()
        {
            burstUntil = Time.time + 1.4f;
        }

        public void PlayLikeFeedback(int gainSk, int gainExp)
        {
            string skHex = ColorUtility.ToHtmlStringRGB(CurrentSkBarColor);
            ShowFloatingText($"<color=#{skHex}>+{gainSk} SK</color>  <color=#5CE6FF>+{gainExp} EXP</color>", Color.white, 2.0f);
            burstUntil = Mathf.Max(burstUntil, Time.time + 0.65f);

            if (isDimmed || (visualRoot != null && !visualRoot.gameObject.activeSelf)) return;
            Sprite heartSpr = DragonSpriteLibrary.GetHeartIconSprite();
            if (heartSpr == null) return;

            float s = VisualScale;
            int baseOrder = dragonRenderer != null ? dragonRenderer.sortingOrder + 4 : 25;
            for (int i = 0; i < 3; i++)
            {
                GameObject go = new("LikeHeart");
                go.transform.position = transform.position + new Vector3(Random.Range(-0.55f, 0.55f) * s, Random.Range(0.25f, 0.75f) * s, -0.05f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = heartSpr;
                sr.sortingOrder = baseOrder;
                float sz = Random.Range(0.26f, 0.38f) * Mathf.Clamp(s * 0.65f, 0.85f, 1.5f);
                PkVfxFader f = go.AddComponent<PkVfxFader>();
                f.Sr = sr;
                f.Life = Random.Range(0.85f, 1.15f);
                f.Delay = i * 0.08f;
                f.StartColor = Color.white;
                f.StartScale = Vector3.one * (sz * 0.65f);
                f.EndScale = Vector3.one * (sz * 1.15f);
                f.Velocity = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(1.2f, 1.85f), 0f);
                f.FadeInFraction = 0.15f;
                f.Apply();
            }
        }

        public void PlayEvolutionVfx()
        {
            freezeMoveUntil = Time.time + 4.0f;
            StartCoroutine(EvolutionRoutine());
        }

        internal static void GetElementVfxColors(DragonElement el, out Color primary, out Color secondary)
        {
            switch (el)
            {
                case DragonElement.Hoa:
                    primary = new Color(1f, 0.25f, 0.08f);
                    secondary = new Color(1f, 0.72f, 0.15f);
                    break;
                case DragonElement.Phong:
                    primary = new Color(0.15f, 0.95f, 0.6f);
                    secondary = new Color(0.55f, 1f, 0.85f);
                    break;
                case DragonElement.Dia:
                    primary = new Color(0.9f, 0.6f, 0.15f);
                    secondary = new Color(1f, 0.85f, 0.38f);
                    break;
                case DragonElement.Thuy:
                    primary = new Color(0.12f, 0.62f, 1f);
                    secondary = new Color(0.55f, 0.92f, 1f);
                    break;
                case DragonElement.Quang:
                    primary = new Color(1f, 0.9f, 0.3f);
                    secondary = new Color(1f, 0.98f, 0.85f);
                    break;
                case DragonElement.Loi:
                    primary = new Color(0.18f, 0.72f, 1f);
                    secondary = new Color(1f, 0.88f, 0.3f);
                    break;
                case DragonElement.Am:
                default:
                    primary = new Color(0.55f, 0.15f, 0.95f);
                    secondary = new Color(0.85f, 0.35f, 1f);
                    break;
            }
        }

        private System.Collections.IEnumerator EvolutionRoutine()
        {
            DragonSpecies sp = DragonCatalog.GetSpecies(Data.speciesId);
            GetElementVfxColors(sp.Element, out Color primaryColor, out Color secondaryColor);

            const int ringCount = 5;
            SpriteRenderer[] rings = new SpriteRenderer[ringCount];
            for (int r = 0; r < ringCount; r++)
            {
                GameObject ringObj = new($"EvolutionRing_{r}");
                ringObj.transform.SetParent(transform, false);
                ringObj.transform.localPosition = new Vector3(0f, 0.4f, 0.04f);
                SpriteRenderer ring = ringObj.AddComponent<SpriteRenderer>();
                ring.sprite = DragonSpriteLibrary.GetRingSprite();
                ring.color = Color.white;
                ring.sortingOrder = 7;
                rings[r] = ring;
            }

            const int bubbleCount = 96;
            SpriteRenderer[] bubbles = new SpriteRenderer[bubbleCount];
            Vector2[] dirs = new Vector2[bubbleCount];
            float[] startRadii = new float[bubbleCount];
            float[] burstSpeeds = new float[bubbleCount];
            float[] offsets = new float[bubbleCount];
            float[] endSizes = new float[bubbleCount];
            for (int i = 0; i < bubbleCount; i++)
            {
                GameObject bObj = new($"EvoDot_{i}");
                bObj.transform.SetParent(transform, false);
                bObj.transform.localPosition = new Vector3(0f, 0.4f, 0.03f);
                bObj.transform.localScale = Vector3.one * 0.05f;
                SpriteRenderer br = bObj.AddComponent<SpriteRenderer>();
                br.sprite = DragonSpriteLibrary.GetBubbleSprite();
                br.color = Color.white;
                br.sortingOrder = 8;
                bubbles[i] = br;
                float ang = (i / (float)bubbleCount) * Mathf.PI * 2f + Random.Range(-0.12f, 0.12f);
                dirs[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)).normalized;
                startRadii[i] = Random.Range(2.8f, 4.8f);
                burstSpeeds[i] = Random.Range(3.6f, 6.5f);
                offsets[i] = Random.value;
                endSizes[i] = Random.Range(0.14f, 0.26f);
            }

            const float chargeDuration = 3.0f;
            const float burstDuration = 1.0f;
            const float duration = chargeDuration + burstDuration;
            float elapsed = 0f;
            bool swapped = false;
            bool sfxPlayed = false;
            Vector3 centerOffset = new(0f, 0.4f, 0.03f);
            ShowFloatingText($"ĐANG TỤ LỰC ({DragonCatalog.ElementName(sp.Element)})...", secondaryColor, 2.8f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                if (!sfxPlayed && elapsed >= 2.4f)
                {
                    sfxPlayed = true;
                    DragonSfxPlayer.Instance?.PlayBreakthrough(0.9f);
                }

                if (elapsed < chargeDuration)
                {
                    // Phase 1 (0 -> 3s): 5 staggered white rings imploding continuously
                    for (int r = 0; r < ringCount; r++)
                    {
                        float wave = Mathf.Repeat(elapsed * 0.85f + (r / (float)ringCount), 1.0f);
                        float implosion = 1f - Mathf.Pow(wave, 1.35f);
                        float ringScale = Mathf.Lerp(0.25f, 4.6f, implosion);
                        rings[r].transform.localScale = Vector3.one * ringScale;
                        rings[r].color = new Color(1f, 1f, 1f, Mathf.Sin(wave * Mathf.PI) * 0.9f);
                    }

                    for (int i = 0; i < bubbleCount; i++)
                    {
                        float dw = Mathf.Repeat(elapsed + offsets[i], 1.0f);
                        float pull = 1f - Mathf.Pow(dw, 1.35f);
                        Vector3 p = new Vector3(dirs[i].x, dirs[i].y, 0f) * (startRadii[i] * pull);
                        bubbles[i].transform.localPosition = centerOffset + p;
                        float dScale = Mathf.Lerp(0.12f, 0.04f, dw);
                        bubbles[i].transform.localScale = Vector3.one * dScale;
                        Color bc = bubbles[i].color;
                        bc.a = Mathf.Sin(dw * Mathf.PI);
                        bubbles[i].color = bc;
                    }
                }
                else
                {
                    // Phase 2 (3s -> 4s): Swap form & explode outward
                    if (!swapped)
                    {
                        swapped = true;
                        RefreshVisuals();
                        PlayGiftBurst();
                        ShowFloatingText($"ĐỘT PHÁ Lv.{Data.level}!", Color.yellow, 3.0f);
                    }

                    float bt = Mathf.Clamp01((elapsed - chargeDuration) / burstDuration);
                    for (int r = 0; r < ringCount; r++)
                    {
                        float rBt = Mathf.Clamp01(bt * 1.25f - r * 0.06f);
                        float easeOut = 1f - Mathf.Pow(1f - rBt, 3f);
                        float ringScale = Mathf.Lerp(0.2f, 7.2f, easeOut);
                        rings[r].transform.localScale = Vector3.one * ringScale;
                        rings[r].color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - rBt) * 0.95f);
                    }

                    float dotEase = 1f - Mathf.Pow(1f - bt, 3f);
                    for (int i = 0; i < bubbleCount; i++)
                    {
                        Vector3 p = new Vector3(dirs[i].x, dirs[i].y, 0f) * (burstSpeeds[i] * dotEase);
                        bubbles[i].transform.localPosition = centerOffset + p;
                        float bScale = Mathf.Lerp(0.05f, endSizes[i], dotEase);
                        bubbles[i].transform.localScale = Vector3.one * bScale;
                        Color bc = bubbles[i].color;
                        bc.a = Mathf.Clamp01(1f - bt * 1.05f);
                        bubbles[i].color = bc;
                    }
                }

                yield return null;
            }

            if (!swapped) RefreshVisuals();
            for (int r = 0; r < ringCount; r++)
                if (rings[r] != null) Destroy(rings[r].gameObject);
            for (int i = 0; i < bubbleCount; i++)
                if (bubbles[i] != null) Destroy(bubbles[i].gameObject);
        }

        public void SetPkArenaPose(Vector3 targetPos, bool faceRight, float freezeSeconds)
        {
            freezeMoveUntil = Time.time + freezeSeconds;
            pkOverrideActive = true;
            pkOverridePos = targetPos;
            pkOverrideFaceRight = faceRight;
            dragonRenderer.flipX = faceRight;
            if (hungryBubbleObj != null) hungryBubbleObj.SetActive(false);
        }

        public void MoveToPkCenter(Vector3 centerPos, float victoryScale = 1.5f)
        {
            pkOverridePos = centerPos;
            victoryScaleMult = victoryScale;
            RefreshVisuals();
        }

        public void ConfigureAsWorldBoss(Vector3 centerPos, float bossScale = 8.0f)
        {
            isWorldBoss = true;
            bossAnchorPos = centerPos;
            nextBossTurnAt = Time.time + Random.Range(2.2f, 3.8f);
            victoryScaleMult = bossScale;
            HomePosition = centerPos;
            transform.position = centerPos;
            EnsureBossRageHud();
            SetPkArenaPose(centerPos, false, 99999f);
            SetFocusedOrder(true);
            SetTopRank(0);
            UpdateTopGlowVisual();
            RefreshVisuals();
        }

        private void EnsureBossRageHud()
        {
            if (pkHudObj == null || bossRageBack != null) return;

            GameObject rBackObj = new("BossRageBack");
            rBackObj.transform.SetParent(pkHudObj.transform, false);
            rBackObj.transform.localPosition = new Vector3(0f, -0.20f, 0f);
            rBackObj.transform.localScale = new Vector3(1.85f, 0.11f, 1f);
            bossRageBack = rBackObj.AddComponent<SpriteRenderer>();
            bossRageBack.sprite = DragonSpriteLibrary.GetWhiteSquare();
            bossRageBack.color = new Color(0.08f, 0.05f, 0.14f, 0.94f);
            bossRageBack.sortingOrder = 19;

            GameObject rFillObj = new("BossRageFill");
            rFillObj.transform.SetParent(rBackObj.transform, false);
            rFillObj.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            bossRageFill = rFillObj.AddComponent<SpriteRenderer>();
            bossRageFill.sprite = DragonSpriteLibrary.GetWhiteSquare();
            bossRageFill.color = new Color(1f, 0.55f, 0.12f);
            bossRageFill.sortingOrder = 20;

            bossRageLabel = CreateText("BossRageLabel", new Vector3(0.92f, 0.12f, -0.01f), 34, new Color(1f, 0.62f, 0.22f), 20, true, 0.044f);
            bossRageLabel.transform.SetParent(pkHudObj.transform, false);
            bossRageLabel.transform.localPosition = new Vector3(0.92f, 0.12f, -0.01f);
            bossRageLabel.anchor = TextAnchor.LowerRight;
            bossRageLabel.alignment = TextAlignment.Right;
        }

        public void BossTurnToward(Vector3 worldPos)
        {
            if (!isWorldBoss) return;
            if (Time.time - bossTurnPopStartAt < 1.35f) return;
            ApplyBossTurn(worldPos.x >= bossAnchorPos.x, allowLunge: true);
            nextBossTurnAt = Time.time + Random.Range(2.8f, 4.6f);
        }

        private void ApplyBossTurn(bool faceRight, bool allowLunge)
        {
            bool changedSide = pkOverrideFaceRight != faceRight;
            pkOverrideFaceRight = faceRight;
            float stepX = (faceRight ? 1f : -1f) * Random.Range(0.55f, 1.35f);
            float stepY = Random.Range(-0.45f, 0.45f);
            pkOverridePos = bossAnchorPos + new Vector3(stepX, stepY, 0f);
            if (changedSide)
                bossTurnPopStartAt = Time.time;

            if (allowLunge && Random.value < 0.42f)
            {
                dashStartAt = Time.time;
                dashDuration = 0.54f;
                dashOffsetTarget = new Vector3((faceRight ? 1f : -1f) * Random.Range(0.85f, 1.35f), Random.Range(-0.22f, 0.22f), 0f);
            }
        }

        public void SetBossLookTarget(Vector3? targetWorldPos)
        {
            bossLookTarget = targetWorldPos;
            if (targetWorldPos.HasValue)
            {
                FaceWorldPoint(targetWorldPos.Value);
                if (Vector2.Distance((Vector2)roamTarget, (Vector2)targetWorldPos.Value) > 11.5f)
                    PickNextRoamTarget();
            }
        }

        public void FaceWorldPoint(Vector3 targetWorldPos)
        {
            if (dragonRenderer == null) return;
            float dx = targetWorldPos.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.05f)
                dragonRenderer.flipX = dx > 0f;
        }

        public void UpdateBossSkillCooldownHud(bool active, float remainingSec = 0f, float totalCdSec = 5f)
        {
            if (pkHudObj != null) pkHudObj.SetActive(false);
            if (!active && bossHpHudActive)
            {
                bossHpHudActive = false;
                RefreshVisuals();
            }
            if (bossSkillCircleObj == null || bossSkillCircleRenderer == null) return;
            bossSkillCircleObj.SetActive(active && !isWorldBoss && !isBossCompact);
            if (!active || isWorldBoss || isBossCompact)
            {
                lastShownCdTenths = -1;
                return;
            }

            float remRatio = totalCdSec > 0.05f ? Mathf.Clamp01(remainingSec / totalCdSec) : 0f;
            Color fillCol = remRatio <= 0.15f
                ? new Color(1f, 0.88f, 0.25f, 1f)
                : new Color(0.22f, 0.85f, 1f, 1f);

            bossSkillCircleProps ??= new MaterialPropertyBlock();
            bossSkillCircleProps.SetFloat("_Progress", 1f - remRatio);
            bossSkillCircleProps.SetColor("_Color", fillCol);
            bossSkillCircleProps.SetColor("_BgColor", new Color(0f, 0f, 0f, 0f));
            bossSkillCircleRenderer.SetPropertyBlock(bossSkillCircleProps);
        }

        public void SetBossDragonHpHud(bool active, float hpPct = 1f, bool wounded = false, int danStack = 0)
        {
            if (isWorldBoss) return;
            if (pkHudObj != null) pkHudObj.SetActive(false);

            bossHpHudActive = active;
            bossHpHudPct = Mathf.Clamp01(hpPct);
            bossHpHudWounded = wounded;

            if (expBarFill != null)
            {
                if (active)
                {
                    expBarFill.transform.localScale = new Vector3(Mathf.Max(0.02f, bossHpHudPct), 0.72f, 1f);
                    expBarFill.transform.localPosition = new Vector3((bossHpHudPct - 1f) * 0.5f, 0f, -0.01f);
                    expBarFill.color = wounded
                        ? new Color(0.55f, 0.55f, 0.6f)
                        : bossHpHudPct > 0.4f
                            ? new Color(0.95f, 0.28f, 0.25f)
                            : new Color(1f, 0.48f, 0.14f);
                }
                else
                {
                    RefreshVisuals();
                }
            }
        }

        public void UpdateBossHudHp(long curHp, long maxHp, float ragePct = 0f, bool rageFlashing = false)
        {
            if (pkHudObj != null) pkHudObj.SetActive(false);
        }

        public void SetPkHud(bool active, float hpPct = 1f, float mult = 1f, Color? fillColor = null)
        {
            if (pkHudObj == null) return;
            pkHudObj.SetActive(active);
            if (!active) return;

            float pct = Mathf.Clamp01(hpPct);
            if (pkHpFill != null)
            {
                pkHpFill.transform.localScale = new Vector3(Mathf.Max(0.001f, pct), 1f, 1f);
                pkHpFill.transform.localPosition = new Vector3((pct - 1f) * 0.5f, 0f, -0.01f);
                if (fillColor.HasValue) pkHpFill.color = fillColor.Value;
            }
            if (pkMultLabel != null)
            {
                pkMultLabel.text = $"x{mult:0.##}";
                pkMultLabel.color = mult > 1.01f ? new Color(1f, 0.86f, 0.25f) : Color.white;
            }
        }

        /// <summary>
        /// Wind-up, dash toward the target, strike and return. Returns seconds until the strike lands.
        /// </summary>
        public float PlayPkDashAttack(Vector3 targetWorldPos, float duration)
        {
            dashStartAt = Time.time;
            dashDuration = Mathf.Clamp(duration, 0.35f, 0.9f);
            Vector3 delta = targetWorldPos - transform.position;
            delta.z = 0f;
            dashOffsetTarget = delta * 0.7f;
            return dashDuration * 0.45f;
        }

        /// <summary>Knockback + shake + color flash when this dragon takes a hit.</summary>
        public void PlayPkHitReact(Vector3 fromWorldPos, float strength, Color flashColor)
        {
            Vector3 dir = transform.position - fromWorldPos;
            dir.z = 0f;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.right;
            knockOffset += dir * (0.32f * strength);
            hitFlashUntil = Time.time + 0.12f + 0.06f * strength;
            hitFlashColor = flashColor;
        }

        private void ResetPkCombatOffset()
        {
            dashStartAt = -10f;
            knockOffset = Vector3.zero;
            hitFlashUntil = 0f;
            if (hitFlashing && dragonRenderer != null) dragonRenderer.color = hitFlashBaseColor;
            hitFlashing = false;
            if (visualRoot != null) visualRoot.localPosition = Vector3.zero;
        }

        private void UpdatePkCombatOffset()
        {
            if (visualRoot == null) return;
            Vector3 offset = Vector3.zero;

            float since = Time.time - dashStartAt;
            if (since >= 0f && since < dashDuration)
            {
                float t = since / dashDuration;
                float k;
                if (t < 0.2f)
                {
                    k = -0.14f * Mathf.Sin(t / 0.2f * Mathf.PI * 0.5f);
                }
                else if (t < 0.45f)
                {
                    float u = (t - 0.2f) / 0.25f;
                    k = Mathf.Lerp(-0.14f, 1f, 1f - (1f - u) * (1f - u) * (1f - u));
                }
                else if (t < 0.55f)
                {
                    k = 1f;
                }
                else
                {
                    float u = (t - 0.55f) / 0.45f;
                    k = Mathf.Lerp(1f, 0f, u * u * (3f - 2f * u));
                }
                offset += dashOffsetTarget * k;

                if (!isWorldBoss && t >= 0.2f && t < 0.5f && Time.time >= nextAfterimageAt)
                {
                    nextAfterimageAt = Time.time + 0.03f;
                    SpawnAfterimage();
                }
            }

            knockOffset = Vector3.Lerp(knockOffset, Vector3.zero, Time.deltaTime * 9f);
            offset += knockOffset;

            bool flashing = Time.time < hitFlashUntil;
            if (flashing) offset += (Vector3)(Random.insideUnitCircle * 0.07f);
            visualRoot.localPosition = offset;

            if (dragonRenderer == null) return;
            if (flashing)
            {
                if (!hitFlashing)
                {
                    hitFlashing = true;
                    hitFlashBaseColor = dragonRenderer.color;
                }
                float f = Mathf.PingPong(Time.time * 28f, 1f);
                Color c = Color.Lerp(hitFlashBaseColor, hitFlashColor, 0.45f + 0.5f * f);
                c.a = hitFlashBaseColor.a;
                dragonRenderer.color = c;
            }
            else if (hitFlashing)
            {
                hitFlashing = false;
                dragonRenderer.color = hitFlashBaseColor;
            }
        }

        private void SpawnAfterimage()
        {
            if (dragonRenderer == null || dragonRenderer.sprite == null) return;
            GameObject ghost = new("DashAfterimage");
            ghost.transform.position = dragonRenderer.transform.position + new Vector3(0f, 0f, 0.01f);
            ghost.transform.rotation = dragonRenderer.transform.rotation;
            SpriteRenderer sr = ghost.AddComponent<SpriteRenderer>();
            sr.sprite = dragonRenderer.sprite;
            sr.flipX = dragonRenderer.flipX;
            sr.sortingOrder = dragonRenderer.sortingOrder - 1;
            Color aura = Data != null ? DragonCatalog.GetSpecies(Data.speciesId).AuraColor : Color.white;
            sr.color = new Color(aura.r, aura.g, aura.b, 0.55f);
            PkVfxFader f = ghost.AddComponent<PkVfxFader>();
            f.Sr = sr;
            f.Life = 0.28f;
            f.StartColor = sr.color;
            f.StartScale = dragonRenderer.transform.lossyScale;
            f.EndScale = dragonRenderer.transform.lossyScale * 0.92f;
            f.FadePower = 1.6f;
            f.Apply();
        }

        /// <summary>Plays this dragon's elemental ambient skill VFX around its current position.</summary>
        public DragonElement PlayAmbientElementSkill(DragonElement? overrideElement = null)
        {
            if (Data == null) return DragonElement.Hoa;
            DragonSpecies sp = DragonCatalog.GetSpecies(Data.speciesId);
            DragonElement el = overrideElement ?? (sp.SecondaryElement.HasValue && Random.value < 0.3f
                ? sp.SecondaryElement.Value
                : sp.Element);
            int dragonOrder = dragonRenderer != null ? dragonRenderer.sortingOrder : 10;
            int order = el == DragonElement.Thuy ? Mathf.Max(4, dragonOrder - 4) : dragonOrder + 2;
            Vector3 fallbackCenter = VisualCenter;
            PkBattleVfx.Instance.PlayAmbientElementVfx(el, fallbackCenter, VisualScale, order,
                () => this != null ? VisualCenter : fallbackCenter);
            return el;
        }

        public void EndPkArena()
        {
            ResetPkCombatOffset();
            pkOverrideActive = false;
            bossLookTarget = null;
            freezeMoveUntil = 0f;
            victoryScaleMult = 1f;
            lastShownCdTenths = -1;
            SetPkHud(false);
            if (overheadPkIconObj != null) overheadPkIconObj.SetActive(false);
            overheadPkUntil = 0f;
            UpdateBossSkillCooldownHud(false);
            HomePosition = transform.position;
            RefreshVisuals();
        }

        public void ShowOverheadPkIcon(float durationSeconds = 2.8f)
        {
            if (overheadPkIconObj == null)
            {
                overheadPkIconObj = new GameObject("OverheadPkIcon");
                overheadPkIconObj.transform.SetParent(transform, false);
                overheadPkIconObj.transform.localPosition = new Vector3(0f, 1.55f, -0.02f);
                SpriteRenderer sr = overheadPkIconObj.AddComponent<SpriteRenderer>();
                sr.sprite = DragonSpriteLibrary.GetClashIconSprite();
                sr.sortingOrder = 25;
            }
            overheadPkUntil = Time.time + Mathf.Max(0.5f, durationSeconds);
            overheadPkIconObj.SetActive(true);
            overheadPkIconObj.transform.localScale = Vector3.one * 0.65f;
        }

        public void PlayPkLunge(Vector3 targetPos)
        {
            HomePosition = transform.position;
            lungeTarget = Vector3.Lerp(HomePosition, targetPos, 0.65f);
            lungeUntil = Time.time + 1.2f;
            if (Mathf.Abs(targetPos.x - transform.position.x) > 0.05f)
                dragonRenderer.flipX = targetPos.x > transform.position.x;
        }

        public void SpawnPkDamagePopup(int damage, bool isAdvantage, Vector3 worldPos)
        {
            Color col = isAdvantage ? new Color(1f, 0.86f, 0.18f) : new Color(1f, 0.30f, 0.28f);
            string label = isAdvantage ? $"-{damage}!" : $"-{damage}";
            if (!isWorldBoss)
            {
                PushOverheadStackedText(label, col, 1.05f, isAdvantage, 50, isAdvantage ? 0.088f : 0.076f, 145);
                return;
            }

            Vector3 localPos = transform.InverseTransformPoint(worldPos);
            localPos.x += Random.Range(-1.45f, 1.45f);
            localPos.y += Random.Range(0.15f, 0.75f);
            localPos.z = -0.05f;
            TextMesh tm = CreateText("PkDmgPopup", localPos, 54, col, 145, false, 0.105f);
            tm.text = label;
            StartCoroutine(AnimateBouncingFloatingText(tm, 3.0f, false));
        }

        public void SpawnPkDamagePopup(int damage, bool isAdvantage)
        {
            Color col = isAdvantage ? new Color(1f, 0.86f, 0.18f) : new Color(1f, 0.30f, 0.28f);
            string label = isAdvantage ? $"-{damage}!" : $"-{damage}";
            if (!isWorldBoss)
            {
                PushOverheadStackedText(label, col, 1.05f, isAdvantage, 50, isAdvantage ? 0.088f : 0.076f, 145);
                return;
            }

            float scale = visualRoot != null ? visualRoot.localScale.x : 1.2f;
            float baseY = scale * 0.78f;
            float jitterX = Random.Range(-0.48f, 0.48f) * Mathf.Max(1f, scale * 0.65f);
            TextMesh tm = CreateText("PkDmgPopup", new Vector3(jitterX, baseY, -0.05f), 54, col, 145, false, 0.105f);
            tm.text = label;
            StartCoroutine(AnimateBouncingFloatingText(tm, 3.0f, false));
        }

        private System.Collections.IEnumerator AnimateDamagePopup(TextMesh tm)
        {
            if (tm == null) yield break;
            Vector3 startPos = tm.transform.localPosition;
            Color baseCol = tm.color;
            const float duration = 0.85f;
            float elapsed = 0f;

            while (elapsed < duration && tm != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float pop = t < 0.18f
                    ? Mathf.Lerp(1.75f, 1.15f, t / 0.18f)
                    : 1.15f;
                tm.transform.localScale = Vector3.one * pop;
                tm.transform.localPosition = startPos + new Vector3(0f, 1.25f * (1f - (1f - t) * (1f - t)), 0f);
                Color c = baseCol;
                c.a = t > 0.55f ? Mathf.Clamp01(1f - (t - 0.55f) / 0.45f) : 1f;
                tm.color = c;
                yield return null;
            }

            if (tm != null)
            {
                activeStackedPopups.Remove(tm);
                Destroy(tm.gameObject);
            }
        }

        private void PickNextRoamTarget()
        {
            if (bossLookTarget.HasValue)
            {
                Vector3 c = bossLookTarget.Value;
                float ang = Mathf.Lerp(-Mathf.PI * 0.92f, -Mathf.PI * 0.08f, Random.value);
                float rx = Random.Range(5.4f, 10.6f);
                float ry = Random.Range(4.0f, 8.0f);
                roamTarget = c + new Vector3(Mathf.Cos(ang) * rx, Mathf.Sin(ang) * ry, 0f);
                roamSpeed = Random.Range(0.35f, 0.65f);
                return;
            }

            float padX = 2.8f;
            float padY = 2.2f;
            float topCeilingY = worldBounds.yMax - worldBounds.height * 0.20f;
            float minX = worldBounds.width > padX * 2f ? worldBounds.xMin + padX : -10f;
            float maxX = worldBounds.width > padX * 2f ? worldBounds.xMax - padX : 10f;
            float minY = worldBounds.height > padY * 2f ? worldBounds.yMin + padY : -6f;
            float maxY = worldBounds.height > padY * 2f ? Mathf.Min(worldBounds.yMax - padY, topCeilingY - 0.8f) : 5f;
            if (maxY < minY) maxY = minY;

            // Sample 8 candidates and pick the one farthest from other active dragons to avoid clumping
            Vector3 bestCandidate = new(Random.Range(minX, maxX), Random.Range(minY, maxY), 0f);
            if (mapTerrain != null && mapTerrain.GetRandomWalkablePosition(out Vector2 initialWalkable))
                bestCandidate = new Vector3(initialWalkable.x, initialWalkable.y, 0f);

            float bestMinSq = -1f;
            const int candidateCount = 8;
            for (int c = 0; c < candidateCount; c++)
            {
                Vector3 cand;
                if (mapTerrain != null && mapTerrain.GetRandomWalkablePosition(out Vector2 wPos))
                    cand = new Vector3(wPos.x, wPos.y, 0f);
                else
                    cand = new(Random.Range(minX, maxX), Random.Range(minY, maxY), 0f);

                float minSq = float.MaxValue;
                for (int i = 0; i < ActiveActors.Count; i++)
                {
                    DragonActor other = ActiveActors[i];
                    if (other == null || other == this || other.isWorldBoss || !other.gameObject.activeInHierarchy) continue;
                    float dHome = ((Vector2)(other.HomePosition - cand)).sqrMagnitude;
                    float dTarget = ((Vector2)(other.roamTarget - cand)).sqrMagnitude;
                    float dMin = Mathf.Min(dHome, dTarget);
                    if (dMin < minSq) minSq = dMin;
                }
                if (minSq > bestMinSq)
                {
                    bestMinSq = minSq;
                    bestCandidate = cand;
                }
            }

            roamTarget = bestCandidate;
            roamSpeed = Random.Range(0.55f, 1.05f);
            roamDeadline = Time.time + Random.Range(5.0f, 9.5f);

            if (mapTerrain != null)
            {
                mapTerrain.FindPath(HomePosition, roamTarget, pathWaypoints);
                pathWaypointIdx = 0;
            }
            else
            {
                pathWaypoints.Clear();
                pathWaypointIdx = 0;
            }
        }

        public void PlayBossAction(string actionName, float durationSeconds)
        {
            if (!isWorldBoss || flipbook == null) return;
            Sprite[] actionFrames = DragonSpriteLibrary.GetBossActionFrames(actionName);
            if (actionFrames == null || actionFrames.Length == 0) return;

            float safeDur = Mathf.Max(0.4f, durationSeconds);
            float fps = actionFrames.Length / safeDur;
            flipbook.SetFrames(actionFrames, fps, preserveStride: false);
            flipbook.SetPlaybackSpeed(1f);
            bossActionRevertAt = Time.time + safeDur;
        }

        private void Update()
        {
            if (overheadPkIconObj != null && overheadPkIconObj.activeSelf)
            {
                if (Time.time >= overheadPkUntil)
                {
                    overheadPkIconObj.SetActive(false);
                }
                else
                {
                    float pulse = 0.65f + Mathf.Sin(Time.time * 12f) * 0.08f;
                    overheadPkIconObj.transform.localScale = Vector3.one * pulse;
                }
            }
            if (isWorldBoss && bossActionRevertAt > 0f && Time.time >= bossActionRevertAt)
            {
                bossActionRevertAt = -1f;
                loadedSpriteKey = null;
                RefreshVisuals();
            }
            if (floatingText.gameObject.activeSelf)
            {
                if (Time.time >= floatingTextUntil)
                {
                    floatingText.gameObject.SetActive(false);
                    floatingText.transform.localScale = Vector3.one;
                    floatingTextBelowFeet = false;
                    floatingTextBlink = false;
                }
                else
                {
                    if (floatingTextBelowFeet)
                    {
                        float zoom = 1.0f + Mathf.Sin(Time.time * 7.5f) * 0.24f;
                        floatingText.transform.localScale = Vector3.one * zoom;
                    }
                    if (floatingTextBlink)
                    {
                        float blinkWave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f);
                        Color c = Color.Lerp(floatingTextBaseColor, Color.white, blinkWave);
                        c.a = blinkWave > 0.25f ? 1f : 0.22f;
                        floatingText.color = c;
                    }
                }
            }

            float bob = isWorldBoss
                ? Mathf.Sin(Time.time * 1.85f + phase) * 0.22f
                : Mathf.Sin(Time.time * 2.4f + phase) * 0.12f;

            if (isWorldBoss && Time.time >= nextBossTurnAt)
            {
                nextBossTurnAt = Time.time + Random.Range(2.5f, 4.4f);
                bool nextFaceRight = Random.value < 0.82f ? !pkOverrideFaceRight : pkOverrideFaceRight;
                ApplyBossTurn(nextFaceRight, allowLunge: true);
            }

            if (topRank is >= 1 and <= 3 && !isDimmed && topGlowBack != null && topGlowBack.gameObject.activeSelf)
            {
                float baseScale = topRank switch { 1 => 3.9f, 2 => 3.4f, _ => 3.0f };
                float pulse = 1f + Mathf.Sin(Time.time * 3.2f + phase) * 0.09f;
                topGlowBack.transform.Rotate(0f, 0f, Time.deltaTime * (topRank == 1 ? 26f : 18f));
                topGlowBack.transform.localScale = Vector3.one * (baseScale * pulse);
                if (topGlowRing != null)
                    topGlowRing.transform.localScale = Vector3.one * (baseScale * 0.92f * (1f + Mathf.Cos(Time.time * 2.6f + phase) * 0.06f));

                Color rankCol = topRank switch
                {
                    1 => new Color(1f, 0.88f, 0.25f, 1f),
                    2 => new Color(0.75f, 0.94f, 1f, 1f),
                    _ => new Color(1f, 0.62f, 0.25f, 1f)
                };
                Color spAura = Data != null ? DragonCatalog.GetSpecies(Data.speciesId).AuraColor : rankCol;

                if (topPulseRings != null)
                {
                    for (int i = 0; i < topPulseRings.Length; i++)
                    {
                        SpriteRenderer r = topPulseRings[i];
                        if (r == null) continue;
                        float rt = Mathf.Repeat(Time.time * 0.36f + i / (float)topPulseRings.Length + phase * 0.1f, 1f);
                        float rScale = Mathf.Lerp(0.85f, baseScale * 1.18f, rt);
                        r.transform.localScale = Vector3.one * rScale;
                        Color rc = Color.Lerp(rankCol, Color.white, 0.25f);
                        rc.a = Mathf.Sin(rt * Mathf.PI) * 0.36f;
                        r.color = rc;
                    }
                }

                if (topDots != null)
                {
                    float maxDist = baseScale * 0.56f;
                    for (int i = 0; i < topDots.Length; i++)
                    {
                        SpriteRenderer dot = topDots[i];
                        if (dot == null) continue;
                        float dt = Mathf.Repeat(Time.time * topDotSpeeds[i] + topDotPhases[i], 1f);
                        Vector2 dir = topDotDirs[i];
                        float dist = Mathf.Lerp(0.28f, maxDist, dt);
                        dot.transform.localPosition = new Vector3(dir.x * dist, 0.45f + dir.y * dist, 0.06f);
                        dot.transform.localScale = Vector3.one * (topDotSizes[i] * (1f - dt * 0.42f));
                        Color dc = rankCol;
                        dc.a = Mathf.Sin(dt * Mathf.PI) * 0.82f;
                        dot.color = dc;
                    }
                }
            }

            bool isWalking = false;
            float strideBounce = 0f;
            float walkTiltDeg = 0f;

            if (Time.time < lungeUntil)
            {
                float t = Mathf.PingPong((lungeUntil - Time.time) * 3.5f, 1f);
                Vector3 lungePos = Vector3.Lerp(HomePosition, lungeTarget, t) + new Vector3(0f, bob, 0f);
                transform.position = Vector3.Lerp(transform.position, lungePos, Time.deltaTime * 10f);
            }
            else if (pkOverrideActive && Time.time < freezeMoveUntil)
            {
                HomePosition = Vector3.Lerp(HomePosition, pkOverridePos, Time.deltaTime * 4.5f);
                dragonRenderer.flipX = pkOverrideFaceRight;
                Vector3 desiredPos = HomePosition + new Vector3(0f, bob, 0f);
                transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * 6f);
            }
            else
            {
                if (pkOverrideActive && Time.time >= freezeMoveUntil)
                    pkOverrideActive = false;
                if (Time.time >= freezeMoveUntil && Time.time >= roamPauseUntil)
                {
                    Vector2 currentXY = new(HomePosition.x, HomePosition.y);
                    Vector2 targetXY = (mapTerrain != null && !bossLookTarget.HasValue && pathWaypointIdx < pathWaypoints.Count)
                        ? pathWaypoints[pathWaypointIdx]
                        : new Vector2(roamTarget.x, roamTarget.y);
                    Vector2 delta = targetXY - currentXY;
                    float dist = delta.magnitude;

                    if (dist < 0.35f && mapTerrain != null && !bossLookTarget.HasValue && pathWaypointIdx + 1 < pathWaypoints.Count)
                    {
                        pathWaypointIdx++;
                        targetXY = pathWaypoints[pathWaypointIdx];
                        delta = targetXY - currentXY;
                        dist = delta.magnitude;
                    }

                    if (dist < 0.35f || (!bossLookTarget.HasValue && Time.time >= roamDeadline))
                    {
                        roamPauseUntil = Time.time + Random.Range(1.8f, 4.0f);
                        PickNextRoamTarget();
                    }
                    else
                    {
                        float speedScale = Data != null && DragonCatalog.GetSkState(Data.sk) == SkState.Exhausted ? 0.45f : 1f;
                        Vector2 step = delta.normalized * (roamSpeed * speedScale * Time.deltaTime);
                        if (step.magnitude > dist) step = delta;

                        Vector2 nextXY = currentXY + step;
                        if (mapTerrain != null && !bossLookTarget.HasValue && !mapTerrain.IsWalkable(nextXY))
                        {
                            // Try wall-slide along X or Y before re-picking
                            Vector2 slideX = new(currentXY.x + step.x, currentXY.y);
                            Vector2 slideY = new(currentXY.x, currentXY.y + step.y);
                            if (Mathf.Abs(step.x) > 0.001f && mapTerrain.IsWalkable(slideX))
                                nextXY = slideX;
                            else if (Mathf.Abs(step.y) > 0.001f && mapTerrain.IsWalkable(slideY))
                                nextXY = slideY;
                            else
                            {
                                nextXY = currentXY;
                                PickNextRoamTarget();
                            }
                        }

                        if ((nextXY - currentXY).sqrMagnitude > 0.000001f)
                        {
                            isWalking = true;
                            HomePosition = new Vector3(nextXY.x, nextXY.y, HomePosition.z);
                            if (!bossLookTarget.HasValue && Mathf.Abs(nextXY.x - currentXY.x) > 0.001f)
                                dragonRenderer.flipX = (nextXY.x - currentXY.x) > 0f;
                        }
                    }
                }

                // Normal mode: soft separation steering + enforce map terrain & top 20% exclusion zone
                if (!isWorldBoss && !bossLookTarget.HasValue && Time.time >= freezeMoveUntil && worldBounds.width > 1f)
                {
                    const float minSep = 3.2f;
                    const float minSepSq = minSep * minSep;
                    Vector2 push = Vector2.zero;
                    for (int i = 0; i < ActiveActors.Count; i++)
                    {
                        DragonActor other = ActiveActors[i];
                        if (other == null || other == this || other.isWorldBoss || !other.gameObject.activeInHierarchy) continue;
                        Vector2 diff = (Vector2)(HomePosition - other.HomePosition);
                        float dSq = diff.sqrMagnitude;
                        if (dSq > 0.0001f && dSq < minSepSq)
                        {
                            float d = Mathf.Sqrt(dSq);
                            push += (diff / d) * ((minSep - d) / minSep);
                        }
                    }
                    float clampMinX = worldBounds.xMin + 2.0f;
                    float clampMaxX = worldBounds.xMax - 2.0f;
                    float clampMinY = worldBounds.yMin + 1.5f;
                    float topCeilingY = worldBounds.yMax - worldBounds.height * 0.20f;

                    if (push.sqrMagnitude > 0.0001f)
                    {
                        if (HomePosition.x <= clampMinX + 0.15f && push.x < 0f) push.x = 0.25f;
                        else if (HomePosition.x >= clampMaxX - 0.15f && push.x > 0f) push.x = -0.25f;

                        if (HomePosition.y <= clampMinY + 0.15f && push.y < 0f) push.y = 0.25f;
                        else if (HomePosition.y >= topCeilingY - 0.15f && push.y > 0f) push.y = -0.25f;

                        if (push.sqrMagnitude > 1.44f)
                            push = push.normalized * 1.2f;

                        Vector2 pushedPos = new Vector2(HomePosition.x, HomePosition.y) + push * (Time.deltaTime * 0.85f);
                        if (mapTerrain == null || mapTerrain.IsWalkable(pushedPos))
                            HomePosition = new Vector3(pushedPos.x, pushedPos.y, HomePosition.z);
                    }

                    if (mapTerrain != null)
                    {
                        Vector2 safePos = mapTerrain.ClampAndPushOutOfBlocked(new Vector2(HomePosition.x, HomePosition.y));
                        HomePosition = new Vector3(safePos.x, safePos.y, HomePosition.z);
                    }
                    else
                    {
                        bool hitLeft = HomePosition.x < clampMinX;
                        bool hitRight = HomePosition.x > clampMaxX;
                        bool hitBottom = HomePosition.y < clampMinY;
                        bool hitTop = HomePosition.y > topCeilingY;

                        HomePosition = new Vector3(
                            Mathf.Clamp(HomePosition.x, clampMinX, clampMaxX),
                            Mathf.Clamp(HomePosition.y, clampMinY, topCeilingY),
                            HomePosition.z);

                        bool headingIntoEdge =
                            (hitLeft && roamTarget.x <= clampMinX + 0.5f) ||
                            (hitRight && roamTarget.x >= clampMaxX - 0.5f) ||
                            (hitBottom && roamTarget.y <= clampMinY + 0.5f) ||
                            (hitTop && roamTarget.y >= topCeilingY - 0.5f);

                        if ((hitLeft || hitRight || hitBottom || hitTop) && (headingIntoEdge || Time.time >= nextEdgeRepickAt))
                        {
                            nextEdgeRepickAt = Time.time + 0.75f;
                            PickNextRoamTarget();
                        }
                    }
                }

                if (bossLookTarget.HasValue && Mathf.Abs(bossLookTarget.Value.x - HomePosition.x) > 0.05f)
                    dragonRenderer.flipX = bossLookTarget.Value.x > HomePosition.x;

                float targetElevation = (!isWorldBoss && !pkOverrideActive && mapTerrain != null)
                    ? mapTerrain.SampleElevation(HomePosition)
                    : 0f;
                currentElevation = Mathf.Lerp(currentElevation, targetElevation, Time.deltaTime * 10f);

                if (isWorldBoss)
                {
                    strideBounce = bob;
                }
                else if (isWalking)
                {
                    stridePhase += Time.deltaTime * (7.5f + roamSpeed * 4.5f);
                    strideBounce = Mathf.Abs(Mathf.Sin(stridePhase)) * 0.065f;
                    walkTiltDeg = Mathf.Sin(stridePhase) * 2.4f;
                }

                Vector3 desiredPos = HomePosition + new Vector3(0f, currentElevation + strideBounce, 0f);
                transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * 10f);

                if (shadowRenderer != null)
                {
                    shadowRenderer.gameObject.SetActive(!isWorldBoss && !isBossCompact && !isDimmed);
                    shadowRenderer.transform.localPosition = new Vector3(0f, -strideBounce * 0.85f - 0.06f, 0.05f);
                    float shadowWidth = Mathf.Max(0.85f, 1.18f - strideBounce * 1.6f);
                    shadowRenderer.transform.localScale = new Vector3(shadowWidth, 0.38f, 1f);
                }

                if (!isFocusedOrder && !isWorldBoss && worldBounds.height > 0.1f)
                {
                    int curDepth = Mathf.Clamp(Mathf.RoundToInt((worldBounds.yMax - HomePosition.y) * 4f), 0, 120);
                    if (curDepth != lastDepthOrder)
                        ApplySortingOrders();
                }
            }

            UpdatePkCombatOffset();

            if (Time.time < burstUntil)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 18f) * 0.12f;
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 12f) * (isWorldBoss ? 4.2f : 6f));
                if (!isWorldBoss && auraRenderer != null)
                    auraRenderer.transform.localScale = Vector3.one * (3.2f * pulse);
            }
            else if (isWorldBoss)
            {
                float turnElapsed = Time.time - bossTurnPopStartAt;
                if (turnElapsed >= 0f && turnElapsed < 0.32f)
                {
                    float u = turnElapsed / 0.32f;
                    float sx = 1f - Mathf.Sin(u * Mathf.PI) * 0.16f;
                    float sy = 1f + Mathf.Sin(u * Mathf.PI) * 0.07f;
                    if (dragonRenderer != null)
                        dragonRenderer.transform.localScale = new Vector3(sx, sy, 1f);
                    float lean = (pkOverrideFaceRight ? -1f : 1f) * Mathf.Sin(u * Mathf.PI) * 4.5f;
                    visualRoot.localRotation = Quaternion.Euler(0f, 0f, lean);
                }
                else
                {
                    if (dragonRenderer != null)
                        dragonRenderer.transform.localScale = Vector3.one;
                    float idleSway = Mathf.Sin(Time.time * 1.4f + phase) * 1.8f;
                    visualRoot.localRotation = Quaternion.Euler(0f, 0f, idleSway);
                }
            }
            else if (isWalking)
            {
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, walkTiltDeg);
                if (dragonRenderer != null)
                    dragonRenderer.transform.localScale = Vector3.one;
            }
            else
            {
                visualRoot.localRotation = Quaternion.identity;
                if (dragonRenderer != null)
                {
                    float breathY = 1f + Mathf.Sin(Time.time * 2.2f + phase) * 0.015f;
                    dragonRenderer.transform.localScale = new Vector3(1f, breathY, 1f);
                }
            }
        }

        private TextMesh CreateText(string name, Vector3 pos, int fontSize, Color color, int sortingOrder, bool richText = false, float charSize = 0.045f)
        {
            GameObject go = new(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            TextMesh tm = go.AddComponent<TextMesh>();
            Font f = DragonSpriteLibrary.GetDragonInfoFont();
            if (f != null)
            {
                tm.font = f;
                go.GetComponent<MeshRenderer>().sharedMaterial = f.material;
            }
            tm.richText = richText;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = fontSize;
            tm.characterSize = charSize;
            tm.fontStyle = FontStyle.Normal;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sortingOrder = sortingOrder;
            return tm;
        }
    }
}

