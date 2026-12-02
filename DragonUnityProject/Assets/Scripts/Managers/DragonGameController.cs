using System.Collections.Generic;
using UnityEngine;

namespace TikTokLiveGame
{
    public sealed class DragonGameController : MonoBehaviour
    {
        private TikTokWebSocketClient client;
        private DragonManager dragonManager;
        private readonly List<FeedItem> feed = new();

        private string tiktokUsername = "";
        private string connectionStatus = "Đang chờ TikTokBridge...";
        private string bannerText = "";
        private float bannerUntil;
        private DragonPlayerData focusedDragon;

        private bool controlsVisible = false;
        private bool hudVisible = true;
        private bool chromaMode;
        private bool demoAutoLike;
        private float nextDemoLikeAt;
        private int demoCounter = 1;
        private string demoCountInput = "10";

        private bool stylesReady;
        private GUIStyle panelStyle;
        private GUIStyle titleStyle;
        private GUIStyle labelStyle;
        private GUIStyle smallStyle;
        private GUIStyle controlSmallStyle;
        private GUIStyle buttonStyle;
        private GUIStyle inputStyle;
        private GUIStyle bannerStyle;
        private GUIStyle top5RowStyle;
        private GUIStyle feedStyle;
        private Texture2D skBackTex;
        private Texture2D skFillTex;
        private Texture2D top5BoardTex;
        private Texture2D top5BossBoardTex;
        private Texture2D focusedCardTex;
        private Texture2D guideBoardTex;
        private Texture2D bossFrameTex;
        private Texture2D bossHonorBoardTex;
        private Texture2D gameLogoTex;
        private Texture2D bossBadgeBoardTex;
        private Texture2D x2ExpBadgeBoardTex;
        private Texture2D bossSkBadgeBoardTex;
        private Texture2D bossMaskBodyTex;
        private Texture2D bossMaskCapTex;
        private Texture2D bossHpBodyTex;
        private Texture2D bossHpCapTex;
        private Texture2D bossRageBodyTex;
        private Texture2D bossRageCapTex;
        private Texture2D bossFlashBodyTex;
        private Texture2D bossFlashCapTex;
        private float top5BoardBottomY = 86f;
        private float guideBoardBottomY = 260f;
        private GameObject worldFeedRoot;
        private readonly TextMesh[] worldFeedLabels = new TextMesh[3];
        private bool worldFeedVisible = true;
        private float lastGuiScale = 1f;
        private float lastGuiW = 540f;
        private float lastGuiH = 960f;

        public void Initialize(TikTokWebSocketClient wsClient, DragonManager manager)
        {
            client = wsClient;
            dragonManager = manager;
            tiktokUsername = PlayerPrefs.GetString("TikTokUsername", string.Empty);

            client.EventReceived += HandleLiveEvent;
            dragonManager.FeedMessage += AddFeed;
            dragonManager.BannerMessage += ShowBanner;
            dragonManager.FocusedDragonChanged += d => focusedDragon = d;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) controlsVisible = !controlsVisible;
            if (Input.GetKeyDown(KeyCode.F2)) ToggleChroma();
            if (Input.GetKeyDown(KeyCode.F3)) hudVisible = !hudVisible;
            if (Input.GetKeyDown(KeyCode.F11)) Screen.fullScreen = !Screen.fullScreen;

            if (demoAutoLike && dragonManager != null && Time.unscaledTime >= nextDemoLikeAt)
            {
                nextDemoLikeAt = Time.unscaledTime + 0.55f;
                DragonPlayerData d = dragonManager.GetRandomDragon();
                if (d != null)
                {
                    dragonManager.HandleEvent(new TikTokEvent
                    {
                        type = "like",
                        userId = d.userId,
                        uniqueId = d.uniqueId,
                        nickname = d.nickname,
                        likeCount = Random.Range(10, 45)
                    });
                }
            }

            for (int i = feed.Count - 1; i >= 0; i--)
                if (Time.unscaledTime - feed[i].Time > 10f) feed.RemoveAt(i);
        }

        private void HandleLiveEvent(TikTokEvent ev)
        {
            if (ev.type == "status") connectionStatus = ev.message;
            dragonManager.HandleEvent(ev);
        }

        private void AddFeed(string text, Color color)
        {
            feed.Add(new FeedItem { Text = text, Color = color, Time = Time.unscaledTime });
            while (feed.Count > 3) feed.RemoveAt(0);
        }

        private void ShowBanner(string text)
        {
            bannerText = text;
            bannerUntil = Time.unscaledTime + 4f;
        }

        private void ToggleChroma()
        {
            chromaMode = !chromaMode;
            if (Camera.main != null)
                Camera.main.backgroundColor = chromaMode ? new Color(0f, 1f, 0f, 1f) : new Color(0.05f, 0.07f, 0.12f, 1f);
        }

        private void OnGUI()
        {
            if (DragonMapZoneEditor.IsAnyEditorActive) return;
            EnsureStyles();
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 540f, Screen.height / 960f), 0.75f, 1.5f);
            Matrix4x4 prev = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            float h = Screen.height / scale;
            lastGuiScale = scale;
            lastGuiW = w;
            lastGuiH = h;

            top5BoardBottomY = 86f;
            bool inBossHonor = dragonManager != null &&
                               dragonManager.ActiveBossState != null &&
                               dragonManager.ActiveBossState.IsVictoryPhase &&
                               dragonManager.ActiveBossState.HonorSpotlightActive;
            worldFeedVisible = hudVisible && !inBossHonor;
            if (hudVisible)
            {
                DrawHeader(w);
                if (!inBossHonor)
                    DrawTop5Board(w);
                DrawFocusedDragonCard(w, h);
                if (!inBossHonor)
                    DrawGuideBoard(w, h);
                DrawBossCountdownBoard(w, h);
                DrawBossOverlay(w, h);
            }
            if (controlsVisible) DrawControls(w);

            if (Time.unscaledTime < bannerUntil && !string.IsNullOrEmpty(bannerText))
                GUI.Box(new Rect(18f, 108f, w - 36f, 54f), bannerText, bannerStyle);

            GUI.matrix = prev;
        }

        private void DrawHeader(float w)
        {
            if (gameLogoTex != null)
            {
                float maxW = Mathf.Min(480f, w - 16f);
                float maxH = 106f;
                float aspect = gameLogoTex.width / (float)Mathf.Max(1, gameLogoTex.height);
                float drawW = maxW;
                float drawH = drawW / aspect;
                if (drawH > maxH)
                {
                    drawH = maxH;
                    drawW = drawH * aspect;
                }
                float x = (w - drawW) * 0.5f;
                float y = 2f;
                GUI.DrawTexture(new Rect(x, y, drawW, drawH), gameLogoTex, ScaleMode.ScaleToFit, true);
                return;
            }

            const int totalH = 68;
            Color topColor = new(1f, 0.90f, 0.15f);
            Color midColor = new(1f, 0.48f, 0.08f);
            Color botColor = new(0.92f, 0.10f, 0.10f);

            for (int s = 0; s < totalH; s++)
            {
                float t = s / (float)(totalH - 1);
                GUI.BeginGroup(new Rect(8f, 12f + s, w - 16f, 1f));
                GUI.color = t < 0.5f
                    ? Color.Lerp(topColor, midColor, t * 2f)
                    : Color.Lerp(midColor, botColor, (t - 0.5f) * 2f);
                GUI.Label(new Rect(0f, -s, w - 16f, 96f), "LONG TỘC ĐẠI CHIẾN", titleStyle);
                GUI.EndGroup();
            }
            GUI.color = Color.white;
        }

        private void DrawTop5Board(float w)
        {
            if (dragonManager == null) return;

            BossUiState bossState = dragonManager.ActiveBossState;
            if (bossState != null)
            {
                DrawBossTop5DamageBoard(w, bossState);
                return;
            }

            if (dragonManager.Count == 0) return;

            List<DragonPlayerData> top = new(dragonManager.GetTopDragons(5));
            if (top.Count == 0) return;

            if (top5BoardTex != null)
            {
                float boxW = Mathf.Min(260f, w * 0.49f);
                float boxH = boxW * (top5BoardTex.height / (float)top5BoardTex.width);
                float x = w - boxW - 8f;
                const float y = 86f;
                top5BoardBottomY = y + boxH;

                GUI.DrawTexture(new Rect(x, y, boxW, boxH), top5BoardTex, ScaleMode.ScaleToFit, true);

                float[] rowCenters = { 0.4665f, 0.5770f, 0.6799f, 0.7816f, 0.8849f };
                float rowH = boxH * 0.082f;
                float textX = x + boxW * 0.262f;
                float textW = boxW * 0.665f;

                for (int i = 0; i < top.Count && i < 5; i++)
                {
                    DragonPlayerData d = top[i];
                    DragonSpecies sp = DragonCatalog.GetSpecies(d.speciesId);
                    string el = DragonCatalog.FormatElements(sp);
                    float rowY = y + boxH * rowCenters[i] - rowH * 0.5f;

                    GUI.color = i switch
                    {
                        0 => new Color(1f, 0.92f, 0.35f),
                        1 => new Color(0.88f, 0.94f, 1f),
                        2 => new Color(1f, 0.72f, 0.42f),
                        _ => Color.white
                    };
                    GUI.Label(new Rect(textX, rowY, textW, rowH),
                        $"{DragonNameFilter.MaskBanned(d.nickname)} [{el}] Lv.{d.level}", top5RowStyle);
                }
                GUI.color = Color.white;
                return;
            }

            const float fallbackW = 248f;
            float fx = w - fallbackW - 14f;
            const float fy = 104f;
            int idx = 0;
            float fRowH = 22f;
            float fallbackH = 34f + top.Count * fRowH;
            top5BoardBottomY = fy + fallbackH;
            GUI.Box(new Rect(fx, fy, fallbackW, fallbackH), GUIContent.none, panelStyle);
            GUI.color = new Color(1f, 0.85f, 0.25f);
            GUI.Label(new Rect(fx + 10f, fy + 6f, fallbackW - 20f, 22f), "TOP 5 RỒNG MẠNH", labelStyle);
            GUI.color = Color.white;

            foreach (DragonPlayerData d in top)
            {
                DragonSpecies sp = DragonCatalog.GetSpecies(d.speciesId);
                string el = DragonCatalog.FormatElements(sp);
                GUI.color = idx switch
                {
                    0 => new Color(1f, 0.86f, 0.25f),
                    1 => new Color(0.85f, 0.9f, 0.98f),
                    2 => new Color(1f, 0.65f, 0.35f),
                    _ => Color.white
                };
                GUI.Label(new Rect(fx + 10f, fy + 28f + idx * fRowH, fallbackW - 20f, fRowH),
                    $"#{idx + 1} {DragonNameFilter.MaskBanned(d.nickname)} [{el}] Lv.{d.level}", smallStyle);
                idx++;
            }
            GUI.color = Color.white;
        }

        private void DrawBossTop5DamageBoard(float w, BossUiState bossState)
        {
            Texture2D boardTex = top5BossBoardTex != null ? top5BossBoardTex : top5BoardTex;
            List<BossDamageEntry> list = bossState.TopDamagers;

            if (boardTex != null)
            {
                bool hasCustomBossBoard = top5BossBoardTex != null;
                float boxW = hasCustomBossBoard ? Mathf.Min(256f, w * 0.48f) : Mathf.Min(260f, w * 0.49f);
                float boxH = boxW * (boardTex.height / (float)boardTex.width);
                float x = w - boxW - 8f;
                const float y = 86f;

                GUI.DrawTexture(new Rect(x, y, boxW, boxH), boardTex, ScaleMode.ScaleToFit, true);

                // Mode subtitle pill under the reused top5_board.png until top5_boss_board.png is added
                if (top5BossBoardTex == null)
                {
                    Rect badgeRect = new(x + boxW * 0.08f, y + boxH + 2f, boxW * 0.84f, 18f);
                    GUI.Box(badgeRect, GUIContent.none, panelStyle);
                    GUIStyle badgeStyle = new(smallStyle) { fontSize = 10, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.86f, 0.28f) } };
                    GUI.Label(badgeRect, "⚔ TOP 5 SÁT THƯƠNG BOSS ⚔", badgeStyle);
                    top5BoardBottomY = badgeRect.yMax + 2f;
                }
                else
                {
                    top5BoardBottomY = y + boxH;
                }

                float[] rowCenters = hasCustomBossBoard
                    ? new[] { 0.4245f, 0.5455f, 0.6664f, 0.7912f, 0.9183f }
                    : new[] { 0.4672f, 0.5732f, 0.6771f, 0.7788f, 0.8800f };
                float rowH = boxH * (hasCustomBossBoard ? 0.076f : 0.082f);
                float textX = x + boxW * (hasCustomBossBoard ? 0.265f : 0.245f);
                float textW = boxW * (hasCustomBossBoard ? 0.615f : 0.68f);

                GUIStyle bossRowStyle = new(top5RowStyle)
                {
                    fontSize = hasCustomBossBoard ? 12 : top5RowStyle.fontSize
                };

                for (int i = 0; i < list.Count && i < 5; i++)
                {
                    BossDamageEntry e = list[i];
                    float rowY = y + boxH * rowCenters[i] - rowH * 0.5f;
                    Color rowCol = i switch
                    {
                        0 => new Color(1f, 0.92f, 0.35f),
                        1 => new Color(0.88f, 0.94f, 1f),
                        2 => new Color(1f, 0.72f, 0.42f),
                        _ => Color.white
                    };
                    bossRowStyle.normal.textColor = rowCol;
                    DrawBossShadowLabel(new Rect(textX, rowY, textW, rowH),
                        $"{DragonNameFilter.MaskBanned(e.Nickname)} • {FormatCompactNumber(e.Damage)} ({e.SharePct:0}%)", bossRowStyle);
                }
                GUI.color = Color.white;
                return;
            }

            const float fallbackW = 248f;
            float fx = w - fallbackW - 14f;
            const float fy = 104f;
            const float fRowH = 22f;
            int rows = Mathf.Max(1, list.Count);
            float fallbackH = 34f + rows * fRowH;
            top5BoardBottomY = fy + fallbackH;
            GUI.Box(new Rect(fx, fy, fallbackW, fallbackH), GUIContent.none, panelStyle);
            GUI.color = new Color(1f, 0.55f, 0.25f);
            GUI.Label(new Rect(fx + 10f, fy + 6f, fallbackW - 20f, 22f), "TOP 5 SÁT THƯƠNG BOSS", labelStyle);
            GUI.color = Color.white;

            for (int i = 0; i < list.Count && i < 5; i++)
            {
                BossDamageEntry e = list[i];
                GUI.color = i == 0 ? new Color(1f, 0.86f, 0.25f) : Color.white;
                GUI.Label(new Rect(fx + 10f, fy + 28f + i * fRowH, fallbackW - 20f, fRowH),
                    $"#{i + 1} {DragonNameFilter.MaskBanned(e.Nickname)} • {FormatCompactNumber(e.Damage)} ({e.SharePct:0}%)", smallStyle);
            }
            GUI.color = Color.white;
        }

        private static string FormatCompactNumber(long val)
        {
            if (val >= 1_000_000) return $"{val / 1_000_000f:0.#}M";
            if (val >= 10_000) return $"{val / 1_000f:0.#}K";
            return val.ToString("N0");
        }

        private void DrawBossCountdownBoard(float w, float h)
        {
            if (dragonManager == null || dragonManager.IsPkActive || controlsVisible) return;

            if (dragonManager.IsBossModeActive)
            {
                if (bossSkBadgeBoardTex == null) return;
                bool dimmed = dragonManager.IsSpotlightOverlayActive;
                Color prevCol = GUI.color;
                if (dimmed)
                    GUI.color = new Color(0.32f, 0.32f, 0.32f, 0.92f);

                float skW = Mathf.Min(128f, w * 0.24f);
                float skH = skW * (bossSkBadgeBoardTex.height / (float)bossSkBadgeBoardTex.width);
                float sx = 8f;
                float sy = guideBoardBottomY + 6f;
                GUI.DrawTexture(new Rect(sx, sy, skW, skH), bossSkBadgeBoardTex, ScaleMode.ScaleToFit, true);

                Rect skSlot = new(
                    sx + skW * 0.11f,
                    sy + skH * 0.575f,
                    skW * 0.78f,
                    skH * 0.155f
                );

                int skLv = dragonManager.BossSkRainLevel;
                string skText;
                Color skCol;
                if (skLv > 0)
                {
                    skText = $"+{skLv}SK/3s";
                    skCol = new Color(0.48f, 1f, 0.62f);
                }
                else
                {
                    int target = Mathf.Max(1, dragonManager.BossSkRainCoinTargetValue);
                    int prog = Mathf.Clamp(dragonManager.BossSkRainCoinProgress, 0, target);
                    skText = $"{prog}/{target}";
                    skCol = Color.white;
                }

                GUIStyle skLabelStyle = new(labelStyle)
                {
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(skW * 0.155f), 16, 22),
                    alignment = TextAnchor.MiddleCenter,
                    clipping = TextClipping.Overflow,
                    normal = { textColor = skCol }
                };
                DrawBossShadowLabel(skSlot, skText, skLabelStyle);
                GUI.color = prevCol;
                return;
            }

            if (bossBadgeBoardTex == null) return;

            bool dimmedByOverlay = dragonManager.IsSpotlightOverlayActive;
            Color prevGuiColor = GUI.color;
            if (dimmedByOverlay)
                GUI.color = new Color(0.32f, 0.32f, 0.32f, 0.92f);

            float boardW = Mathf.Min(128f, w * 0.24f);
            float boardH = boardW * (bossBadgeBoardTex.height / (float)bossBadgeBoardTex.width);
            float x = 8f;
            float y = guideBoardBottomY + 6f;
            GUI.DrawTexture(new Rect(x, y, boardW, boardH), bossBadgeBoardTex, ScaleMode.ScaleToFit, true);

            Rect slotRect = new(
                x + boardW * 0.11f,
                y + boardH * 0.704f,
                boardW * 0.78f,
                boardH * 0.191f
            );

            bool bossActive = dragonManager.IsBossModeActive;
            string countdownText;
            Color textColor;
            if (bossActive)
            {
                countdownText = "ĐANG ĐÁNH!";
                textColor = new Color(1f, 0.88f, 0.25f);
            }
            else
            {
                int totalSec = Mathf.CeilToInt(dragonManager.SecondsUntilNextBoss);
                int mins = totalSec / 60;
                int secs = totalSec % 60;
                countdownText = $"{mins:00}:{secs:00}";
                textColor = totalSec <= 10 ? new Color(1f, 0.38f, 0.28f) : Color.white;
            }

            GUIStyle timerStyle = new(labelStyle)
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(boardW * 0.175f), 19, 26),
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Overflow,
                normal = { textColor = textColor }
            };
            DrawBossShadowLabel(slotRect, countdownText, timerStyle);

            if (x2ExpBadgeBoardTex != null)
            {
                float x2W = boardW;
                float x2H = x2W * (x2ExpBadgeBoardTex.height / (float)x2ExpBadgeBoardTex.width);
                float x2y = y + boardH + 4f;
                GUI.DrawTexture(new Rect(x, x2y, x2W, x2H), x2ExpBadgeBoardTex, ScaleMode.ScaleToFit, true);

                Rect x2Slot = new(
                    x + x2W * 0.0889f,
                    x2y + x2H * 0.5698f,
                    x2W * 0.8222f,
                    x2H * 0.2514f
                );

                bool coinX2Active = dragonManager.IsCoinX2ExpActive;
                int activeMult = dragonManager.CurrentExpRainMultiplier;
                string x2Text;
                Color x2TextCol;

                if (coinX2Active)
                {
                    int secLeft = Mathf.CeilToInt(dragonManager.CoinX2ExpSecondsLeft);
                    int m = secLeft / 60;
                    int s = secLeft % 60;
                    string tag = activeMult >= 3 ? "X3" : "X2";
                    x2Text = $"{tag} {m:00}:{s:00}";
                    x2TextCol = activeMult >= 3 ? new Color(1f, 0.88f, 0.28f) : Color.white;
                }
                else
                {
                    int target = Mathf.Max(1, dragonManager.X2ExpCoinTargetValue);
                    int prog = Mathf.Clamp(dragonManager.X2ExpCoinProgress, 0, target);
                    x2Text = $"{prog}/{target}";
                    x2TextCol = Color.white;
                }

                GUIStyle x2LabelStyle = new(labelStyle)
                {
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(boardW * 0.175f), 19, 26),
                    alignment = TextAnchor.MiddleCenter,
                    clipping = TextClipping.Overflow,
                    normal = { textColor = x2TextCol }
                };
                DrawBossShadowLabel(x2Slot, x2Text, x2LabelStyle);
            }

            GUI.color = prevGuiColor;
        }

        private void DrawBossOverlay(float w, float h)
        {
            BossUiState boss = dragonManager != null ? dragonManager.ActiveBossState : null;
            if (boss == null) return;

            if (boss.IsVictoryPhase)
            {
                int secLeft = Mathf.CeilToInt(boss.VictoryTimeLeft);
                if (!boss.HonorSpotlightActive)
                {
                    // Voice finished -> big Honor Overlay is hidden; show only a sleek 1-line summary countdown pill
                    float pillW = Mathf.Min(280f, w - 24f);
                    float px = (w - pillW) * 0.5f;
                    float py = h - 38f;
                    GUI.Box(new Rect(px, py, pillW, 24f), GUIContent.none, panelStyle);
                    GUIStyle pillCountdown = new(labelStyle)
                    {
                        fontSize = 12,
                        alignment = TextAnchor.MiddleCenter,
                        normal = { textColor = new Color(1f, 0.90f, 0.28f) }
                    };
                    GUI.Label(new Rect(px + 6f, py + 2f, pillW - 12f, 20f),
                        $"★ TỔNG KẾT BOSS: về chế độ thường sau {secLeft}s ★", pillCountdown);
                    return;
                }

                string line1 = $"★ VINH DANH DIỆT BOSS {boss.BossName.ToUpperInvariant()} ★";
                string line2;
                string line3;
                Color line2Col;
                if (boss.TwoDistinctHeroes)
                {
                    bool showKiller = boss.ActiveHonorSlot == 2;
                    string roleTitle = showKiller ? "ĐỒ LONG — NGƯỜI KILL BOSS" : "CHIẾN THẦN — TOP 1 SÁT THƯƠNG";
                    string heroName = showKiller ? boss.KillerNickname : boss.Top1Nickname;
                    line2 = $"{roleTitle}: {heroName}";
                    line3 = showKiller ? boss.KillerSummary : boss.Top1Summary;
                    line2Col = showKiller ? new Color(0.45f, 0.95f, 1f) : new Color(1f, 0.86f, 0.25f);
                }
                else
                {
                    line2 = $"CÚ ĐÚP TOP 1 ST & KILL BOSS: {boss.Top1Nickname}";
                    line3 = boss.Top1Summary;
                    line2Col = Color.white;
                }

                if (bossHonorBoardTex != null)
                {
                    float honorW = Mathf.Min(432f, w - 12f);
                    float honorH = honorW * (bossHonorBoardTex.height / (float)bossHonorBoardTex.width);
                    float hx = (w - honorW) * 0.5f;
                    float hy = h - honorH - 10f;
                    GUI.DrawTexture(new Rect(hx, hy, honorW, honorH), bossHonorBoardTex, ScaleMode.StretchToFill, true);

                    Rect slot1 = new(hx + honorW * 0.135f, hy + honorH * 0.242f, honorW * 0.730f, honorH * 0.152f);
                    Rect slot2 = new(hx + honorW * 0.145f, hy + honorH * 0.452f, honorW * 0.710f, honorH * 0.140f);
                    Rect slot3 = new(hx + honorW * 0.135f, hy + honorH * 0.612f, honorW * 0.730f, honorH * 0.138f);

                    GUIStyle headerStyle = new(labelStyle)
                    {
                        fontSize = Mathf.Clamp(Mathf.RoundToInt(honorW * 0.028f), 10, 13),
                        alignment = TextAnchor.MiddleCenter,
                        clipping = TextClipping.Clip,
                        wordWrap = false,
                        normal = { textColor = new Color(1f, 0.92f, 0.45f) }
                    };
                    GUIStyle heroTitleStyle = new(labelStyle)
                    {
                        fontSize = Mathf.Clamp(Mathf.RoundToInt(honorW * 0.029f), 10, 14),
                        alignment = TextAnchor.MiddleCenter,
                        clipping = TextClipping.Clip,
                        wordWrap = false,
                        normal = { textColor = line2Col }
                    };
                    GUIStyle heroSubStyle = new(smallStyle)
                    {
                        fontSize = Mathf.Clamp(Mathf.RoundToInt(honorW * 0.024f), 9, 11),
                        alignment = TextAnchor.MiddleCenter,
                        clipping = TextClipping.Clip,
                        wordWrap = false,
                        normal = { textColor = new Color(0.55f, 1f, 0.78f) }
                    };

                    DrawBossShadowLabel(slot1, line1, headerStyle);
                    DrawBossShadowLabel(slot2, line2, heroTitleStyle);
                    DrawBossShadowLabel(slot3, line3, heroSubStyle);
                    return;
                }

                float fallbackW = Mathf.Min(420f, w - 20f);
                float fx0 = (w - fallbackW) * 0.5f;
                float fallbackH = 82f;
                float fy0 = h - fallbackH - 14f;
                GUI.Box(new Rect(fx0, fy0, fallbackW, fallbackH), GUIContent.none, panelStyle);

                GUIStyle fbHeader = new(labelStyle)
                {
                    fontSize = 13,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(1f, 0.90f, 0.25f) }
                };
                GUIStyle fbTitle = new(labelStyle) { fontSize = 14, alignment = TextAnchor.MiddleCenter, normal = { textColor = line2Col } };
                GUIStyle fbSub = new(smallStyle) { fontSize = 11, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.55f, 1f, 0.78f) } };
                GUI.Label(new Rect(fx0 + 8f, fy0 + 5f, fallbackW - 16f, 20f), line1, fbHeader);
                GUI.Label(new Rect(fx0 + 10f, fy0 + 28f, fallbackW - 20f, 24f), line2, fbTitle);
                GUI.Label(new Rect(fx0 + 10f, fy0 + 53f, fallbackW - 20f, 20f), line3, fbSub);
                return;
            }

            string el = DragonCatalog.ElementName(boss.BossElement);
            float pct = boss.MaxHp > 0 ? Mathf.Clamp01((float)((double)boss.CurrentHp / boss.MaxHp)) : 0f;
            bool flashing = boss.IsRageFlashing;
            float rageRatio = flashing ? 1f : Mathf.Clamp01(boss.RagePct);

            if (bossFrameTex != null)
            {
                float frameW = Mathf.Min(440f, w - 14f);
                float frameH = frameW * (bossFrameTex.height / (float)bossFrameTex.width);
                float fx = (w - frameW) * 0.5f;
                float fy = h - frameH - 8f;
                Rect frameRect = new(fx, fy, frameW, frameH);
                GUI.DrawTexture(frameRect, bossFrameTex, ScaleMode.StretchToFill, true);

                // 1. Boss Name inside blue slot
                Rect nameRect = new(fx + frameW * 0.448f, fy + frameH * 0.444f, frameW * 0.462f, frameH * 0.092f);
                GUIStyle nameStyle = new(labelStyle)
                {
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(frameW * 0.031f), 11, 15),
                    alignment = TextAnchor.MiddleCenter,
                    clipping = TextClipping.Clip,
                    normal = { textColor = new Color(1f, 0.96f, 0.80f) }
                };
                DrawBossShadowLabel(nameRect, $"[{el}] {boss.BossName.ToUpperInvariant()}", nameStyle);

                // 2. HP bar inside red slot (exact frame bounds + right pill radius + original red)
                Rect hpRect = new(fx + frameW * 0.500f, fy + frameH * 0.612f, frameW * 0.442f, frameH * 0.072f);
                DrawRightRoundedBar(hpRect, 1f, bossMaskBodyTex, bossMaskCapTex);
                if (pct > 0.001f)
                    DrawRightRoundedBar(hpRect, pct, bossHpBodyTex, bossHpCapTex);

                GUIStyle barStyle = new(smallStyle)
                {
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(frameW * 0.024f), 9, 12),
                    alignment = TextAnchor.MiddleCenter,
                    clipping = TextClipping.Clip,
                    normal = { textColor = Color.white }
                };
                DrawBossShadowLabel(hpRect, $"{boss.CurrentHp:N0} / {boss.MaxHp:N0} ({pct * 100f:0}%)", barStyle);

                // 3. Rage (NỘ) bar inside purple slot (re-measured y=0.747, h=0.076 + right pill radius + original purple)
                Rect rageRect = new(fx + frameW * 0.504f, fy + frameH * 0.747f, frameW * 0.436f, frameH * 0.076f);
                DrawRightRoundedBar(rageRect, 1f, bossMaskBodyTex, bossMaskCapTex);
                if (rageRatio > 0.001f)
                {
                    bool flashOn = flashing && Mathf.PingPong(Time.unscaledTime * 8f, 1f) > 0.4f;
                    Texture2D rBody = flashOn ? bossFlashBodyTex : bossRageBodyTex;
                    Texture2D rCap = flashOn ? bossFlashCapTex : bossRageCapTex;
                    DrawRightRoundedBar(rageRect, rageRatio, rBody, rCap);
                }
                return;
            }

            float panelW = Mathf.Min(368f, w - 24f);
            float x = (w - panelW) * 0.5f;
            float y = h - 92f;
            GUI.Box(new Rect(x, y, panelW, 78f), GUIContent.none, panelStyle);

            string title = $"⚔ BOSS THẾ GIỚI [{el}] • {boss.BossName}";
            GUIStyle headStyle = new(labelStyle) { fontSize = 13, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.88f, 0.28f) } };
            GUI.Label(new Rect(x + 8f, y + 4f, panelW - 16f, 20f), title, headStyle);

            Rect barRect = new(x + 14f, y + 26f, panelW - 28f, 19f);
            DrawRoundedBar(barRect, pct, new Color(0.95f, 0.22f, 0.18f));

            GUIStyle hpTextStyle = new(smallStyle) { fontSize = 11, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            GUI.Label(barRect, $"{boss.CurrentHp:N0} / {boss.MaxHp:N0} HP ({pct * 100f:0}%)", hpTextStyle);

            Color rageCol = flashing
                ? Color.Lerp(new Color(1f, 0.22f, 0.14f), new Color(1f, 0.92f, 0.25f), Mathf.PingPong(Time.unscaledTime * 8f, 1f))
                : Color.Lerp(new Color(0.78f, 0.26f, 0.95f), new Color(1f, 0.50f, 0.12f), rageRatio);
            Rect rageBarRect = new(x + 14f, y + 50f, panelW - 28f, 17f);
            DrawRoundedBar(rageBarRect, rageRatio, rageCol);
        }

        private static void DrawBossShadowLabel(Rect rect, string text, GUIStyle style)
        {
            Color prev = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.92f);
            GUI.Label(new Rect(rect.x + 1.2f, rect.y + 1.2f, rect.width, rect.height), text, style);
            style.normal.textColor = prev;
            GUI.Label(rect, text, style);
        }

        private static void DrawRightRoundedBar(Rect slotRect, float ratio, Texture2D bodyTex, Texture2D capTex)
        {
            if (bodyTex == null || capTex == null) return;
            float fillW = slotRect.width * Mathf.Clamp01(ratio);
            if (fillW <= 0.5f) return;
            float capW = Mathf.Min(slotRect.height * 0.5f, fillW);
            float bodyW = fillW - capW;
            if (bodyW > 0.5f)
                GUI.DrawTexture(new Rect(slotRect.x, slotRect.y, bodyW, slotRect.height), bodyTex, ScaleMode.StretchToFill, true);
            GUI.DrawTexture(new Rect(slotRect.x + bodyW, slotRect.y, capW, slotRect.height), capTex, ScaleMode.StretchToFill, true);
        }

        private static void BuildGlossyPillPair(Color topColor, Color bottomColor, Color highlightColor, out Texture2D bodyTex, out Texture2D capTex)
        {
            const int h = 32;
            const int capW = 16;

            Color SampleRow(int y)
            {
                // y=0 is bottom in Texture2D, y=h-1 is top
                float ny = y / (float)(h - 1);
                if (ny >= 0.78f && ny <= 0.88f)
                    return Color.Lerp(topColor, highlightColor, 0.75f);
                return ny >= 0.48f ? topColor : bottomColor;
            }

            bodyTex = new Texture2D(1, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                bodyTex.SetPixel(0, y, SampleRow(y));
            bodyTex.Apply();

            capTex = new Texture2D(capW, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                Color rowCol = SampleRow(y);
                float dy = (y - r) / r;
                for (int x = 0; x < capW; x++)
                {
                    float dx = x / (float)(capW - 1);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((1.02f - dist) * 10f) * rowCol.a;
                    capTex.SetPixel(x, y, new Color(rowCol.r, rowCol.g, rowCol.b, alpha));
                }
            }
            capTex.Apply();
        }

        private void DrawFocusedDragonCard(float w, float h)
        {
            if (focusedDragon == null) return;
            if (dragonManager != null && dragonManager.ActiveBossState != null) return;
            if (Camera.main != null && Camera.main.TryGetComponent(out DragonCameraController cam) && !cam.IsFocused)
                return;
            DragonSpecies sp = DragonCatalog.GetSpecies(focusedDragon.speciesId);
            DragonEvolutionStage stage = DragonCatalog.GetEvolutionStage(focusedDragon.level);
            SkState skState = DragonCatalog.GetSkState(focusedDragon.sk);
            int maxHp = DragonCatalog.GetMaxHp(focusedDragon);
            int atk = DragonCatalog.GetEffectiveAtk(focusedDragon);
            int expNext = DragonCatalog.GetExpToNextLevel(focusedDragon.level);
            float skRatio = focusedDragon.sk <= 100 ? Mathf.Clamp01(focusedDragon.sk / 100f) : 1f;
            float expRatio = Mathf.Clamp01((float)focusedDragon.exp / Mathf.Max(1, expNext));

            if (focusedCardTex != null)
            {
                float fcW = Mathf.Min(360f, w * 0.68f);
                float fcH = fcW * (focusedCardTex.height / (float)focusedCardTex.width);
                float cx = w - fcW - 10f;
                float cy = h - fcH - 14f;

                GUI.DrawTexture(new Rect(cx, cy, fcW, fcH), focusedCardTex, ScaleMode.ScaleToFit, true);

                int focusTier = DragonCatalog.GetTierForLevel(focusedDragon.level);
                Sprite[] dragonFrames = DragonSpriteLibrary.GetDragonFrames(focusedDragon.speciesId, focusTier, DragonQualityTier.Hd);
                if (dragonFrames != null && dragonFrames.Length > 0 && dragonFrames[0] != null)
                {
                    Sprite frame0 = dragonFrames[0];
                    Texture2D tex = frame0.texture;
                    Rect tr = frame0.textureRect;
                    Rect uv = new(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);

                    float circleCx = cx + fcW * 0.168f;
                    float circleCy = cy + fcH * 0.268f;
                    float drawW = fcW * 0.2625f;
                    float drawH = drawW * (tr.height / Mathf.Max(1f, tr.width));
                    Rect avatarRect = new(circleCx - drawW * 0.5f, circleCy - drawH * 0.5f, drawW, drawH);

                    Color prevCol = GUI.color;
                    GUI.color = DragonSpriteLibrary.UsesCustomTierSheet(focusedDragon.speciesId, focusTier) ? Color.white : sp.BodyTint;
                    GUI.DrawTextureWithTexCoords(avatarRect, tex, uv, true);
                    GUI.color = prevCol;
                }

                GUIStyle nameBanner = new(labelStyle) { fontSize = 14, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip, wordWrap = false };
                nameBanner.normal.textColor = Color.white;
                GUI.Label(new Rect(cx + fcW * 0.305f, cy + fcH * 0.235f, fcW * 0.535f, fcH * 0.15f),
                    $"{DragonNameFilter.MaskBanned(focusedDragon.nickname)} • {sp.Name} [{DragonCatalog.FormatElements(sp)}]", nameBanner);

                GUIStyle statVal = new(labelStyle) { fontSize = 17, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip, wordWrap = false };
                statVal.normal.textColor = Color.white;
                GUI.Label(new Rect(cx + fcW * 0.215f, cy + fcH * 0.495f, fcW * 0.13f, fcH * 0.13f),
                    $"{focusedDragon.level}", statVal);
                GUI.Label(new Rect(cx + fcW * 0.435f, cy + fcH * 0.495f, fcW * 0.18f, fcH * 0.13f),
                    $"{maxHp}", statVal);
                GUI.Label(new Rect(cx + fcW * 0.715f, cy + fcH * 0.495f, fcW * 0.21f, fcH * 0.13f),
                    $"{atk}", statVal);

                Color skCol = skState switch
                {
                    SkState.Exhausted => new Color(0.55f, 0.55f, 0.62f),
                    SkState.Awakened => new Color(1f, 0.80f, 0.18f),
                    SkState.Frenzied => new Color(1f, 0.42f, 0.22f),
                    SkState.Excited => new Color(0.25f, 0.92f, 0.95f),
                    _ => new Color(0.25f, 0.92f, 0.45f)
                };
                Rect skRect = new(cx + fcW * 0.290f, cy + fcH * 0.713f, fcW * 0.485f, fcH * 0.078f);
                DrawRoundedBar(skRect, skRatio, skCol);

                bool isMaxLv = focusedDragon.level >= DragonCatalog.MaxLevel;
                Color expCol = isMaxLv
                    ? new Color(1f, 0.82f, 0.18f)
                    : new Color(0.20f, 0.75f, 1f);
                Rect expRect = new(cx + fcW * 0.163f, cy + fcH * 0.875f, fcW * 0.650f, fcH * 0.088f);
                DrawRoundedBar(expRect, isMaxLv ? 1f : expRatio, expCol);

                GUI.color = Color.white;
                GUIStyle pillText = new(smallStyle) { fontSize = 14, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, wordWrap = false };
                pillText.normal.textColor = Color.white;
                GUI.Label(new Rect(cx + fcW * 0.805f, cy + fcH * 0.713f, fcW * 0.125f, fcH * 0.088f),
                    $"{focusedDragon.sk}%", pillText);
                GUI.Label(new Rect(cx + fcW * 0.820f, cy + fcH * 0.872f, fcW * 0.125f, fcH * 0.088f),
                    isMaxLv ? "MAX" : $"{Mathf.RoundToInt(expRatio * 100f)}%", pillText);

                GUIStyle expOverlay = new(smallStyle) { fontSize = 12, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, wordWrap = false };
                expOverlay.normal.textColor = Color.white;
                GUI.Label(new Rect(expRect.x, expRect.y - 1f, expRect.width, expRect.height + 2f),
                    isMaxLv ? "MAX LEVEL" : $"{focusedDragon.exp}/{expNext}", expOverlay);
                return;
            }

            float cardW = Mathf.Min(230f, w - 28f);
            float x = w - cardW - 14f;
            float innerW = cardW - 24f;

            string line1 = $"{DragonNameFilter.MaskBanned(focusedDragon.nickname)} — {sp.Name} ({DragonCatalog.FormatElements(sp)})";
            string line2 = $"Lv.{focusedDragon.level} ({DragonCatalog.StageName(stage)}) | HP {maxHp} | ATK {atk}";
            string line3 = $"SK: {focusedDragon.sk} ({DragonCatalog.SkStateLabel(skState)})";
            string line4 = $"EXP: {focusedDragon.exp}/{expNext}";

            GUIStyle wrapSmall = new(smallStyle) { wordWrap = true };
            GUIStyle wrapLabel = new(labelStyle) { wordWrap = true };
            float h1 = Mathf.Max(18f, wrapLabel.CalcHeight(new GUIContent(line1), innerW));
            float h2 = Mathf.Max(17f, wrapSmall.CalcHeight(new GUIContent(line2), innerW));
            float h3 = Mathf.Max(17f, wrapSmall.CalcHeight(new GUIContent(line3), innerW));
            float h4 = Mathf.Max(17f, wrapSmall.CalcHeight(new GUIContent(line4), innerW));

            float boxH = 6f + h1 + h2 + h3 + 12f + h4 + 12f + 8f;
            float y = h - boxH - 14f;

            float y1 = y + 6f;
            float y2 = y1 + h1;
            float y3 = y2 + h2;
            float skBarY = y3 + h3 + 3f;
            float y4 = skBarY + 10f;
            float expBarY = y4 + h4 + 3f;

            GUI.Box(new Rect(x, y, cardW, boxH), GUIContent.none, panelStyle);
            GUI.Label(new Rect(x + 12f, y1, innerW, h1), line1, wrapLabel);
            GUI.Label(new Rect(x + 12f, y2, innerW, h2), line2, wrapSmall);
            GUI.Label(new Rect(x + 12f, y3, innerW, h3), line3, wrapSmall);

            GUI.DrawTexture(new Rect(x + 12f, skBarY, innerW, 7f), skBackTex);
            float ratio = focusedDragon.sk <= 100 ? Mathf.Clamp01(focusedDragon.sk / 100f) : 1f;
            GUI.DrawTexture(new Rect(x + 12f, skBarY, innerW * ratio, 7f), skFillTex);

            GUI.Label(new Rect(x + 12f, y4, innerW, h4), line4, wrapSmall);
            GUI.DrawTexture(new Rect(x + 12f, expBarY, innerW, 6f), skBackTex);
            bool isMaxCardLv = focusedDragon.level >= DragonCatalog.MaxLevel;
            expRatio = isMaxCardLv ? 1f : Mathf.Clamp01((float)focusedDragon.exp / Mathf.Max(1, expNext));
            GUI.color = isMaxCardLv ? new Color(1f, 0.85f, 0.2f) : new Color(0.22f, 0.78f, 1f);
            GUI.DrawTexture(new Rect(x + 12f, expBarY, innerW * expRatio, 6f), skFillTex);
            GUI.color = Color.white;
        }

        private void DrawPkOverlay(float w)
        {
            PkUiState pk = dragonManager.ActivePkState;
            if (pk == null || pk.Attacker == null || pk.Defender == null) return;

            float panelW = w - 28f;
            float y = 228f;
            GUI.Box(new Rect(14f, y, panelW, 74f), GUIContent.none, panelStyle);

            DragonSpecies spA = DragonCatalog.GetSpecies(pk.Attacker.speciesId);
            DragonSpecies spD = DragonCatalog.GetSpecies(pk.Defender.speciesId);
            float sideW = (panelW - 90f) * 0.5f;

            // Left: Attacker
            GUI.Label(new Rect(24f, y + 8f, sideW, 20f),
                $"{pk.Attacker.nickname} [{DragonCatalog.ElementName(spA.Element)}] Lv.{pk.Attacker.level}", labelStyle);
            GUI.DrawTexture(new Rect(24f, y + 32f, sideW, 10f), skBackTex);
            GUI.color = new Color(0.25f, 0.9f, 0.45f);
            GUI.DrawTexture(new Rect(24f, y + 32f, sideW * Mathf.Clamp01(pk.AttackerHpPct), 10f), skFillTex);
            GUI.color = Color.white;
            GUI.Label(new Rect(24f, y + 46f, sideW, 18f), $"x{pk.MultA:0.##} hệ", smallStyle);

            // Center: VS
            string centerText = pk.IsVictoryPhase
                ? "VS"
                : $"VS\n{Mathf.CeilToInt(pk.TimeLeft)}s";
            GUI.Label(new Rect(24f + sideW + 4f, y + 10f, 62f, 54f), centerText, bannerStyle);

            // Right: Defender
            float rightX = panelW + 14f - sideW - 10f;
            GUI.Label(new Rect(rightX, y + 8f, sideW, 20f),
                $"{pk.Defender.nickname} [{DragonCatalog.ElementName(spD.Element)}] Lv.{pk.Defender.level}", labelStyle);
            GUI.DrawTexture(new Rect(rightX, y + 32f, sideW, 10f), skBackTex);
            GUI.color = new Color(1f, 0.35f, 0.35f);
            GUI.DrawTexture(new Rect(rightX, y + 32f, sideW * Mathf.Clamp01(pk.DefenderHpPct), 10f), skFillTex);
            GUI.color = Color.white;
            GUI.Label(new Rect(rightX, y + 46f, sideW, 18f), $"x{pk.MultD:0.##} hệ", smallStyle);
        }

        private void DrawRoundedBar(Rect rect, float ratio, Color fillColor)
        {
            float radius = rect.height * 0.5f;
            GUI.DrawTexture(rect, skFillTex, ScaleMode.StretchToFill, true, 0f, Color.black, 0f, radius);
            Rect track = new(rect.x + 1.5f, rect.y + 1.5f, Mathf.Max(0f, rect.width - 3f), Mathf.Max(1f, rect.height - 3f));
            GUI.DrawTexture(track, skFillTex, ScaleMode.StretchToFill, true, 0f, new Color(0.08f, 0.10f, 0.16f, 0.95f), 0f, Mathf.Max(1f, radius - 1.5f));
            float fillW = track.width * Mathf.Clamp01(ratio);
            if (fillW > 1f)
            {
                Rect fill = new(track.x, track.y, fillW, track.height);
                GUI.DrawTexture(fill, skFillTex, ScaleMode.StretchToFill, true, 0f, fillColor, 0f, Mathf.Max(1f, radius - 1.5f));
            }
        }

        private void DrawGuideBoard(float w, float h)
        {
            if (controlsVisible) return;
            bool inBossCombat = dragonManager != null && dragonManager.ActiveBossState != null && !dragonManager.ActiveBossState.IsVictoryPhase;
            string giftGuideLine = inBossCombat
                ? "Quà = Long Tức Đan (+%ST Boss & +SK)"
                : "1đ: +5SK +10EXP";
            string[] lines =
            {
                "nhanrong : Nhận rồng miễn phí",
                "doirong : Đổi rồng (3 lượt/ngày)",
                "timrong : Tìm rồng của bạn",
                "pk : Tỷ thí ngẫu nhiên",
                $"{DragonCatalog.LikeRequired} tim: +{DragonCatalog.LikeSkReward}SK +{DragonCatalog.LikeExpReward}EXP",
                giftGuideLine
            };
            Texture2D heartTex = DragonSpriteLibrary.GetHeartIconTexture();
            Texture2D commentTex = DragonSpriteLibrary.GetCommentIconTexture();
            Texture2D giftTex = DragonSpriteLibrary.GetGiftIconTexture();

            if (guideBoardTex != null)
            {
                float boxW = Mathf.Min(256f, w * 0.48f);
                float boxH = boxW * (guideBoardTex.height / (float)guideBoardTex.width);
                const float x = 8f;
                const float y = 86f;
                GUI.DrawTexture(new Rect(x, y, boxW, boxH), guideBoardTex, ScaleMode.ScaleToFit, true);

                // If guide_board.png still has 5 bars, slice & draw a matching 6th bar strip right below bar 5.
                bool hasSixNativeBars = (guideBoardTex.height / (float)guideBoardTex.width) > 0.86f;
                guideBoardBottomY = y + boxH + (hasSixNativeBars ? 0f : boxH * 0.145f);
                float[] rowCenters = hasSixNativeBars
                    ? new[] { 0.315f, 0.438f, 0.561f, 0.684f, 0.807f, 0.930f }
                    : new[] { 0.3606f, 0.5009f, 0.6420f, 0.7814f, 0.9233f, 1.0652f };

                if (!hasSixNativeBars)
                {
                    const float barSliceUvH = 0.1481f;
                    Rect bar6Rect = new(x, y + boxH * 0.9938f, boxW, boxH * barSliceUvH);
                    GUI.DrawTextureWithTexCoords(bar6Rect, guideBoardTex, new Rect(0f, 0f, 1f, barSliceUvH), true);
                }

                float rowH = boxH * (hasSixNativeBars ? 0.088f : 0.102f);
                float textX = x + boxW * 0.072f;
                float textW = boxW * 0.865f;
                GUIStyle guideRowStyle = new(smallStyle) { font = null, fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow, wordWrap = false };
                guideRowStyle.normal.textColor = Color.white;

                for (int i = 0; i < lines.Length; i++)
                {
                    float rowY = y + boxH * rowCenters[i] - rowH * 0.5f;
                    Texture2D rowIcon = i == 4 ? heartTex : (i == 5 ? giftTex : commentTex);
                    if (rowIcon != null)
                    {
                        float iconSz = Mathf.Clamp(rowH * 0.78f, 12f, 16f);
                        float iconY = y + boxH * rowCenters[i] - iconSz * 0.5f;
                        GUI.DrawTexture(new Rect(textX, iconY, iconSz, iconSz), rowIcon, ScaleMode.ScaleToFit, true);
                        float shift = iconSz + 4f;
                        DrawSpacedLabel(new Rect(textX + shift, rowY, textW - shift, rowH), lines[i], guideRowStyle, 0f);
                    }
                    else
                    {
                        DrawSpacedLabel(new Rect(textX, rowY, textW, rowH), lines[i], guideRowStyle, 0f);
                    }
                }
                return;
            }

            float fallbackW = Mathf.Min(256f, w * 0.48f);
            const float fRowH = 19f;
            float boxHFallback = 30f + lines.Length * fRowH + 6f;
            const float fx = 10f;
            const float fy = 86f;

            GUI.Box(new Rect(fx, fy, fallbackW, boxHFallback), GUIContent.none, panelStyle);
            GUI.color = new Color(1f, 0.85f, 0.25f);
            GUI.Label(new Rect(fx + 10f, fy + 6f, fallbackW - 20f, 20f), "HƯỚNG DẪN CHƠI", labelStyle);
            GUI.color = Color.white;
            GUIStyle fallbackRowStyle = new(controlSmallStyle) { fontSize = 13, fontStyle = FontStyle.Bold };

            for (int i = 0; i < lines.Length; i++)
            {
                float ry = fy + 28f + i * fRowH;
                Texture2D rowIcon = i == 4 ? heartTex : (i == 5 ? giftTex : commentTex);
                if (rowIcon != null)
                {
                    const float iconSz = 14f;
                    GUI.DrawTexture(new Rect(fx + 10f, ry + (fRowH - iconSz) * 0.5f, iconSz, iconSz), rowIcon, ScaleMode.ScaleToFit, true);
                    DrawSpacedLabel(new Rect(fx + 28f, ry, fallbackW - 38f, fRowH), lines[i], fallbackRowStyle, 0f);
                }
                else
                {
                    DrawSpacedLabel(new Rect(fx + 10f, ry, fallbackW - 20f, fRowH), lines[i], fallbackRowStyle, 0f);
                }
            }
        }

        private static void DrawSpacedLabel(Rect rect, string text, GUIStyle baseStyle, float extraWordGap = 2.4f)
        {
            if (string.IsNullOrEmpty(text)) return;
            GUIStyle wordStyle = new(baseStyle)
            {
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                clipping = TextClipping.Overflow
            };
            string[] words = text.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return;

            float[] widths = new float[words.Length];
            int gaps = words.Length - 1;
            float totalWordW;
            float baseSpace;

            while (true)
            {
                totalWordW = 0f;
                for (int i = 0; i < words.Length; i++)
                {
                    widths[i] = wordStyle.CalcSize(new GUIContent(words[i])).x;
                    totalWordW += widths[i];
                }
                baseSpace = Mathf.Max(2.5f,
                    wordStyle.CalcSize(new GUIContent("i i")).x - wordStyle.CalcSize(new GUIContent("ii")).x);
                if (totalWordW + gaps * (baseSpace + 1.2f) <= rect.width || wordStyle.fontSize <= 10)
                    break;
                wordStyle.fontSize -= 1;
            }

            float gap = baseSpace + extraWordGap;
            if (gaps > 0 && totalWordW + gaps * gap > rect.width)
                gap = Mathf.Max(baseSpace + 1.0f, (rect.width - totalWordW) / gaps);

            float curX = rect.x;
            for (int i = 0; i < words.Length; i++)
            {
                if (curX >= rect.xMax) break;
                GUI.Label(new Rect(curX, rect.y, widths[i] + 2f, rect.height), words[i], wordStyle);
                curX += widths[i] + gap;
            }
        }

        private void LateUpdate()
        {
            UpdateWorldFeedDisplay();
        }

        private void EnsureWorldFeed()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            if (worldFeedRoot == null)
            {
                worldFeedRoot = new GameObject("WorldFeedBehindDragons");
                worldFeedRoot.transform.SetParent(cam.transform, false);
                worldFeedRoot.transform.localPosition = new Vector3(0f, 0f, 11.4f);

                Font font = DragonSpriteLibrary.GetGameFont();
                Material fontMat = font != null ? font.material : null;
                for (int i = 0; i < worldFeedLabels.Length; i++)
                {
                    GameObject lineObj = new($"FeedLine_{i}");
                    lineObj.transform.SetParent(worldFeedRoot.transform, false);
                    TextMesh tm = lineObj.AddComponent<TextMesh>();
                    if (font != null) tm.font = font;
                    tm.fontSize = 34;
                    tm.characterSize = 0.08f;
                    tm.anchor = TextAnchor.UpperRight;
                    tm.alignment = TextAlignment.Right;
                    tm.richText = true;
                    MeshRenderer mr = lineObj.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        if (fontMat != null) mr.sharedMaterial = fontMat;
                        mr.sortingOrder = 1; // Strictly below SpotlightOverlay (3) and DragonActor (10+)
                    }
                    worldFeedLabels[i] = tm;
                }
            }
            else if (worldFeedRoot.transform.parent != cam.transform)
            {
                worldFeedRoot.transform.SetParent(cam.transform, false);
                worldFeedRoot.transform.localPosition = new Vector3(0f, 0f, 11.4f);
            }
        }

        private void UpdateWorldFeedDisplay()
        {
            EnsureWorldFeed();
            if (worldFeedRoot == null) return;
            Camera cam = Camera.main;
            if (cam == null || !worldFeedVisible || feed.Count == 0)
            {
                worldFeedRoot.SetActive(false);
                return;
            }
            worldFeedRoot.SetActive(true);

            float guiX = lastGuiW - 8f;
            float guiY = top5BoardBottomY + 8f;

            // Scale TextMesh characterSize proportionally to camera ortho size so screen size stays consistent
            float worldPerGuiPx = (cam.orthographicSize * 2f) / Mathf.Max(1f, lastGuiH);
            float charSize = worldPerGuiPx * 2.5f;

            int shown = Mathf.Min(3, feed.Count);
            for (int slot = 0; slot < 3; slot++)
            {
                TextMesh tm = worldFeedLabels[slot];
                if (tm == null) continue;
                if (slot >= shown)
                {
                    tm.gameObject.SetActive(false);
                    continue;
                }

                FeedItem item = feed[feed.Count - 1 - slot];
                string wrapped = WrapFeedText(item.Text, 34);
                int lineCount = 1;
                for (int c = 0; c < wrapped.Length; c++)
                    if (wrapped[c] == '\n') lineCount++;

                float screenX = guiX * lastGuiScale;
                float screenY = Screen.height - guiY * lastGuiScale;
                Vector3 worldPt = cam.ScreenToWorldPoint(new Vector3(screenX, screenY, 11.4f));
                Vector3 localPt = cam.transform.InverseTransformPoint(worldPt);
                localPt.z = 0f;

                tm.gameObject.SetActive(true);
                tm.transform.localPosition = localPt;
                tm.characterSize = charSize;
                tm.color = new Color(item.Color.r, item.Color.g, item.Color.b, 0.94f);
                tm.text = wrapped;

                guiY += lineCount * 15f + 5f;
            }
        }

        private static string WrapFeedText(string text, int maxCharsPerLine)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxCharsPerLine) return text ?? string.Empty;
            System.Text.StringBuilder sb = new(text.Length + 8);
            int lineLen = 0;
            string[] words = text.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                if (lineLen > 0 && lineLen + 1 + w.Length > maxCharsPerLine)
                {
                    sb.Append('\n');
                    lineLen = 0;
                }
                else if (lineLen > 0)
                {
                    sb.Append(' ');
                    lineLen++;
                }
                sb.Append(w);
                lineLen += w.Length;
            }
            return sb.ToString();
        }

        private void DrawControls(float w)
        {
            float boxW = Mathf.Min(360f, w - 28f);
            float baseY = 110f;
            GUI.Box(new Rect(14f, baseY, boxW, 370f), GUIContent.none, panelStyle);
            GUI.Label(new Rect(26f, baseY + 8f, boxW - 24f, 22f), $"Trạng thái: {connectionStatus}", controlSmallStyle);

            tiktokUsername = GUI.TextField(new Rect(26f, baseY + 34f, boxW - 135f, 30f), tiktokUsername, inputStyle);
            if (GUI.Button(new Rect(boxW - 100f, baseY + 34f, 96f, 30f), "KẾT NỐI", buttonStyle))
            {
                PlayerPrefs.SetString("TikTokUsername", tiktokUsername);
                client?.ConnectTikTok(tiktokUsername);
            }

            if (GUI.Button(new Rect(26f, baseY + 74f, 102f, 32f), "+1 Rồng", buttonStyle))
            {
                int idx = demoCounter++;
                string id = $"demo-{idx}";
                string nickname = DragonCatalog.GetDemoNickname(idx - 1);
                dragonManager.HandleChat(new TikTokEvent { type = "chat", userId = id, uniqueId = id, nickname = nickname, comment = "nhanrong" });
            }
            if (GUI.Button(new Rect(134f, baseY + 74f, 102f, 32f), "doirong", buttonStyle))
            {
                DragonPlayerData d = dragonManager.GetRandomDragon();
                if (d != null)
                    dragonManager.HandleChat(new TikTokEvent { type = "chat", userId = d.userId, uniqueId = d.uniqueId, nickname = d.nickname, comment = "doirong" });
            }
            if (GUI.Button(new Rect(242f, baseY + 74f, 102f, 32f), "PK Ngẫu Nhiên", buttonStyle))
            {
                dragonManager.TriggerDemoPk();
            }

            if (GUI.Button(new Rect(26f, baseY + 114f, 102f, 32f), "Quà 20 xu", buttonStyle))
                SendDemoGift(20, "Hoa Hồng");
            if (GUI.Button(new Rect(134f, baseY + 114f, 102f, 32f), "Đột Phá 50xu", buttonStyle))
                SendDemoGift(50, "Đột Phá Đan");
            if (GUI.Button(new Rect(242f, baseY + 114f, 102f, 32f), "Thịt Thượng Hạng", buttonStyle))
                SendDemoGift(100, "Thịt Rồng Thượng Hạng");

            if (GUI.Button(new Rect(26f, baseY + 154f, 102f, 32f), "timrong", buttonStyle))
            {
                DragonPlayerData d = dragonManager.GetRandomDragon();
                if (d != null)
                {
                    d.LastFindDragonAt = -999f;
                    dragonManager.HandleChat(new TikTokEvent { type = "chat", userId = d.userId, uniqueId = d.uniqueId, nickname = d.nickname, comment = "timrong" });
                }
            }
            if (GUI.Button(new Rect(134f, baseY + 154f, 102f, 32f), "Tua -1 Phút SK", buttonStyle))
                dragonManager.TickSkDecay();
            if (GUI.Button(new Rect(242f, baseY + 154f, 102f, 32f), "Ẩn Menu (F1)", buttonStyle))
                controlsVisible = false;

            demoCountInput = GUI.TextField(new Rect(26f, baseY + 194f, 46f, 32f), demoCountInput, inputStyle);
            if (GUI.Button(new Rect(76f, baseY + 194f, 118f, 32f), "+ Người Demo", buttonStyle))
            {
                int count = int.TryParse(demoCountInput, out int parsed) ? Mathf.Clamp(parsed, 1, 200) : 10;
                demoCountInput = count.ToString();
                demoCounter = dragonManager.SpawnDemoDragons(count, demoCounter);
            }
            if (GUI.Button(new Rect(200f, baseY + 194f, 144f, 32f), "Reset Game", buttonStyle))
            {
                dragonManager.ResetAllGame();
                client?.ResetGame();
                focusedDragon = null;
                bannerText = string.Empty;
                demoCounter = 1;
                demoAutoLike = false;
                feed.Clear();
            }

            bool bossOn = dragonManager != null && dragonManager.IsBossModeActive;
            string bossBtnLabel = bossOn ? "Chế độ Boss: ĐANG BẬT (Tắt)" : "Chế độ Boss";
            Color prevBg = GUI.backgroundColor;
            if (bossOn) GUI.backgroundColor = new Color(1f, 0.45f, 0.35f);
            if (GUI.Button(new Rect(26f, baseY + 234f, 318f, 34f), bossBtnLabel, buttonStyle))
            {
                dragonManager?.SwitchBossModeImmediate();
                controlsVisible = false;
            }
            GUI.backgroundColor = prevBg;

            string likeBtnLabel = demoAutoLike ? "Like Ngẫu Nhiên: ĐANG CHẠY (Dừng)" : "Like Ngẫu Nhiên Liên Tục";
            if (demoAutoLike) GUI.backgroundColor = new Color(0.95f, 0.35f, 0.65f);
            if (GUI.Button(new Rect(26f, baseY + 276f, 318f, 34f), likeBtnLabel, buttonStyle))
            {
                demoAutoLike = !demoAutoLike;
                nextDemoLikeAt = 0f;
            }
            GUI.backgroundColor = prevBg;

            bool isUhd = DragonSpriteLibrary.IsUltraHdMode;
            string qLabel = isUhd ? "Chất lượng: SIÊU NÉT THÔNG MINH (Đổi về HD)" : "Chất lượng: CHỈ HD (Bật Siêu Nét)";
            if (isUhd) GUI.backgroundColor = new Color(0.25f, 0.85f, 1f);
            if (GUI.Button(new Rect(26f, baseY + 318f, 318f, 34f), qLabel, buttonStyle))
            {
                dragonManager?.ToggleDragonQualityMode();
            }
            GUI.backgroundColor = prevBg;
        }

        private void SendDemoGift(int diamonds, string giftName)
        {
            DragonPlayerData d = focusedDragon ?? dragonManager.GetRandomDragon();
            if (d == null) return;
            dragonManager.HandleGift(new TikTokEvent
            {
                type = "gift",
                userId = d.userId,
                uniqueId = d.uniqueId,
                nickname = d.nickname,
                giftName = giftName,
                diamondCount = diamonds,
                repeatCount = 1
            });
        }

        private void EnsureStyles()
        {
            if (stylesReady) return;
            stylesReady = true;

            Texture2D bg = MakeTex(new Color(0.06f, 0.08f, 0.14f, 0.88f));
            Texture2D btnBg = MakeTex(new Color(0.16f, 0.24f, 0.38f, 0.95f));
            skBackTex = MakeTex(new Color(0.15f, 0.18f, 0.24f, 1f));
            skFillTex = MakeTex(new Color(0.25f, 0.9f, 0.5f, 1f));
            top5BoardTex = Resources.Load<Texture2D>("Banners/top5_board");
            top5BossBoardTex = Resources.Load<Texture2D>("Banners/top5_boss_board");
            focusedCardTex = Resources.Load<Texture2D>("Banners/focused_dragon_card");
            guideBoardTex = Resources.Load<Texture2D>("Banners/guide_board");
            bossFrameTex = Resources.Load<Texture2D>("UI/BossFrame");
            bossHonorBoardTex = Resources.Load<Texture2D>("Banners/boss_honor_board");
            gameLogoTex = Resources.Load<Texture2D>("UI/GameLogo");
            bossBadgeBoardTex = Resources.Load<Texture2D>("Banners/boss_badge_board");
            x2ExpBadgeBoardTex = Resources.Load<Texture2D>("Banners/x2exp_badge_board");
            bossSkBadgeBoardTex = Resources.Load<Texture2D>("Banners/boss_sk_badge_board");
            BuildGlossyPillPair(
                new Color(0.05f, 0.03f, 0.09f, 1f),
                new Color(0.03f, 0.02f, 0.06f, 1f),
                new Color(0.10f, 0.08f, 0.16f, 1f),
                out bossMaskBodyTex, out bossMaskCapTex);
            BuildGlossyPillPair(
                new Color(0.984f, 0.118f, 0.125f, 1f),
                new Color(0.827f, 0.008f, 0.004f, 1f),
                new Color(0.995f, 0.720f, 0.720f, 1f),
                out bossHpBodyTex, out bossHpCapTex);
            BuildGlossyPillPair(
                new Color(0.514f, 0.004f, 0.988f, 1f),
                new Color(0.306f, 0.000f, 0.922f, 1f),
                new Color(0.880f, 0.620f, 0.995f, 1f),
                out bossRageBodyTex, out bossRageCapTex);
            BuildGlossyPillPair(
                new Color(1.000f, 0.720f, 0.180f, 1f),
                new Color(0.960f, 0.420f, 0.060f, 1f),
                new Color(1.000f, 0.960f, 0.780f, 1f),
                out bossFlashBodyTex, out bossFlashCapTex);
            Font titleFont = DragonSpriteLibrary.GetGameFont();
            Font infoFont = DragonSpriteLibrary.GetDragonInfoFont();

            panelStyle = new GUIStyle(GUI.skin.box) { normal = { background = bg } };
            bannerStyle = new GUIStyle(GUI.skin.box)
            {
                font = infoFont,
                normal = { background = bg, textColor = Color.yellow },
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Normal,
                fontSize = 15,
                clipping = TextClipping.Overflow,
                wordWrap = true
            };
            titleStyle = new GUIStyle(GUI.skin.label) { font = titleFont, richText = false, fontSize = 42, fontStyle = FontStyle.Normal, alignment = TextAnchor.UpperCenter, clipping = TextClipping.Overflow, normal = { textColor = Color.white } };
            labelStyle = new GUIStyle(GUI.skin.label) { font = infoFont, fontSize = 14, fontStyle = FontStyle.Normal, clipping = TextClipping.Overflow, normal = { textColor = Color.white } };
            smallStyle = new GUIStyle(GUI.skin.label) { font = infoFont, fontSize = 13, clipping = TextClipping.Overflow, normal = { textColor = new Color(0.85f, 0.9f, 1f) } };
            top5RowStyle = new GUIStyle(GUI.skin.label) { font = infoFont, fontSize = 12, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip, wordWrap = false, normal = { textColor = Color.white } };
            feedStyle = new GUIStyle(GUI.skin.label) { font = infoFont, fontSize = 12, alignment = TextAnchor.UpperRight, wordWrap = true, clipping = TextClipping.Overflow, normal = { textColor = Color.white } };
            controlSmallStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = new Color(0.85f, 0.9f, 1f) } };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { background = btnBg, textColor = Color.white } };
            inputStyle = new GUIStyle(GUI.skin.textField) { fontSize = 12 };
        }

        private static Texture2D MakeTex(Color color)
        {
            Texture2D tex = new(1, 1);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }

        private struct FeedItem
        {
            public string Text;
            public Color Color;
            public float Time;
        }
    }
}

