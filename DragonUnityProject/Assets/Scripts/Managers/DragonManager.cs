using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TikTokLiveGame
{
    public sealed class DragonManager : MonoBehaviour
    {
        private readonly Dictionary<string, DragonPlayerData> players = new();
        private readonly Dictionary<string, DragonActor> actors = new();
        private readonly List<string> order = new();
        private readonly Queue<ArenaTask> arenaQueue = new();
        private readonly Dictionary<string, PendingGiftVoice> pendingGiftVoices = new();
        private readonly Dictionary<string, PendingLevelUpVoice> pendingLevelUpVoices = new();
        private readonly Dictionary<string, PendingBossBuffVoice> pendingBossBuffVoices = new();
        private readonly Dictionary<string, int> bossDanStackByUser = new();
        private readonly Dictionary<string, float> bossDragonCurHpByUser = new();
        private readonly Dictionary<string, float> bossDragonMaxHpByUser = new();
        private readonly Dictionary<string, float> bossDragonReviveAtByUser = new();
        private readonly Dictionary<string, int> bossDragonStartLevelByUser = new();
        private float bossElapsedClock;
        private readonly Dictionary<string, Queue<int>> recentVoiceIndices = new();
        private readonly HashSet<string> welcomedNewUsers = new();
        private readonly Dictionary<string, int> lastTop5Ranks = new();
        private bool top5SnapshotReady;
        private bool isArenaRunning;
        private bool isEvolutionRunning;
        private bool isPkRunning;

        private DragonMapBuilder mapBuilder;
        private DragonCameraController cameraController;
        private SpriteRenderer spotlightOverlay;
        private float nextSkDecayAt;
        private float nextSaveAt;
        private float nextGiftFocusAt;
        private float lastGiftTime;
        private float nextHungryFocusAt;
        private int hungryFocusIndex;
        private bool idleFocusTopNext = true;
        private string lastIdleTopUserId;
        private float nextTop3VoiceAt;
        private int wideRestCount;
        private int welcomeWideRestCount;
        private float nextNormalGiftVoiceAt;
        private float singleFocusSpotlightUntil;
        private bool singleFocusSpotlightActive;
        private readonly HashSet<string> focusedOrderIds = new();
        private float focusedOrderUntil;
        private float nextTipVoiceAt;
        private float lastLiveEventTime;
        public const float BossIntervalSeconds = 900f; // 15 minutes
        public const int MaxVisibleDragonsOnMap = 200;
        private const float ArenaPkCooldownSeconds = 60f;
        private const int MaxPkMatchesPerMinute = 3;
        private const float ExpRainIntervalSeconds = 5f;
        private const float ExpRainBasePct = 0.002f;
        private const float MeteorSkTickSeconds = 3f;
        private const int X2ExpCoinTarget = 500;
        private const float CoinX2ExpDurationSeconds = 300f;
        private const int BossSkRainCoinTarget = 1000;
        private const float BossSkRainTickSeconds = 3f;
        private float lastArenaPkAt = -999f;
        private float nextExpRainAt = 5f;
        private bool expRainAnnounced;
        private float nextExpRainDropSpawnAt;
        private int x2ExpCoinProgress;
        private float coinX2ExpRemainingSeconds;
        private int coinX2ExpMultiplier = 2;
        private int bossSkRainCoinProgress;
        private int bossSkRainLevel;
        private float nextBossSkRainTickAt;
        private bool meteorShowerAnnounced;
        private float nextMeteorSkTickAt;
        private float nextMeteorSpawnAt;
        private float operatorSkRainRemainingSeconds;

        private static int GetHalfHourCycleMinute() => DateTime.Now.Minute % 30;
        private bool IsExpRainScheduleActive() => !isBossRunning && GetHalfHourCycleMinute() >= 5 && GetHalfHourCycleMinute() < 10;
        private bool IsSkRainScheduleActive() => !isBossRunning && GetHalfHourCycleMinute() >= 10 && GetHalfHourCycleMinute() < 15;

        public int X2ExpCoinProgress => x2ExpCoinProgress;
        public int X2ExpCoinTargetValue => X2ExpCoinTarget;
        public bool IsCoinX2ExpActive => coinX2ExpRemainingSeconds > 0f;
        public float CoinX2ExpSecondsLeft => Mathf.Max(0f, coinX2ExpRemainingSeconds);
        public int BossSkRainCoinProgress => bossSkRainCoinProgress;
        public int BossSkRainCoinTargetValue => BossSkRainCoinTarget;
        public int BossSkRainLevel => bossSkRainLevel;
        public bool IsBossSkRainActive => IsBossModeActive && bossSkRainLevel > 0;
        public int CurrentExpRainMultiplier
        {
            get
            {
                if (isBossRunning) return 0;
                bool sched = IsExpRainScheduleActive();
                bool coin = coinX2ExpRemainingSeconds > 0f;
                if (!sched && !coin) return 0;
                if (sched && coin) return 3;
                return coin ? Mathf.Clamp(coinX2ExpMultiplier, 2, 3) : 1;
            }
        }
        private readonly Queue<float> recentPkTimestamps = new();
        private readonly List<ExpRainDrop> expRainDrops = new();
        private readonly List<MeteorDrop> meteorDrops = new();

        private struct ExpRainDrop
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public float Speed;
            public float MinY;
            public bool IsDouble;
        }

        private struct MeteorDrop
        {
            public GameObject Go;
            public Vector3 Velocity;
            public float GroundY;
        }
        private float nextVisibleCapSyncAt;
        private static readonly string[] BossSpeciesPool = { "am_1", "hoa_4", "thuy_2", "quang_1" };
        private static readonly string[] BossTitles =
        {
            "Hỗn Mang Ma Vương",
            "Viêm Lôi Cổ Long",
            "Hàn Uyên Đế Long",
            "Thái Cổ Thánh Long"
        };

        private float nextWelcomeVoiceAt;
        private bool isBossRunning;
        private bool bossPreWarningAnnounced;
        private float nextBossAt;
        private int bossSpawnIndex;
        private DragonActor activeBossActor;
        private DragonActor currentUhdActor;
        private GameObject activePkClashObj;
        private string chienThanUserId;
        private string doLongUserId;

        public event Action<string, Color> FeedMessage;
        public event Action<string> BannerMessage;
        public event Action<DragonPlayerData> FocusedDragonChanged;

        public int Count => players.Count;
        public bool IsEvolutionBusy => isArenaRunning || arenaQueue.Count > 0 || isEvolutionRunning || isPkRunning || isBossRunning;
        public bool IsBossModeActive => isBossRunning || ActiveBossState != null;
        public bool IsBossPreWarningActive
        {
            get
            {
                if (isBossRunning || IsBossModeActive) return false;
                float untilBoss = nextBossAt - Time.unscaledTime;
                return untilBoss <= 30f && untilBoss > 0f;
            }
        }
        public bool IsPkActive => isPkRunning || ActivePkState != null;
        public bool IsSpotlightOverlayActive =>
            isEvolutionRunning ||
            isPkRunning ||
            singleFocusSpotlightActive ||
            (ActiveBossState != null && ActiveBossState.IsVictoryPhase && ActiveBossState.HonorSpotlightActive);

        public void ToggleDragonQualityMode()
        {
            bool nextUltra = !DragonSpriteLibrary.IsUltraHdMode;
            DragonSpriteLibrary.SetUltraHdMode(nextUltra);
            UpdateSmartUhdFocus();
            foreach (DragonActor actor in actors.Values)
            {
                if (actor != null) actor.ReloadSpriteFrames();
            }
            if (activeBossActor != null)
                activeBossActor.ReloadSpriteFrames();
            FeedMessage?.Invoke(
                nextUltra ? "Chất lượng rồng: SIÊU NÉT THÔNG MINH (UHD khi focus Tier 3)" : "Chất lượng rồng: CHỈ HD (640×360)",
                new Color(0.45f, 0.95f, 1f));
        }

        private void UpdateSmartUhdFocus()
        {
            bool bossActive = IsBossModeActive;
            bool wideRest = cameraController != null && cameraController.IsInWideRest;
            Transform focusTf = (cameraController != null && cameraController.IsFocused && !wideRest)
                ? cameraController.FocusedTarget
                : null;

            DragonActor nextUhd = null;
            foreach (DragonActor actor in actors.Values)
            {
                if (actor == null || actor.Data == null) continue;
                int tier = DragonCatalog.GetTierForLevel(actor.Data.level);
                bool isFocusedActor = focusTf != null && actor.transform == focusTf;
                bool isHealthy = !actor.IsDimmed && DragonCatalog.GetSkState(actor.Data.sk) >= SkState.Normal;

                DragonQualityTier desired;
                if (tier >= 3)
                {
                    bool allowUhd = DragonSpriteLibrary.IsUltraHdMode && !bossActive && !isPkRunning && isFocusedActor && isHealthy;
                    desired = allowUhd ? DragonQualityTier.Uhd : DragonQualityTier.Hd;
                    if (allowUhd) nextUhd = actor;
                }
                else
                {
                    bool needHd = !wideRest && ((isFocusedActor && !actor.IsDimmed) || (isPkRunning && !actor.IsDimmed));
                    desired = needHd ? DragonQualityTier.Hd : DragonQualityTier.Sd;
                }

                actor.SetQualityTier(desired);
            }
            currentUhdActor = nextUhd;
        }
        public float SecondsUntilNextBoss => Mathf.Max(0f, nextBossAt - Time.unscaledTime);

        private static float GetNextHalfHourUnscaledTime()
        {
            DateTime now = DateTime.Now;
            int nextHalfHourMinute = ((now.Minute / 30) + 1) * 30;
            DateTime target = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Local)
                .AddMinutes(nextHalfHourMinute);
            double secondsRemaining = Math.Max(1.0, (target - now).TotalSeconds);
            return Time.unscaledTime + (float)secondsRemaining;
        }

        private static float GetInitialBossStartTime()
        {
            // First 5 minutes of every 30-minute cycle (0..4, 30..34) belong to BOSS.
            if (DateTime.Now.Minute % 30 < 5)
                return Time.unscaledTime + 1.5f;
            return GetNextHalfHourUnscaledTime();
        }
        public PkUiState ActivePkState { get; private set; }
        public BossUiState ActiveBossState { get; private set; }

        public void Initialize(DragonMapBuilder map, DragonCameraController cam)
        {
            mapBuilder = map;
            cameraController = cam;
            if (cameraController != null)
            {
                cameraController.OnWideRestStarted += AnnounceTop3Voice;
                cameraController.OnWideRestStarted += AnnounceRealmWelcomeOnWideRest;
            }
            nextSkDecayAt = Time.unscaledTime + 60f;
            nextSaveAt = Time.unscaledTime + 30f;
            lastGiftTime = Time.unscaledTime;
            lastLiveEventTime = Time.unscaledTime;
            nextHungryFocusAt = Time.unscaledTime + 15f;
            nextTop3VoiceAt = Time.unscaledTime + 600f;
            nextTipVoiceAt = Time.unscaledTime + 10f;
            nextBossAt = GetInitialBossStartTime();

            foreach (DragonPlayerData saved in DragonPersistence.LoadAll())
            {
                if (string.IsNullOrWhiteSpace(saved.userId)) continue;
                players[saved.userId] = saved;
                SpawnActor(saved);
            }
            ApplyVisibleDragonCap();
            RefreshTop5Snapshot();

            if (Camera.main != null)
            {
                GameObject overlayObj = new("SpotlightOverlay");
                overlayObj.transform.SetParent(Camera.main.transform, false);
                overlayObj.transform.localPosition = new Vector3(0f, 0f, 11.5f);
                overlayObj.transform.localScale = new Vector3(90f, 90f, 1f);
                spotlightOverlay = overlayObj.AddComponent<SpriteRenderer>();
                spotlightOverlay.sprite = DragonSpriteLibrary.GetWhiteSquare();
                spotlightOverlay.color = new Color(0.02f, 0.03f, 0.07f, 0f);
                spotlightOverlay.sortingOrder = 3;
            }
        }

        private void Update()
        {
            bool inBossVictory = ActiveBossState != null && ActiveBossState.IsVictoryPhase;
            if (singleFocusSpotlightActive && !isEvolutionRunning && !isPkRunning && !inBossVictory &&
                (IsBossPreWarningActive || Time.unscaledTime >= singleFocusSpotlightUntil))
            {
                singleFocusSpotlightActive = false;
                ClearSpotlight();
                if (isBossRunning && activeBossActor != null)
                    activeBossActor.SetFocusedOrder(true);
            }

            if (focusedOrderIds.Count > 0 && !isEvolutionRunning && !isPkRunning && !inBossVictory && Time.unscaledTime >= focusedOrderUntil)
            {
                ClearFocusedOrder();
            }

            if (spotlightOverlay != null)
            {
                bool bossHonorStage = ActiveBossState != null && ActiveBossState.IsVictoryPhase && ActiveBossState.HonorSpotlightActive;
                bool showOverlay = isEvolutionRunning || isPkRunning || bossHonorStage || singleFocusSpotlightActive;
                float targetAlpha = showOverlay ? 0.68f : 0f;
                Color c = spotlightOverlay.color;
                c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 5f);
                spotlightOverlay.color = c;
            }
            if (Time.unscaledTime >= nextSkDecayAt)
            {
                nextSkDecayAt = Time.unscaledTime + 60f;
                if (!isBossRunning)
                    TickSkDecay();
            }

            // Freeze X2 EXP countdown while Boss mode is active
            if (!IsBossModeActive && coinX2ExpRemainingSeconds > 0f)
            {
                coinX2ExpRemainingSeconds = Mathf.Max(0f, coinX2ExpRemainingSeconds - Time.unscaledDeltaTime);
                if (coinX2ExpRemainingSeconds <= 0f)
                    coinX2ExpMultiplier = 2;
            }
            if (!IsBossModeActive && operatorSkRainRemainingSeconds > 0f)
                operatorSkRainRemainingSeconds = Mathf.Max(0f, operatorSkRainRemainingSeconds - Time.unscaledDeltaTime);

            UpdateExpRainVisuals();
            if (Time.unscaledTime >= nextExpRainAt)
            {
                nextExpRainAt = Time.unscaledTime + ExpRainIntervalSeconds;
                if (players.Count > 0 && CurrentExpRainMultiplier > 0)
                    TickExpRain();
            }

            UpdateMeteorShower();

            if (!isBossRunning && !bossPreWarningAnnounced)
            {
                float untilBoss = nextBossAt - Time.unscaledTime;
                if (untilBoss <= 30f && untilBoss > 1.5f && players.Count > 0)
                {
                    bossPreWarningAnnounced = true;
                    string upcomingBoss = BossTitles[bossSpawnIndex % BossTitles.Length];
                    BannerMessage?.Invoke($"⏳ 30 GIÂY NỮA BOSS {upcomingBoss.ToUpperInvariant()} SẮP GIÁNG LÂM! Anh em chuẩn bị!");
                    FeedMessage?.Invoke($"Cảnh báo 30s: Boss {upcomingBoss} sắp giáng lâm! Mau hồi SK chuẩn bị!", new Color(1f, 0.68f, 0.22f));
                    string[] preWarnVoices =
                    {
                        $"Boss {upcomingBoss} sắp giáng lâm sau 30 giây nữa, anh em nạp đầy sức khỏe chuẩn bị!",
                        $"Cảnh báo 30 giây! Boss {upcomingBoss} sắp giáng lâm, anh em chuẩn bị đội hình khô máu nào!",
                        $"Đếm ngược 30 giây! Boss {upcomingBoss} sắp giáng lâm, rồng ai đang đói mau tiếp sức lẹ!"
                    };
                    DragonVoicePlayer.Instance?.Say(PickNonRepeatingVoice("boss_prewarn", preWarnVoices), true);
                }
            }

            if (!isBossRunning && Time.unscaledTime >= nextBossAt)
            {
                if (HasEligibleBossParticipants())
                {
                    bossPreWarningAnnounced = false;
                    nextBossAt = GetNextHalfHourUnscaledTime();
                    EnqueueBossRaid();
                }
                else
                {
                    nextBossAt = Time.unscaledTime + (DateTime.Now.Minute % 30 < 5 ? 3f : 20f);
                }
            }

            if (Time.unscaledTime >= nextSaveAt)
            {
                nextSaveAt = Time.unscaledTime + 30f;
                DragonPersistence.SaveAll(players.Values);
            }

            if (!IsEvolutionBusy && Time.unscaledTime >= nextVisibleCapSyncAt)
            {
                nextVisibleCapSyncAt = Time.unscaledTime + 2.0f;
                ApplyVisibleDragonCap();
            }

            FlushPendingGiftVoices();
            UpdateCameraDragonArea();
            UpdateSmartUhdFocus();
            TryPlayIdleTipVoice();

            bool camBusy = cameraController != null && (cameraController.IsInWideRest || cameraController.IsWideRestDue || cameraController.IsFocused);
            if (!IsEvolutionBusy && !IsBossPreWarningActive && !camBusy && Time.unscaledTime >= nextElementChampionShowcaseAt)
            {
                if (TryShowcaseElementChampion())
                {
                    nextHungryFocusAt = Time.unscaledTime + 8.5f;
                    return;
                }
            }

            if (!IsEvolutionBusy && !camBusy && Time.unscaledTime - lastGiftTime >= 15f && Time.unscaledTime >= nextHungryFocusAt)
            {
                nextHungryFocusAt = Time.unscaledTime + 8.5f;
                List<DragonPlayerData> top3 = GetTopDragons(3)
                    .Where(d => actors.ContainsKey(d.userId))
                    .ToList();
                List<DragonPlayerData> hungry = players.Values
                    .Where(d => DragonCatalog.GetSkState(d.sk) == SkState.Exhausted && actors.ContainsKey(d.userId))
                    .ToList();

                bool pickTop = (idleFocusTopNext && top3.Count > 0) || (hungry.Count == 0 && top3.Count > 0);
                if (pickTop)
                {
                    idleFocusTopNext = false;
                    List<int> pickPool = new(top3.Count);
                    for (int i = 0; i < top3.Count; i++)
                    {
                        if (top3.Count == 1 || top3[i].userId != lastIdleTopUserId)
                            pickPool.Add(i);
                    }
                    int pickIdx = pickPool[UnityEngine.Random.Range(0, pickPool.Count)];
                    DragonPlayerData target = top3[pickIdx];
                    lastIdleTopUserId = target.userId;
                    int rank = pickIdx + 1;

                    if (actors.TryGetValue(target.userId, out DragonActor actor) && actor != null)
                    {
                        FocusDragon(target, actor, new Vector3(0f, 0.45f, 0f), 5.0f, 4.8f);
                        FocusedDragonChanged?.Invoke(target);
                        DragonSpecies sp = DragonCatalog.GetSpecies(target.speciesId);
                        string spokenOwner = DragonNameFilter.SpeakableName(target.nickname);
                        string[] topLines = rank switch
                        {
                            1 => new[]
                            {
                                $"Đỉnh nóc kịch trần! Top 1 {spokenOwner} cùng {sp.Name} cấp {target.level}, nhìn thôi đã thấy mùi vô địch!",
                                $"Tránh đường cho Top 1 {spokenOwner}! {sp.Name} đi tới đâu, cả bản đồ run tới đó!",
                                $"Ngai vàng đang gọi tên {spokenOwner}! {sp.Name} cấp {target.level}, gáy khét lẹt mà cực kỳ uy tín!",
                                $"Xin chào trùm cuối {spokenOwner}! {sp.Name} đứng Top 1 nhẹ nhàng như đi dạo công viên!"
                            },
                            2 => new[]
                            {
                                $"Top 2 gọi tên {spokenOwner} và {sp.Name} cấp {target.level}! Chỉ cách ngai vàng đúng một cái chớp mắt!",
                                $"Á quân {spokenOwner} đang thở ngay sau gáy Top 1! {sp.Name} sẵn sàng lật kèo bất cứ lúc nào!",
                                $"Gương mặt vàng trong làng bám đuổi: Top 2 {spokenOwner} với {sp.Name}, ngầu lòi không kém ai!",
                                $"Top 2 {spokenOwner} đây rồi! {sp.Name} đang mài móng chờ ngày soán ngôi Top 1!"
                            },
                            _ => new[]
                            {
                                $"Top 3 {spokenOwner} cùng {sp.Name} cấp {target.level}! Đứng vững trên bục vinh quang, đụng vào là bỏng tay!",
                                $"Chào mừng Top 3 {spokenOwner}! {sp.Name} tuy đứng ba nhưng độ ngầu không hề thua kém!",
                                $"Trong Top 3 có {spokenOwner}! {sp.Name} đang tích lực âm thầm, chuẩn bị bứt tốc lên đỉnh!",
                                $"Chiến thần Top 3 {spokenOwner} xuất hiện! {sp.Name} cấp {target.level}, muốn vào Top phải bước qua xác bé!"
                            }
                        };
                        string chosen = PickNonRepeatingVoice($"top{rank}", topLines);
                        DragonVoicePlayer.Instance?.SayLow(chosen);
                    }
                }
                else if (hungry.Count > 0)
                {
                    idleFocusTopNext = true;
                    DragonPlayerData target = hungry[hungryFocusIndex++ % hungry.Count];
                    if (actors.TryGetValue(target.userId, out DragonActor actor) && actor != null)
                    {
                        FocusDragon(target, actor, new Vector3(0f, 0.45f, 0f), 5.0f, 4.8f);
                        FocusedDragonChanged?.Invoke(target);
                        DragonSpecies sp = DragonCatalog.GetSpecies(target.speciesId);
                        string spokenOwner = DragonNameFilter.SpeakableName(target.nickname);
                        string[] hungryLines =
                        {
                            $"Alo {spokenOwner} ơi! {sp.Name} đói đến mức sắp gặm luôn màn hình rồi, mau cho ăn để còn cày cấp nha!",
                            $"Rồng của {spokenOwner} ốm nhom rồi kìa! Cho {sp.Name} ăn đi không gió thổi bay mất bây giờ!",
                            $"{spokenOwner} ơi, {sp.Name} đang đói meo râu rồi! Cho ăn lẹ để còn cày kinh nghiệm lên cấp nhé!",
                            $"Báo động! {sp.Name} của {spokenOwner} sắp xỉu vì đói bụng, gửi thịt tiếp năng lượng để quẩy tiếp nào!",
                            $"{spokenOwner} bỏ rơi {sp.Name} lâu quá rồi kìa! Cho bé ăn một bữa no nê để tăng cấp vù vù đi thôi!",
                            $"{sp.Name} đang nhìn {spokenOwner} bằng ánh mắt đói khát! Hồi sức khỏe ngay kẻo lỡ kèo P K!",
                            $"Cấp cứu {spokenOwner} ơi! {sp.Name} đói rã rời chân tay rồi, tiếp tế chút thịt cứu đói đi!"
                        };
                        string chosen = PickNonRepeatingVoice("hungry", hungryLines);
                        DragonVoicePlayer.Instance?.SayLow(chosen);
                    }
                }
            }
        }

        private void OnApplicationQuit()
        {
            DragonPersistence.SaveAll(players.Values);
        }

        private void ClearExpRainDrops()
        {
            for (int i = 0; i < expRainDrops.Count; i++)
            {
                if (expRainDrops[i].Go != null) Destroy(expRainDrops[i].Go);
            }
            expRainDrops.Clear();
        }

        private void UpdateExpRainVisuals()
        {
            Camera cam = Camera.main;
            if (isBossRunning || players.Count == 0 || cam == null)
            {
                if (expRainDrops.Count > 0) ClearExpRainDrops();
                return;
            }

            int mult = CurrentExpRainMultiplier;
            bool isDouble = mult > 0;
            if (!isDouble)
            {
                expRainAnnounced = false;
            }
            else if (!expRainAnnounced)
            {
                expRainAnnounced = true;
                string multText = mult > 1 ? $" x{mult}" : string.Empty;
                FeedMessage?.Invoke($"🌧️ MƯA HẠT EXP{multText} đã bật trong 5 phút!", new Color(1f, 0.88f, 0.25f));
            }
            float spawnInterval = 0.06f;
            int maxDrops = 42;

            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            Vector3 camPos = cam.transform.position;

            if (isDouble && Time.unscaledTime >= nextExpRainDropSpawnAt && expRainDrops.Count < maxDrops)
            {
                nextExpRainDropSpawnAt = Time.unscaledTime + spawnInterval;
                GameObject dropObj = new("ExpRainArrow");
                dropObj.transform.position = new Vector3(
                    camPos.x + UnityEngine.Random.Range(-halfW * 0.95f, halfW * 0.95f),
                    camPos.y + halfH + 0.4f,
                    -0.05f
                );
                float size = UnityEngine.Random.Range(0.42f, 0.60f);
                dropObj.transform.localScale = Vector3.one * size;
                SpriteRenderer sr = dropObj.AddComponent<SpriteRenderer>();
                sr.sprite = DragonSpriteLibrary.GetExpUpArrowSprite();
                sr.color = new Color(0.85f, 1f, 0.88f, 0.96f);
                sr.sortingOrder = 14;

                expRainDrops.Add(new ExpRainDrop
                {
                    Go = dropObj,
                    Sr = sr,
                    Speed = UnityEngine.Random.Range(4.0f, 6.5f),
                    MinY = camPos.y + UnityEngine.Random.Range(-halfH * 0.85f, halfH * 0.2f),
                    IsDouble = isDouble,
                });
            }

            float dt = Time.deltaTime;
            for (int i = expRainDrops.Count - 1; i >= 0; i--)
            {
                ExpRainDrop drop = expRainDrops[i];
                if (drop.Go == null)
                {
                    expRainDrops.RemoveAt(i);
                    continue;
                }
                Vector3 pos = drop.Go.transform.position;
                pos.y -= drop.Speed * dt;
                drop.Go.transform.position = pos;
                if (pos.y <= drop.MinY)
                {
                    Color splashCol = drop.IsDouble
                        ? new Color(0.45f, 1f, 0.55f, 0.85f)
                        : new Color(0.28f, 0.95f, 0.46f, 0.72f);
                    SpawnGroundSplash(pos, splashCol, false);
                    Destroy(drop.Go);
                    expRainDrops.RemoveAt(i);
                }
            }
        }

        private void ClearMeteorDrops()
        {
            for (int i = 0; i < meteorDrops.Count; i++)
            {
                if (meteorDrops[i].Go != null) Destroy(meteorDrops[i].Go);
            }
            meteorDrops.Clear();
        }

        private void SpawnGroundSplash(Vector3 worldPos, Color color, bool isMeteor)
        {
            GameObject ringObj = new(isMeteor ? "MeteorSplash" : "RainSplash");
            ringObj.transform.position = new Vector3(worldPos.x, worldPos.y, -0.04f);
            ringObj.transform.localScale = new Vector3(1f, 0.45f, 1f);
            SpriteRenderer sr = ringObj.AddComponent<SpriteRenderer>();
            sr.sprite = DragonSpriteLibrary.GetSoftGlow();
            sr.color = color;
            sr.sortingOrder = isMeteor ? 16 : 13;

            PkVfxFader f = ringObj.AddComponent<PkVfxFader>();
            f.Sr = sr;
            f.Life = isMeteor ? 0.55f : 0.34f;
            f.StartColor = color;
            float endW = isMeteor ? 1.55f : 0.48f;
            f.StartScale = new Vector3(isMeteor ? 0.28f : 0.10f, isMeteor ? 0.14f : 0.05f, 1f);
            f.EndScale = new Vector3(endW, endW * 0.44f, 1f);
            f.FadePower = 1.5f;
            f.Apply();

            if (isMeteor)
            {
                for (int i = 0; i < 4; i++)
                {
                    GameObject spark = new("MeteorSpark");
                    spark.transform.position = new Vector3(worldPos.x, worldPos.y, -0.05f);
                    SpriteRenderer ssr = spark.AddComponent<SpriteRenderer>();
                    ssr.sprite = DragonSpriteLibrary.GetBubbleSprite();
                    ssr.color = Color.white;
                    ssr.sortingOrder = 17;
                    float angle = (i * 45f + UnityEngine.Random.Range(10f, 35f)) * Mathf.Deg2Rad;
                    PkVfxFader sf = spark.AddComponent<PkVfxFader>();
                    sf.Sr = ssr;
                    sf.Life = 0.42f;
                    sf.Velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f, 0f) * UnityEngine.Random.Range(1.4f, 2.6f);
                    sf.StartColor = new Color(1f, 1f, 1f, 0.95f);
                    sf.StartScale = Vector3.one * 0.11f;
                    sf.EndScale = Vector3.one * 0.02f;
                    sf.FadePower = 1.4f;
                    sf.Apply();
                }
            }
        }

        private void UpdateMeteorShower()
        {
            Camera cam = Camera.main;
            if (players.Count == 0 || cam == null)
            {
                if (meteorDrops.Count > 0) ClearMeteorDrops();
                return;
            }

            float now = Time.unscaledTime;
            bool isBossSkActive = isBossRunning && ActiveBossState != null && !ActiveBossState.IsVictoryPhase && bossSkRainLevel > 0;
            bool isScheduleActive = !isBossRunning && (IsSkRainScheduleActive() || operatorSkRainRemainingSeconds > 0f);
            bool isActive = isBossSkActive || isScheduleActive;

            if (!isActive)
            {
                if (meteorDrops.Count > 0) ClearMeteorDrops();
                meteorShowerAnnounced = false;
                return;
            }

            if (isScheduleActive && !meteorShowerAnnounced)
            {
                meteorShowerAnnounced = true;
                nextMeteorSkTickAt = now + MeteorSkTickSeconds;
                FeedMessage?.Invoke("💚 MƯA HỒI SỨC KHỎE xuất hiện! Hồi +1 SK mỗi 3 giây (tối đa 100 SK) trong 5 phút!", new Color(0.55f, 1f, 0.72f));
            }

            if (isBossSkActive)
            {
                if (now >= nextBossSkRainTickAt)
                {
                    nextBossSkRainTickAt = now + BossSkRainTickSeconds;
                    TickMeteorSkRecovery(bossSkRainLevel);
                }
            }
            else if (isScheduleActive && now >= nextMeteorSkTickAt)
            {
                nextMeteorSkTickAt = now + MeteorSkTickSeconds;
                TickMeteorSkRecovery(1);
            }

            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            Vector3 camPos = cam.transform.position;

            if (isActive && now >= nextMeteorSpawnAt && meteorDrops.Count < 16)
            {
                nextMeteorSpawnAt = now + UnityEngine.Random.Range(0.16f, 0.32f);
                GameObject plusObj = new("HealPlusDrop");
                float startX = camPos.x + UnityEngine.Random.Range(-halfW * 0.92f, halfW * 0.92f);
                float startY = camPos.y + halfH + 0.6f;
                plusObj.transform.position = new Vector3(startX, startY, -0.06f);

                Vector3 vel = new Vector3(UnityEngine.Random.Range(-0.45f, 0.45f), -UnityEngine.Random.Range(3.2f, 5.0f), 0f);
                SpriteRenderer sr = plusObj.AddComponent<SpriteRenderer>();
                sr.sprite = DragonSpriteLibrary.GetHealPlusSprite();
                sr.color = new Color(0.85f, 1f, 0.90f, 0.95f);
                sr.sortingOrder = 16;
                plusObj.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.42f, 0.62f);

                meteorDrops.Add(new MeteorDrop
                {
                    Go = plusObj,
                    Velocity = vel,
                    GroundY = camPos.y + UnityEngine.Random.Range(-halfH * 0.85f, halfH * 0.15f),
                });
            }

            float dt = Time.deltaTime;
            for (int i = meteorDrops.Count - 1; i >= 0; i--)
            {
                MeteorDrop m = meteorDrops[i];
                if (m.Go == null)
                {
                    meteorDrops.RemoveAt(i);
                    continue;
                }
                Vector3 pos = m.Go.transform.position + m.Velocity * dt;
                m.Go.transform.position = pos;
                if (pos.y <= m.GroundY)
                {
                    SpawnGroundSplash(pos, new Color(0.35f, 1f, 0.62f, 0.85f), false);
                    Destroy(m.Go);
                    meteorDrops.RemoveAt(i);
                }
            }
        }

        private void TickMeteorSkRecovery(int skAmount = 1)
        {
            int gain = Mathf.Max(1, skAmount);
            bool anyChanged = false;
            foreach (DragonPlayerData d in players.Values)
            {
                if (d == null || d.sk >= 100) continue;
                int prevSk = d.sk;
                d.sk = Mathf.Min(100, d.sk + gain);
                anyChanged = true;

                if (actors.TryGetValue(d.userId, out DragonActor actor) && actor != null && actor.gameObject.activeInHierarchy)
                {
                    if (prevSk == 0 || d.sk == 100)
                        actor.RefreshVisuals();
                    actor.ShowFloatingText($"+{gain} SK", actor.CurrentSkBarColor, 1.6f);
                }
            }
            if (anyChanged)
                DragonPersistence.SaveAll(players.Values);
        }

        private void TickExpRain()
        {
            int mult = CurrentExpRainMultiplier;
            bool isDouble = mult > 0;
            if (!isDouble)
            {
                expRainAnnounced = false;
            }
            else if (!expRainAnnounced)
            {
                expRainAnnounced = true;
                string multText = mult > 1 ? $" x{mult}" : string.Empty;
                FeedMessage?.Invoke($"🌧️ MƯA HẠT EXP{multText} đã bật trong 5 phút!", new Color(1f, 0.88f, 0.25f));
            }
            if (!isDouble) return;
            bool anyChanged = false;

            foreach (DragonPlayerData d in players.Values.ToList())
            {
                if (d == null || d.level >= DragonCatalog.MaxLevel) continue;

                int needed = DragonCatalog.GetExpToNextLevel(d.level);
                int gainedExp = Mathf.Max(1, Mathf.RoundToInt(needed * ExpRainBasePct)) * mult;

                DragonCatalog.ApplyExp(d, gainedExp, out bool leveledUp, out int btLevel);
                anyChanged = true;

                if (leveledUp)
                {
                    SyncDragonBossHpOnStatChange(d);
                    DragonSfxPlayer.Instance?.PlayLevelUp(0.3f);
                }

                if (btLevel > 0)
                {
                    HandleNonGiftBreakthrough(d, btLevel);
                }
                else if (actors.TryGetValue(d.userId, out DragonActor actor) && actor != null && actor.gameObject.activeInHierarchy)
                {
                    if (leveledUp) actor.RefreshVisuals();
                    string label = mult > 1 ? $"+{gainedExp:N0} EXP (x{mult})" : $"+{gainedExp:N0} EXP";
                    Color col = mult >= 3
                        ? new Color(1f, 0.55f, 0.25f)
                        : (mult == 2 ? new Color(1f, 0.88f, 0.25f) : new Color(0.45f, 1f, 0.72f));
                    actor.ShowFloatingText(label, col, 2.0f);
                }
            }

            if (anyChanged)
            {
                DragonPersistence.SaveAll(players.Values);
                CheckTop5Overtake();
            }
        }

        public void TickSkDecay()
        {
            bool anyChanged = false;
            foreach (DragonPlayerData d in players.Values)
            {
                if (d.sk <= 0) continue;
                int drop = d.sk > 100 ? 2 : 1;
                d.sk = Mathf.Max(0, d.sk - drop);
                anyChanged = true;
                if (actors.TryGetValue(d.userId, out DragonActor actor))
                    actor.RefreshVisuals();
            }
            if (anyChanged)
            {
                if (!IsEvolutionBusy) ApplyVisibleDragonCap();
                DragonPersistence.SaveAll(players.Values);
                CheckTop5Overtake();
            }
        }

        private readonly HashSet<DragonActor> hiddenByZoneEditor = new();
        private bool zoneEditorHidden;

        public void SetZoneEditorHidden(bool hidden)
        {
            zoneEditorHidden = hidden;
            if (hidden)
            {
                hiddenByZoneEditor.Clear();
                foreach (DragonActor actor in actors.Values)
                {
                    if (actor != null && actor.gameObject.activeSelf)
                    {
                        hiddenByZoneEditor.Add(actor);
                        actor.gameObject.SetActive(false);
                    }
                }
                if (activeBossActor != null && activeBossActor.gameObject.activeSelf)
                {
                    hiddenByZoneEditor.Add(activeBossActor);
                    activeBossActor.gameObject.SetActive(false);
                }
            }
            else
            {
                foreach (DragonActor actor in hiddenByZoneEditor)
                {
                    if (actor != null)
                        actor.gameObject.SetActive(true);
                }
                hiddenByZoneEditor.Clear();
                ApplyVisibleDragonCap();
            }
        }

        public void ApplyVisibleDragonCap()
        {
            if (zoneEditorHidden || isBossRunning || IsBossModeActive || isPkRunning || isEvolutionRunning) return;
            if (actors.Count <= MaxVisibleDragonsOnMap)
            {
                foreach (DragonActor a in actors.Values)
                    if (a != null) a.SetActorVisible(true);
                return;
            }

            List<DragonPlayerData> prioritized = players.Values
                .Where(d => d != null && actors.TryGetValue(d.userId, out DragonActor a) && a != null)
                .OrderByDescending(d => d.sk)
                .ThenByDescending(d => DragonCatalog.GetPowerScore(d))
                .ThenByDescending(d => d.lastActiveUnix)
                .ToList();

            for (int i = 0; i < prioritized.Count; i++)
            {
                if (actors.TryGetValue(prioritized[i].userId, out DragonActor a) && a != null)
                    a.SetActorVisible(i < MaxVisibleDragonsOnMap);
            }
        }

        public IEnumerable<DragonPlayerData> GetTopDragons(int count = 5)
        {
            return players.Values
                .Where(d => d != null && actors.TryGetValue(d.userId, out DragonActor actor) && actor != null)
                .OrderByDescending(d => DragonCatalog.GetPowerScore(d))
                .ThenByDescending(d => d.level)
                .Take(count);
        }

        private void RefreshTop5Snapshot()
        {
            lastTop5Ranks.Clear();
            List<DragonPlayerData> top = GetTopDragons(5).ToList();
            for (int i = 0; i < top.Count; i++)
                lastTop5Ranks[top[i].userId] = i + 1;
            top5SnapshotReady = true;
            ApplyTop3Glow(top);
            RefreshElementEmperors();
            RefreshBossTitles();
        }

        private static readonly DragonElement[] EmperorElements =
        {
            DragonElement.Hoa,
            DragonElement.Am,
            DragonElement.Thuy,
            DragonElement.Loi,
            DragonElement.Quang,
            DragonElement.Dia,
            DragonElement.Phong
        };

        private Dictionary<string, DragonElement> GetElementEmperorBadges()
        {
            Dictionary<DragonElement, string> topByElement = new();
            for (int e = 0; e < EmperorElements.Length; e++)
            {
                DragonElement el = EmperorElements[e];
                DragonPlayerData best = players.Values
                    .Where(d => d != null && actors.TryGetValue(d.userId, out DragonActor a) && a != null)
                    .Where(d =>
                    {
                        DragonSpecies sp = DragonCatalog.GetSpecies(d.speciesId);
                        return sp.Element == el || sp.SecondaryElement == el;
                    })
                    .OrderByDescending(d => DragonCatalog.GetPowerScore(d))
                    .ThenByDescending(d => d.level)
                    .FirstOrDefault();
                if (best != null)
                    topByElement[el] = best.userId;
            }

            Dictionary<string, DragonElement> badges = new();
            foreach (KeyValuePair<string, DragonActor> pair in actors)
            {
                if (pair.Value == null) continue;
                if (!players.TryGetValue(pair.Key, out DragonPlayerData d) || d == null) continue;

                DragonSpecies sp = DragonCatalog.GetSpecies(d.speciesId);
                if (topByElement.TryGetValue(sp.Element, out string t1) && t1 == pair.Key)
                    badges[pair.Key] = sp.Element;
                else if (sp.SecondaryElement.HasValue && topByElement.TryGetValue(sp.SecondaryElement.Value, out string t2) && t2 == pair.Key)
                    badges[pair.Key] = sp.SecondaryElement.Value;
            }
            return badges;
        }

        private void RefreshElementEmperors()
        {
            Dictionary<string, DragonElement> badges = GetElementEmperorBadges();
            foreach (KeyValuePair<string, DragonActor> pair in actors)
            {
                if (pair.Value == null) continue;
                if (badges.TryGetValue(pair.Key, out DragonElement el))
                    pair.Value.SetEmperorBadge(el);
                else
                    pair.Value.SetEmperorBadge(null);
            }
        }

        private BossTitleKind GetBossTitleForUser(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return BossTitleKind.None;
            // Prioritize Chiến Thần if the same player holds both titles
            if (userId == chienThanUserId) return BossTitleKind.ChienThan;
            if (userId == doLongUserId) return BossTitleKind.DoLong;
            return BossTitleKind.None;
        }

        private void RefreshBossTitles()
        {
            foreach (KeyValuePair<string, DragonActor> pair in actors)
            {
                if (pair.Value == null) continue;
                pair.Value.SetBossTitleBadge(GetBossTitleForUser(pair.Key));
            }
        }

        private void ApplyTop3Glow(List<DragonPlayerData> top)
        {
            foreach (KeyValuePair<string, DragonActor> pair in actors)
            {
                if (pair.Value == null) continue;
                int rank = 0;
                for (int i = 0; i < top.Count && i < 3; i++)
                {
                    if (top[i].userId == pair.Key)
                    {
                        rank = i + 1;
                        break;
                    }
                }
                pair.Value.SetTopRank(rank);
            }
        }

        private void CheckTop5Overtake()
        {
            if (!top5SnapshotReady)
            {
                RefreshTop5Snapshot();
                return;
            }

            List<DragonPlayerData> currentTop = GetTopDragons(5).ToList();
            bool hadFullTop5 = lastTop5Ranks.Count >= 5;
            DragonPlayerData bestClimber = null;
            int bestNewRank = int.MaxValue;

            for (int i = 0; i < currentTop.Count; i++)
            {
                DragonPlayerData d = currentTop[i];
                int newRank = i + 1;
                bool climbed = lastTop5Ranks.TryGetValue(d.userId, out int oldRank)
                    ? newRank < oldRank
                    : hadFullTop5;

                if (climbed && newRank < bestNewRank)
                {
                    bestNewRank = newRank;
                    bestClimber = d;
                }
            }

            lastTop5Ranks.Clear();
            for (int i = 0; i < currentTop.Count; i++)
                lastTop5Ranks[currentTop[i].userId] = i + 1;
            ApplyTop3Glow(currentTop);
            RefreshElementEmperors();
            RefreshBossTitles();

            if (bestClimber == null) return;

            DragonSpecies sp = DragonCatalog.GetSpecies(bestClimber.speciesId);
            string spokenOwner = DragonNameFilter.SpeakableName(bestClimber.nickname);
            string[] rankLines = bestNewRank switch
            {
                1 => new[]
                {
                    $"Biến lớn rồi! {spokenOwner} vừa đá bay cựu vương để leo thẳng lên Top 1, ngai vàng chính thức đổi chủ!",
                    $"Trời ơi tin được không! {spokenOwner} cùng {sp.Name} cướp ngôi Top 1, gáy vang cả bản đồ!",
                    $"Xin chào tân vương {spokenOwner}! Vừa soán ngôi Top 1 cực gắt, ai muốn bật thì bước ra!",
                    $"Báo động đỏ! {spokenOwner} leo lên Top 1 rồi, đề nghị các đại ca khác ngồi im cho bé thể hiện!"
                },
                2 => new[]
                {
                    $"Cảnh báo cho Top 1! {spokenOwner} vừa leo lên Top 2, đang thở ngay sau gáy rồi kìa!",
                    $"Quá khét {spokenOwner} ơi! {sp.Name} bứt tốc lên Top 2, chỉ còn cách ngai vàng một cái hắt hơi!",
                    $"Á quân mới gọi tên {spokenOwner}! Lên Top 2 nhẹ nhàng, chuẩn bị viết đơn xin lật đổ Top 1!",
                    $"Đừng chớp mắt! {spokenOwner} vừa vượt mặt leo lên Top 2, uy lực đúng kiểu người hệ chiến!"
                },
                3 => new[]
                {
                    $"Top 3 chính thức đổi chủ! {spokenOwner} cùng {sp.Name} leo lên bục vinh quang, mặt lạnh như tiền!",
                    $"Úi giời ơi {spokenOwner} leo thẳng lên Top 3! Hội Top đầu chuẩn bị tinh thần đi là vừa!",
                    $"Xin giới thiệu chiến thần mới của Top 3: {spokenOwner}! Đứng đây hơi chật nên bé phải leo lên thôi!",
                    $"Cú bứt phá cực gắt từ {spokenOwner}! Chính thức đặt chân vào Top 3, ngầu lòi hết nước chấm!"
                },
                4 => new[]
                {
                    $"Chào đón {spokenOwner} vừa vượt mặt leo lên Top 4! Chỗ ngồi êm quá nên chưa muốn dừng lại đâu!",
                    $"Âm thầm mà nguy hiểm! {spokenOwner} cùng {sp.Name} leo lên Top 4, đang nhăm nhe cướp chỗ Top 3!",
                    $"Ối dồi ôi {spokenOwner} lên Top 4 rồi kìa! Cẩn thận không bé ủi bay cả hội phía trên bây giờ!",
                    $"Tín hiệu vũ trụ gửi tới Top 3: {spokenOwner} vừa chiếm đóng Top 4, tốc độ leo rank quá ảo ma!"
                },
                _ => new[]
                {
                    $"Chính thức lọt Top 5! {spokenOwner} cùng {sp.Name} đá văng đối thủ để ghi danh lên bảng vàng!",
                    $"Hú hồn chưa! {spokenOwner} vừa chen chân thành công vào Top 5, từ nay xin phép được gáy nhẹ!",
                    $"Bảng xếp hạng rung chuyển! {spokenOwner} leo lên Top 5, mở bát hành trình chinh phục đỉnh cao!",
                    $"Hello Top 5! {spokenOwner} tới chơi rồi đây, ai đang ở Top trên nhớ giữ ghế cho chắc nhé!"
                }
            };
            DragonVoicePlayer.Instance?.Say(
                PickNonRepeatingVoice($"overtake_top{bestNewRank}", rankLines),
                priority: true,
                persistCache: false,
                replaceTag: "top_overtake");
        }

        private void TryPlayIdleTipVoice()
        {
            if (IsEvolutionBusy || Time.unscaledTime < nextTipVoiceAt) return;
            nextTipVoiceAt = Time.unscaledTime + 25f;
            nextHungryFocusAt = Mathf.Max(nextHungryFocusAt, Time.unscaledTime + 10f);

            string[] tips =
            {
                "Gõ nhận rồng viết liền để nhận rồng miễn phí, được đổi 3 lần mỗi ngày!",
                "Rồng hiếm song hệ cực mạnh, quay trúng sẽ được vinh danh toàn server!",
                "Gõ P K để đấu ngẫu nhiên cùng cấp! Khắc hệ tăng thêm 25 phần trăm sát thương!",
                "Sức khỏe vượt 100 đến 500 sẽ tăng tới 25 phần trăm máu, 15 phần trăm công và đạt 500 được đánh trước!",
                "Chạm mốc cấp 20, 40, 60, rồng sẽ tự động đột phá và tiến hóa ngay!",
                "Lạc mất rồng? Gõ tìm rồng viết liền để camera tìm lại ngay!",
                "Thả tim liên tục giúp rồng hồi sức khỏe và tăng kinh nghiệm miễn phí!"
            };

            string msg = PickNonRepeatingVoice("tips", tips);
            DragonVoicePlayer.Instance?.Say(msg, priority: true, persistCache: true, replaceTag: "idle_tip");
        }

        private void AnnounceRealmWelcomeOnWideRest()
        {
            if (IsEvolutionBusy) return;
            welcomeWideRestCount++;
            if (welcomeWideRestCount < 4) return;
            welcomeWideRestCount = 0;

            string[] welcomeRealmLines =
            {
                "Chào mừng mọi người đến với Long Tộc Đại Chiến! Nơi rồng thì biết bay còn mấy đại ca Top đầu thì đang gáy khét lẹt!",
                "Chào mừng mọi người đến với Long Tộc Đại Chiến! Sân chơi không dành cho người yếu tim, gõ nhận rồng thử vận may ngay!",
                "Chào mừng mọi người đến với Long Tộc Đại Chiến! Vào nhanh kẻo hội rồng trên bản đồ cân hết bảng xếp hạng bây giờ!"
            };
            string msg = PickNonRepeatingVoice("welcome_realm", welcomeRealmLines);
            DragonVoicePlayer.Instance?.SayLow(msg, persistCache: true);
        }

        private string PickNonRepeatingVoice(string category, string[] options)
        {
            if (options == null || options.Length == 0) return string.Empty;
            if (options.Length == 1) return options[0];

            if (!recentVoiceIndices.TryGetValue(category, out Queue<int> recent))
            {
                recent = new Queue<int>();
                recentVoiceIndices[category] = recent;
            }

            List<int> candidates = new(options.Length);
            for (int i = 0; i < options.Length; i++)
            {
                if (!recent.Contains(i)) candidates.Add(i);
            }
            if (candidates.Count == 0)
            {
                for (int i = 0; i < options.Length; i++) candidates.Add(i);
            }

            int chosen = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            recent.Enqueue(chosen);
            int minNoRepeat = Mathf.Max(2, options.Length / 2);
            int maxHistory = Mathf.Min(minNoRepeat, options.Length - 1);
            while (recent.Count > maxHistory) recent.Dequeue();
            return options[chosen];
        }

        private void AnnounceTop3Voice()
        {
            if (IsEvolutionBusy || players.Count == 0) return;
            wideRestCount++;
            if (wideRestCount < 9 && Time.unscaledTime < nextTop3VoiceAt) return;

            wideRestCount = 0;
            nextTop3VoiceAt = Time.unscaledTime + 600f;

            List<DragonPlayerData> top = GetTopDragons(3).ToList();
            if (top.Count == 0) return;

            System.Text.StringBuilder sb = new("Bảng xếp hạng hiện tại! ");
            for (int i = 0; i < top.Count; i++)
            {
                DragonPlayerData d = top[i];
                sb.Append($"Top {i + 1}: {DragonNameFilter.SpeakableName(d.nickname)}, cấp {d.level}! ");
            }
            DragonVoicePlayer.Instance?.Say(sb.ToString().Trim(), false);
            StartCoroutine(AnnounceTop3FocusRoutine(top));
        }

        private System.Collections.IEnumerator AnnounceTop3FocusRoutine(List<DragonPlayerData> top)
        {
            if (top == null || top.Count == 0) yield break;

            List<DragonPlayerData> activeTop = top.Where(d => d != null && actors.ContainsKey(d.userId)).ToList();
            if (activeTop.Count == 0) yield break;

            const float perDragonDuration = 3.2f;
            float totalDuration = perDragonDuration * activeTop.Count;
            string[] topIds = activeTop.Select(d => d.userId).ToArray();

            singleFocusSpotlightActive = true;
            singleFocusSpotlightUntil = Time.unscaledTime + totalDuration;
            SetSpotlight(topIds);
            SetFocusedOrder(totalDuration, topIds);

            for (int i = 0; i < activeTop.Count; i++)
            {
                if (IsEvolutionBusy) yield break;
                DragonPlayerData d = activeTop[i];
                if (actors.TryGetValue(d.userId, out DragonActor actor) && actor != null)
                {
                    cameraController?.FocusOn(actor.transform, new Vector3(0f, 0.45f, 0f), perDragonDuration, 4.8f);
                    FocusedDragonChanged?.Invoke(d);
                }
                yield return new WaitForSecondsRealtime(perDragonDuration);
            }

            if (!isEvolutionRunning && !isPkRunning)
            {
                singleFocusSpotlightActive = false;
                ClearSpotlight();
            }
        }

        public DragonPlayerData GetRandomDragon(string excludeUserId = null)
        {
            List<DragonPlayerData> list = players.Values.Where(d => d.userId != excludeUserId).ToList();
            if (list.Count == 0) return null;
            return list[UnityEngine.Random.Range(0, list.Count)];
        }

        public void HandleEvent(TikTokEvent ev)
        {
            if (ev == null) return;
            if (ev.type is "chat" or "gift" or "like" or "follow" or "share")
                lastLiveEventTime = Time.unscaledTime;
            if (ev.type == "chat")
                HandleChat(ev);
            else if (ev.type == "gift")
                HandleGift(ev);
            else if (ev.type == "like")
                HandleLike(ev);
            else if (ev.type == "follow")
                HandleFollow(ev);
            else if (ev.type == "share")
                HandleShare(ev);
            else if (ev.type == "member")
                HandleMember(ev);
            else if (ev.type == "reset")
                ResetAllGame();
            else if (ev.type == "x2exp")
                ActivateOperatorX2Exp();
            else if (ev.type == "hoisk")
                ActivateOperatorHoiSk();
            else if (ev.type == "boss")
                ActivateOperatorBoss();
        }

        private void ActivateOperatorX2Exp()
        {
            if (IsBossModeActive)
            {
                FeedMessage?.Invoke("⚠️ Đang trong trận BOSS, không thể bật Mưa X2 EXP!", Color.yellow);
                return;
            }

            bool wasActive = coinX2ExpRemainingSeconds > 0f;
            coinX2ExpMultiplier = (wasActive || IsExpRainScheduleActive()) ? 3 : 2;
            coinX2ExpRemainingSeconds += CoinX2ExpDurationSeconds;
            nextExpRainAt = Mathf.Min(nextExpRainAt, Time.unscaledTime + ExpRainIntervalSeconds);
            int totalMins = Mathf.RoundToInt(coinX2ExpRemainingSeconds / 60f);
            string multTag = coinX2ExpMultiplier >= 3 ? "X3" : "X2";
            FeedMessage?.Invoke($"⚡ [ADMIN] Bật MƯA {multTag} EXP (còn {totalMins} phút)!", new Color(0.35f, 0.95f, 1f));
            BannerMessage?.Invoke($"⚡ MƯA {multTag} EXP KÍCH HOẠT ({totalMins} PHÚT)!");
        }

        private void ActivateOperatorHoiSk()
        {
            if (isBossRunning && ActiveBossState != null && !ActiveBossState.IsVictoryPhase)
            {
                bossSkRainLevel += 1;
                if (nextBossSkRainTickAt <= 0f)
                    nextBossSkRainTickAt = Time.unscaledTime + BossSkRainTickSeconds;
                FeedMessage?.Invoke($"💚 [ADMIN] Bật MƯA HỒI SK CẤP X{bossSkRainLevel} (+{bossSkRainLevel} SK / 3s suốt trận BOSS)!", new Color(0.45f, 1f, 0.72f));
                BannerMessage?.Invoke($"💚 MƯA HỒI SK CẤP X{bossSkRainLevel} KÍCH HOẠT!");
                return;
            }

            operatorSkRainRemainingSeconds += CoinX2ExpDurationSeconds;
            nextMeteorSkTickAt = Mathf.Min(nextMeteorSkTickAt, Time.unscaledTime + MeteorSkTickSeconds);
            int totalMins = Mathf.RoundToInt(operatorSkRainRemainingSeconds / 60f);
            FeedMessage?.Invoke($"💚 [ADMIN] Bật MƯA HỒI SỨC KHỎE (+1 SK / 3s trong {totalMins} phút)!", new Color(0.55f, 1f, 0.72f));
            BannerMessage?.Invoke($"💚 MƯA HỒI SỨC KHỎE KÍCH HOẠT ({totalMins} PHÚT)!");
        }

        private void ActivateOperatorBoss()
        {
            if (isBossRunning || IsBossModeActive)
            {
                FeedMessage?.Invoke("⚠️ Trận BOSS đang diễn ra rồi!", Color.yellow);
                return;
            }

            if (!HasEligibleBossParticipants())
            {
                FeedMessage?.Invoke("⚠️ Chưa có rồng nào đủ điều kiện tham gia BOSS!", Color.yellow);
                return;
            }

            bossPreWarningAnnounced = false;
            nextBossAt = GetNextHalfHourUnscaledTime();
            EnqueueBossRaid();
            FeedMessage?.Invoke("👹 [ADMIN] Kích hoạt SỰ KIỆN BOSS ngay lập tức!", new Color(1f, 0.45f, 0.25f));
            BannerMessage?.Invoke("👹 BOSS GIÁNG LÂM! CHUẨN BỊ CHIẾN ĐẤU!");
        }

        public void ResetAllGame()
        {
            StopAllCoroutines();
            isArenaRunning = false;
            isEvolutionRunning = false;
            isPkRunning = false;
            isBossRunning = false;
            ActivePkState = null;
            ActiveBossState = null;
            if (activeBossActor != null)
            {
                Destroy(activeBossActor.gameObject);
                activeBossActor = null;
            }
            if (activePkClashObj != null)
            {
                Destroy(activePkClashObj);
                activePkClashObj = null;
            }
            singleFocusSpotlightActive = false;
            cameraController?.SetBossLock(false);
            DragonSfxPlayer.Instance?.StopPkClashLoop();

            arenaQueue.Clear();
            recentEvolutionSpotlightTimestamps.Clear();
            recentHighLevelExceptionTimestamps.Clear();
            massEvolutionBurstCount = 0;
            nextMassEvolutionBannerAt = 0f;
            recentPkTimestamps.Clear();
            lastArenaPkAt = -999f;
            x2ExpCoinProgress = 0;
            coinX2ExpRemainingSeconds = 0f;
            coinX2ExpMultiplier = 2;
            bossSkRainCoinProgress = 0;
            bossSkRainLevel = 0;
            operatorSkRainRemainingSeconds = 0f;
            nextBossSkRainTickAt = 0f;
            expRainAnnounced = false;
            meteorShowerAnnounced = false;
            ClearExpRainDrops();
            ClearMeteorDrops();
            pendingGiftVoices.Clear();
            pendingLevelUpVoices.Clear();
            pendingBossBuffVoices.Clear();
            bossSkRainCoinProgress = 0;
            bossSkRainLevel = 0;
            operatorSkRainRemainingSeconds = 0f;
            nextBossSkRainTickAt = 0f;
            bossDanStackByUser.Clear();
            bossDragonCurHpByUser.Clear();
            bossDragonMaxHpByUser.Clear();
            bossDragonReviveAtByUser.Clear();
            bossDragonStartLevelByUser.Clear();
            welcomedNewUsers.Clear();
            lastTop5Ranks.Clear();
            focusedOrderIds.Clear();
            top5SnapshotReady = true;

            foreach (DragonActor actor in actors.Values)
            {
                if (actor != null)
                    Destroy(actor.gameObject);
            }
            actors.Clear();
            players.Clear();
            order.Clear();

            if (spotlightOverlay != null)
            {
                Color c = spotlightOverlay.color;
                c.a = 0f;
                spotlightOverlay.color = c;
            }

            DragonPersistence.ClearAll();
            FocusedDragonChanged?.Invoke(null);
            FeedMessage?.Invoke("Đã reset toàn bộ game!", Color.yellow);
        }

        public int SpawnDemoDragons(int count, int startIndex)
        {
            int safeCount = Mathf.Clamp(count, 1, 200);
            int idx = Mathf.Max(1, startIndex);
            DragonPlayerData lastCreated = null;

            for (int i = 0; i < safeCount; i++)
            {
                string id = $"demo-{idx}";
                while (players.ContainsKey(id))
                {
                    idx++;
                    id = $"demo-{idx}";
                }

                string nick = DragonCatalog.GetDemoNickname(idx - 1);
                DragonSpecies sp = DragonCatalog.PickRandomSpecies();
                DragonPlayerData created = new()
                {
                    userId = id,
                    uniqueId = $"demo_{idx}",
                    nickname = nick,
                    avatar = string.Empty,
                    speciesId = sp.Id,
                    level = 1,
                    exp = 0,
                    totalExpEarned = 0,
                    sk = DragonCatalog.DefaultSk,
                    freeSwapsUsed = 0,
                    unlockedCap = DragonCatalog.MaxLevel
                };
                players[id] = created;
                SpawnActor(created);
                lastCreated = created;
                idx++;
            }

            RefreshTop5Snapshot();
            DragonPersistence.SaveAll(players.Values);
            if (lastCreated != null)
                FocusedDragonChanged?.Invoke(lastCreated);
            FeedMessage?.Invoke($"Đã thêm {safeCount} rồng demo!", Color.cyan);
            return idx;
        }

        private void SyncDragonBossHpOnStatChange(DragonPlayerData d)
        {
            if (d == null || !isBossRunning) return;
            float newMax = Mathf.Max(1f, DragonCatalog.GetMaxHp(d));
            if (bossDragonMaxHpByUser.TryGetValue(d.userId, out float oldMax) && oldMax > 0f &&
                bossDragonCurHpByUser.TryGetValue(d.userId, out float oldCur))
            {
                float ratio = Mathf.Clamp01(oldCur / oldMax);
                bossDragonCurHpByUser[d.userId] = Mathf.Clamp(ratio * newMax, 0f, newMax);
            }
            else
            {
                bossDragonCurHpByUser[d.userId] = newMax;
            }
            bossDragonMaxHpByUser[d.userId] = newMax;
        }

        private void HandleLike(TikTokEvent ev)
        {
            if (string.IsNullOrWhiteSpace(ev.userId)) return;
            int likeTapCount = Mathf.Max(1, ev.likeCount);
            AddRainProgressPoints(likeTapCount);
            if (!players.TryGetValue(ev.userId, out DragonPlayerData d)) return;

            d.PendingLikes += likeTapCount;
            if (d.PendingLikes < DragonCatalog.LikeRequired) return;
            if (Time.unscaledTime - d.LastLikeRewardAt < DragonCatalog.LikeCooldownSeconds)
            {
                d.PendingLikes = Mathf.Min(d.PendingLikes, DragonCatalog.LikeRequired);
                return;
            }

            d.PendingLikes = 0;
            d.LastLikeRewardAt = Time.unscaledTime;

            int gainSk = DragonCatalog.LikeSkReward;
            int gainExp = DragonCatalog.LikeExpReward;
            d.sk = Mathf.Min(DragonCatalog.MaxSk, d.sk + gainSk);
            SyncDragonBossHpOnStatChange(d);
            DragonCatalog.ApplyExp(d, gainExp, out bool likeLeveledUp, out int likeBtLevel);
            if (likeLeveledUp)
            {
                SyncDragonBossHpOnStatChange(d);
                DragonSfxPlayer.Instance?.PlayLevelUp(0.45f);
            }

            if (likeBtLevel > 0)
            {
                HandleNonGiftBreakthrough(d, likeBtLevel);
            }
            else if (actors.TryGetValue(d.userId, out DragonActor actor) && actor != null)
            {
                actor.RefreshVisuals();
                actor.PlayLikeFeedback(gainSk, gainExp);
            }
            CheckTop5Overtake();
        }

        private void HandleNonGiftBreakthrough(DragonPlayerData d, int btLevel)
        {
            pendingGiftVoices.Remove(d.userId);
            pendingLevelUpVoices.Remove(d.userId);
            string realmName = DragonCatalog.GetRealmName(d.level);
            BannerMessage?.Invoke($"ĐỘT PHÁ CẢNH GIỚI! {d.nickname} đạt Lv.{d.level} ({realmName})!");
            FeedMessage?.Invoke($"{d.nickname} ĐỘT PHÁ thành công -> Lv.{d.level} ({realmName})!", new Color(1f, 0.8f, 0.2f));

            bool evolved = DragonCatalog.IsBreakthroughFocusLevel(btLevel);
            if (evolved)
            {
                EnqueueEvolution(d.userId);
            }
            else if (actors.TryGetValue(d.userId, out DragonActor actor) && actor != null)
            {
                actor.RefreshVisuals();
                actor.PlayGiftBurst();
            }
        }

        private void HandleFollow(TikTokEvent ev)
        {
            if (string.IsNullOrWhiteSpace(ev.userId)) return;
            DragonPlayerData d = EnsureDragon(ev, out bool createdNow);
            if (Time.unscaledTime - d.LastFollowRewardAt < 120f) return;
            d.LastFollowRewardAt = Time.unscaledTime;
            AddRainProgressPoints(10);

            d.sk = Mathf.Min(DragonCatalog.MaxSk, d.sk + 15);
            SyncDragonBossHpOnStatChange(d);
            DragonCatalog.ApplyExp(d, 40, out bool followLeveledUp, out int followBtLevel);
            if (followLeveledUp)
            {
                SyncDragonBossHpOnStatChange(d);
                DragonSfxPlayer.Instance?.PlayLevelUp(0.45f);
            }
            if (followBtLevel > 0)
            {
                HandleNonGiftBreakthrough(d, followBtLevel);
            }
            else if (actors.TryGetValue(d.userId, out DragonActor actor))
            {
                actor.RefreshVisuals();
                actor.PlayGiftBurst();
                actor.ShowFloatingText(createdNow ? "NHẬN RỒNG (Follow)!" : "+15 SK +40 EXP (Follow)", new Color(0.45f, 0.95f, 1f), 2.5f);
            }
            FeedMessage?.Invoke($"{d.nickname} Follow (+15 SK | +40 EXP)", new Color(0.45f, 0.95f, 1f));
            CheckTop5Overtake();
        }

        private void HandleShare(TikTokEvent ev)
        {
            if (string.IsNullOrWhiteSpace(ev.userId)) return;
            DragonPlayerData d = EnsureDragon(ev, out _);
            if (Time.unscaledTime - d.LastShareRewardAt < 60f) return;
            d.LastShareRewardAt = Time.unscaledTime;
            AddRainProgressPoints(15);

            d.sk = Mathf.Min(DragonCatalog.MaxSk, d.sk + 20);
            SyncDragonBossHpOnStatChange(d);
            DragonCatalog.ApplyExp(d, 60, out bool shareLeveledUp, out int shareBtLevel);
            if (shareLeveledUp)
            {
                SyncDragonBossHpOnStatChange(d);
                DragonSfxPlayer.Instance?.PlayLevelUp(0.45f);
            }
            if (shareBtLevel > 0)
            {
                HandleNonGiftBreakthrough(d, shareBtLevel);
            }
            else if (actors.TryGetValue(d.userId, out DragonActor actor))
            {
                actor.RefreshVisuals();
                actor.PlayGiftBurst();
                actor.ShowFloatingText("+20 SK +60 EXP (Share)", new Color(1f, 0.85f, 0.3f), 2.5f);
            }
            FeedMessage?.Invoke($"{d.nickname} Share live (+20 SK | +60 EXP)", new Color(1f, 0.85f, 0.3f));
            CheckTop5Overtake();
        }

        private void HandleMember(TikTokEvent ev)
        {
            if (string.IsNullOrWhiteSpace(ev.userId)) return;
            if (!players.TryGetValue(ev.userId, out DragonPlayerData d))
            {
                if (welcomedNewUsers.Add(ev.userId) && !IsEvolutionBusy && Time.unscaledTime >= nextWelcomeVoiceAt)
                {
                    nextWelcomeVoiceAt = Time.unscaledTime + 10f;
                    string rawName = string.IsNullOrWhiteSpace(ev.nickname) ? ev.uniqueId : ev.nickname;
                    string spokenName = DragonNameFilter.SpeakableName(rawName);
                    string[] welcomeLines =
                    {
                        $"Chào mừng {spokenName} vào Long Tộc! Gõ nhận rồng để rước bé rồng miễn phí nha!",
                        $"Hello {spokenName}! Vào chơi Long Tộc Đại Chiến đi, gõ nhận rồng là có ngay chiến hữu!",
                        $"Ơ kìa {spokenName} mới ghé chơi! Gõ nhận rồng để thử vận may săn rồng song hệ nhé!",
                        $"Hoan hô {spokenName} gia nhập đấu trường rồng! Gõ nhận rồng để bắt đầu cày cấp ngay nào!",
                        $"Chào {spokenName} nhé! Đấu trường đang nóng lắm rồi, gõ nhận rồng tham chiến thôi!",
                        $"Mừng {spokenName} tới thăm Long Tộc! Nhanh tay gõ nhận rồng kẻo lỡ kèo P K nha!"
                    };
                    DragonVoicePlayer.Instance?.SayLow(PickNonRepeatingVoice("welcome_new", welcomeLines));
                }
                return;
            }
            if (!string.IsNullOrWhiteSpace(ev.nickname)) d.nickname = ev.nickname;
            if (!string.IsNullOrWhiteSpace(ev.avatar)) d.avatar = ev.avatar;
            if (actors.TryGetValue(d.userId, out DragonActor actor))
            {
                actor.RefreshVisuals();
                actor.LoadAvatar();
                actor.ShowFloatingText("Đã vào phòng!", new Color(0.7f, 0.95f, 1f), 2.0f);
            }
        }

        public void HandleChat(TikTokEvent ev)
        {
            if (string.IsNullOrWhiteSpace(ev.userId) || string.IsNullOrWhiteSpace(ev.comment)) return;
            lastLiveEventTime = Time.unscaledTime;
            string cleaned = ev.comment.Trim().TrimStart('!').Trim();
            string lower = cleaned.ToLowerInvariant();

            if (lower == "nhanrong")
            {
                CmdClaimDragon(ev);
            }
            else if (lower == "doirong")
            {
                CmdSwapDragon(ev);
            }
            else if (lower == "timrong")
            {
                CmdFindDragon(ev);
            }
            else if (lower == "pk" || lower.StartsWith("pk "))
            {
                // Temporarily disable targeted `pk <name>`; always match random opponent (prioritizing same level)
                CmdPk(ev, string.Empty);
            }
        }

        private void CmdFindDragon(TikTokEvent ev)
        {
            if (!players.TryGetValue(ev.userId, out DragonPlayerData d) ||
                !actors.TryGetValue(d.userId, out DragonActor actor) || actor == null)
            {
                string who = string.IsNullOrWhiteSpace(ev.nickname) ? ev.uniqueId : ev.nickname;
                FeedMessage?.Invoke($"{who}: Bạn chưa có rồng! Gõ nhanrong để nhận rồng.", Color.yellow);
                return;
            }

            if (Time.unscaledTime - d.LastFindDragonAt < 10f) return;
            d.LastFindDragonAt = Time.unscaledTime;

            DragonSpecies sp = DragonCatalog.GetSpecies(d.speciesId);
            actor.ShowFloatingText("ĐÂY RỒI!", sp.AuraColor, 2.5f, belowFeet: true);
            actor.PlayGiftBurst();

            if (!IsEvolutionBusy)
            {
                singleFocusSpotlightActive = true;
                singleFocusSpotlightUntil = Time.unscaledTime + 4.5f;
                SetSpotlight(d.userId);
                FocusDragon(d, actor, Vector3.zero, 4.5f, 4.5f, preserveSpotlight: true);
                FocusedDragonChanged?.Invoke(d);
            }
            FeedMessage?.Invoke($"{d.nickname} tìm rồng: {sp.Name} (Lv.{d.level})", sp.AuraColor);
        }

        private DragonPlayerData EnsureDragon(TikTokEvent ev, out bool createdNow)
        {
            createdNow = false;
            if (players.TryGetValue(ev.userId, out DragonPlayerData existing))
            {
                if (!string.IsNullOrWhiteSpace(ev.nickname)) existing.nickname = ev.nickname;
                if (!string.IsNullOrWhiteSpace(ev.uniqueId)) existing.uniqueId = ev.uniqueId;
                if (!string.IsNullOrWhiteSpace(ev.avatar)) existing.avatar = ev.avatar;
                return existing;
            }

            DragonSpecies species = DragonCatalog.PickRandomSpecies();
            DragonPlayerData created = new()
            {
                userId = ev.userId,
                uniqueId = ev.uniqueId,
                nickname = string.IsNullOrWhiteSpace(ev.nickname) ? ev.uniqueId : ev.nickname,
                avatar = ev.avatar,
                speciesId = species.Id,
                level = 1,
                exp = 0,
                totalExpEarned = 0,
                sk = DragonCatalog.DefaultSk,
                freeSwapsUsed = 0,
                unlockedCap = DragonCatalog.MaxLevel
            };
            players[ev.userId] = created;
            DragonActor actor = SpawnActor(created);
            createdNow = true;
            DragonPersistence.SaveAll(players.Values);
            if (actor != null && !IsEvolutionBusy)
            {
                FocusDragon(created, actor, Vector3.zero, 3f, 4.8f);
                cameraController?.SetRoamTarget(actor.transform.position);
            }
            return created;
        }

        private void CmdClaimDragon(TikTokEvent ev)
        {
            DragonPlayerData d = EnsureDragon(ev, out bool createdNow);
            DragonSpecies sp = DragonCatalog.GetSpecies(d.speciesId);
            string el = DragonCatalog.ElementName(sp.Element);
            FocusedDragonChanged?.Invoke(d);

            if (createdNow)
            {
                FeedMessage?.Invoke($"{d.nickname} nhận rồng [{el}] {sp.Name}!", sp.AuraColor);
                if (actors.TryGetValue(d.userId, out DragonActor actor))
                    actor.ShowFloatingText(sp.IsDualElement ? $"SONG HỆ HIẾM! {sp.Name}" : $"NHẬN {sp.Name}!", sp.AuraColor, sp.IsDualElement ? 3.4f : 2.4f);
                AnnounceIfDualElement(d, sp);
            }
            else
            {
                FeedMessage?.Invoke($"{d.nickname} đã có [{el}] {sp.Name} (Lv.{d.level})", Color.cyan);
                if (!IsEvolutionBusy && actors.TryGetValue(d.userId, out DragonActor actor))
                    FocusDragon(d, actor, Vector3.zero, 2.5f, 4.8f);
            }
        }

        private void CmdSwapDragon(TikTokEvent ev)
        {
            if (!players.TryGetValue(ev.userId, out DragonPlayerData d))
            {
                CmdClaimDragon(ev);
                return;
            }

            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (d.lastFreeSwapDate != today)
            {
                d.lastFreeSwapDate = today;
                d.freeSwapsUsed = 0;
            }

            if (d.freeSwapsUsed < DragonCatalog.MaxFreeSwaps)
            {
                DragonSpecies nextSp = DragonCatalog.PickRandomSpecies(d.speciesId);
                d.speciesId = nextSp.Id;
                d.freeSwapsUsed++;
                if (actors.TryGetValue(d.userId, out DragonActor actor))
                {
                    actor.RefreshVisuals();
                    actor.PlayGiftBurst();
                    if (nextSp.IsDualElement)
                    {
                        TriggerRareSwapCelebration(d, actor, nextSp);
                    }
                    else
                    {
                        actor.ShowFloatingText($"ĐỔI: {nextSp.Name}!", nextSp.AuraColor);
                        if (!IsEvolutionBusy)
                            FocusDragon(d, actor, Vector3.zero, 3f, 4.8f);
                    }
                }
                FocusedDragonChanged?.Invoke(d);
                DragonPersistence.SaveAll(players.Values);
                int left = DragonCatalog.MaxFreeSwaps - d.freeSwapsUsed;
                FeedMessage?.Invoke($"{d.nickname} đổi sang {nextSp.Name} (còn {left} lượt hôm nay)", nextSp.AuraColor);
                AnnounceIfDualElement(d, nextSp, prioritizeNow: true);
            }
            else
            {
                FocusedDragonChanged?.Invoke(d);
                FeedMessage?.Invoke($"{d.nickname}: Đã hết {DragonCatalog.MaxFreeSwaps} lượt đổi rồng hôm nay (mai reset)!", Color.yellow);
                if (actors.TryGetValue(d.userId, out DragonActor actor))
                    actor.ShowFloatingText("Hết lượt đổi hôm nay!", Color.yellow);
            }
        }

        private void AddRainProgressPoints(int points)
        {
            if (points <= 0) return;

            // Do NOT accumulate X2 EXP during Boss mode; instead accumulate Boss Hồi SK rain (1000Đ per stack)
            if (!IsBossModeActive)
            {
                x2ExpCoinProgress += points;
                if (x2ExpCoinProgress >= X2ExpCoinTarget)
                {
                    int triggers = x2ExpCoinProgress / X2ExpCoinTarget;
                    x2ExpCoinProgress %= X2ExpCoinTarget;
                    bool wasActive = coinX2ExpRemainingSeconds > 0f;
                    coinX2ExpMultiplier = (wasActive || triggers >= 2 || IsExpRainScheduleActive()) ? 3 : 2;
                    coinX2ExpRemainingSeconds += triggers * CoinX2ExpDurationSeconds;
                    nextExpRainAt = Mathf.Min(nextExpRainAt, Time.unscaledTime + ExpRainIntervalSeconds);
                    int totalMins = Mathf.RoundToInt(coinX2ExpRemainingSeconds / 60f);
                    string multTag = coinX2ExpMultiplier >= 3 ? "X3" : "X2";
                    FeedMessage?.Invoke($"⚡ ĐỦ {X2ExpCoinTarget} ĐIỂM! Bật MƯA {multTag} EXP (cộng dồn còn {totalMins} phút)!", new Color(0.35f, 0.95f, 1f));
                    BannerMessage?.Invoke($"⚡ MƯA {multTag} EXP KÍCH HOẠT ({totalMins} PHÚT)!");
                }
            }
            else if (isBossRunning && ActiveBossState != null && !ActiveBossState.IsVictoryPhase)
            {
                bossSkRainCoinProgress += points;
                if (bossSkRainCoinProgress >= BossSkRainCoinTarget)
                {
                    int triggers = bossSkRainCoinProgress / BossSkRainCoinTarget;
                    bossSkRainCoinProgress %= BossSkRainCoinTarget;
                    bossSkRainLevel += triggers;
                    if (nextBossSkRainTickAt <= 0f)
                        nextBossSkRainTickAt = Time.unscaledTime + BossSkRainTickSeconds;
                    FeedMessage?.Invoke($"💚 ĐỦ {BossSkRainCoinTarget:N0} ĐIỂM! MƯA HỒI SK CẤP X{bossSkRainLevel} (+{bossSkRainLevel} SK / 3s suốt trận BOSS)!", new Color(0.45f, 1f, 0.72f));
                    BannerMessage?.Invoke($"💚 MƯA HỒI SK X{bossSkRainLevel} (+{bossSkRainLevel} SK / 3s)!");
                }
            }
        }

        public void HandleGift(TikTokEvent ev)
        {
            if (string.IsNullOrWhiteSpace(ev.userId)) return;
            lastLiveEventTime = Time.unscaledTime;
            lastGiftTime = Time.unscaledTime;
            DragonPlayerData d = EnsureDragon(ev, out _);
            int diamonds = Mathf.Max(1, ev.diamondCount * Mathf.Max(1, ev.repeatCount));
            AddRainProgressPoints(diamonds);

            DragonCatalog.GetGiftRewards(diamonds, out int addedExp, out int addedSk, out int addedDan);
            d.sk = Mathf.Min(DragonCatalog.MaxSk, d.sk + addedSk);

            // Preserve HP ratio on SK/Level change BEFORE applying Long Tuc Dan heal
            SyncDragonBossHpOnStatChange(d);
            DragonCatalog.ApplyExp(d, addedExp, out bool leveledUp, out int btLevel);
            if (leveledUp)
                SyncDragonBossHpOnStatChange(d);

            // During active Boss combat: also convert into Long Tuc Dan (+1% DMG/dan max 400, heal 1% MaxHP/dan).
            if (isBossRunning && ActiveBossState != null && !ActiveBossState.IsVictoryPhase)
            {
                int curDan = bossDanStackByUser.TryGetValue(d.userId, out int cDan) ? cDan : 0;
                int newDan = Mathf.Min(DragonCatalog.MaxDanStack, curDan + addedDan);
                bossDanStackByUser[d.userId] = newDan;

                float effMaxHp = Mathf.Max(1f, DragonCatalog.GetMaxHp(d));
                float healAmount = effMaxHp * Mathf.Min(1f, addedDan * 0.01f);
                float curHp = bossDragonCurHpByUser.TryGetValue(d.userId, out float ch) ? ch : effMaxHp;
                float nextHp = Mathf.Min(effMaxHp, curHp + healAmount);
                bossDragonMaxHpByUser[d.userId] = effMaxHp;
                bossDragonCurHpByUser[d.userId] = nextHp;

                bool revivedEarly = false;
                if (bossDragonReviveAtByUser.ContainsKey(d.userId) && nextHp >= effMaxHp * 0.25f && d.sk >= 20)
                {
                    bossDragonReviveAtByUser.Remove(d.userId);
                    revivedEarly = true;
                }

                if (diamonds >= 50)
                    DragonSfxPlayer.Instance?.PlayVipGift(0.42f);
                else if (leveledUp)
                    DragonSfxPlayer.Instance?.PlayLevelUp(0.45f);

                DragonSpecies bSp = DragonCatalog.GetSpecies(d.speciesId);
                string reviveTag = revivedEarly ? " | HỒI SINH!" : "";
                FeedMessage?.Invoke(
                    $"{d.nickname} +{addedExp:N0} EXP | +{addedSk} SK | +{addedDan} Long Tức Đan (Stack {newDan}/400{reviveTag})",
                    new Color(1f, 0.82f, 0.25f));
                if (diamonds >= 50)
                    BannerMessage?.Invoke($"LONG TỨC ĐAN! {d.nickname} đạt +{newDan}% ST Boss (+{addedExp:N0} EXP | SK {d.sk})");

                if (actors.TryGetValue(d.userId, out DragonActor bActor) && bActor != null)
                {
                    bActor.RefreshVisuals();
                    bActor.PlayGiftBurst();
                    bActor.SetBossDragonHpHud(true, nextHp / effMaxHp, bossDragonReviveAtByUser.ContainsKey(d.userId), newDan);
                    bActor.ShowFloatingText($"+{addedDan} ĐAN (+{newDan}% ST)  +{addedExp:N0} EXP  +{addedSk} SK", new Color(1f, 0.86f, 0.25f), 2.5f);
                }

                QueueBossBuffVoice(d.userId, d.nickname, bSp.Name, addedDan, newDan);
                DragonPersistence.SaveAll(players.Values);
                CheckTop5Overtake();
                return;
            }

            bool didBreakthrough = btLevel > 0;
            if (didBreakthrough)
            {
                pendingGiftVoices.Remove(d.userId);
                pendingLevelUpVoices.Remove(d.userId);
                string realmName = DragonCatalog.GetRealmName(d.level);
                BannerMessage?.Invoke($"ĐỘT PHÁ CẢNH GIỚI! {d.nickname} đạt Lv.{d.level} ({realmName})!");
                FeedMessage?.Invoke($"{d.nickname} ĐỘT PHÁ thành công -> Lv.{d.level} ({realmName})!", new Color(1f, 0.8f, 0.2f));
            }

            string systemGiftName = DragonCatalog.GetSystemGiftName(diamonds);

            if (diamonds >= 100)
            {
                DragonSfxPlayer.Instance?.PlayVipGift(0.48f);
                if (!didBreakthrough)
                {
                    DragonSpecies vipSp = DragonCatalog.GetSpecies(d.speciesId);
                    pendingLevelUpVoices.Remove(d.userId);
                    QueueVipGiftVoice(d.userId, d.nickname, vipSp.Name, systemGiftName, diamonds);
                }
            }
            else if (!didBreakthrough)
            {
                if (Time.unscaledTime >= nextNormalGiftVoiceAt &&
                    Time.unscaledTime - d.LastLikeRewardAt >= 20f &&
                    UnityEngine.Random.value < 0.35f)
                {
                    nextNormalGiftVoiceAt = Time.unscaledTime + 18f;
                    d.LastLikeRewardAt = Time.unscaledTime;
                    DragonSpecies normalSp = DragonCatalog.GetSpecies(d.speciesId);
                    string spokenNormalOwner = DragonNameFilter.SpeakableName(d.nickname);
                    string[] normalLines =
                    {
                        $"Cảm ơn {spokenNormalOwner} đã tặng {normalSp.Name} {systemGiftName}, có thực mới vực được đạo!",
                        $"{spokenNormalOwner} vừa tiếp tế {systemGiftName} cho {normalSp.Name}, đỡ đói rồi nha!",
                        $"Nhờ {systemGiftName} của {spokenNormalOwner} mà {normalSp.Name} lại có sức bay tiếp!",
                        $"{normalSp.Name} vừa nhận {systemGiftName} từ {spokenNormalOwner}, ngon hết nước chấm!"
                    };
                    DragonVoicePlayer.Instance?.SayLow(PickNonRepeatingVoice("normal_gift", normalLines));
                }
            }

            if (leveledUp)
            {
                if (!didBreakthrough && diamonds < 100)
                    DragonSfxPlayer.Instance?.PlayLevelUp(0.45f);
                string realmName = DragonCatalog.GetRealmName(d.level);
                FeedMessage?.Invoke($"{d.nickname} lên Lv.{d.level} ({realmName})!", Color.green);
                if (!didBreakthrough && d.level >= 10 && !pendingGiftVoices.ContainsKey(d.userId))
                {
                    DragonSpecies lvSp = DragonCatalog.GetSpecies(d.speciesId);
                    QueueLevelUpVoice(d.userId, d.nickname, lvSp.Name, d.level);
                }
            }

            bool evolved = didBreakthrough && DragonCatalog.IsBreakthroughFocusLevel(btLevel);

            if (actors.TryGetValue(d.userId, out DragonActor actor))
            {
                if (evolved)
                {
                    EnqueueEvolution(d.userId);
                }
                else
                {
                    actor.RefreshVisuals();
                    actor.PlayGiftBurst();
                    actor.ShowFloatingText($"+{addedSk} SK  +{addedExp:N0} EXP", new Color(0.4f, 1f, 0.7f));
                    if (!IsEvolutionBusy && diamonds >= 50 && Time.unscaledTime >= nextGiftFocusAt)
                    {
                        nextGiftFocusAt = Time.unscaledTime + 12f;
                        FocusDragon(d, actor, Vector3.zero, 4.0f, 4.8f);
                    }
                }
            }

            if (diamonds >= 50)
                BannerMessage?.Invoke($"{d.nickname} tặng {systemGiftName} (+{addedExp:N0} EXP | +{addedSk} SK | SK: {d.sk})");

            if (!IsEvolutionBusy)
                FocusedDragonChanged?.Invoke(d);
            DragonPersistence.SaveAll(players.Values);
            CheckTop5Overtake();
        }

        private void TriggerRareSwapCelebration(DragonPlayerData d, DragonActor actor, DragonSpecies sp)
        {
            if (d == null || actor == null || sp == null) return;

            actor.ShowFloatingText($"Chúc Mừng Nhận {sp.Name}!", new Color(1f, 0.88f, 0.22f), 5.0f, belowFeet: true, blink: true);
            DragonSfxPlayer.Instance?.PlayVipGift(0.55f);
            PkBattleVfx.Instance?.VictoryBurst(actor.VisualCenter, sp.AuraColor);

            if (!IsEvolutionBusy)
            {
                const float focusDuration = 5.0f;
                singleFocusSpotlightActive = true;
                singleFocusSpotlightUntil = Time.unscaledTime + focusDuration;
                SetSpotlight(d.userId);
                SetFocusedOrder(focusDuration, d.userId);
                FocusDragon(d, actor, new Vector3(0f, 0.35f, 0f), focusDuration, 4.6f);
                FocusedDragonChanged?.Invoke(d);
            }
        }

        private void AnnounceIfDualElement(DragonPlayerData d, DragonSpecies sp, bool prioritizeNow = false)
        {
            if (d == null || sp == null || !sp.IsDualElement) return;
            string els = DragonCatalog.FormatElements(sp);
            BannerMessage?.Invoke($"RỒNG HIẾM SONG HỆ! {DragonNameFilter.MaskBanned(d.nickname)} triệu hồi {sp.Name} [{els}]!");
            string voiceLine = $"Xin chúc mừng {DragonNameFilter.SpeakableName(d.nickname)} nhân phẩm cực đỉnh! Đã nhận được rồng hiếm song hệ {sp.Name}, mang sức mạnh {els}!";
            if (prioritizeNow && !IsEvolutionBusy)
                DragonVoicePlayer.Instance?.InterruptAndSay(voiceLine);
            else
                DragonVoicePlayer.Instance?.Say(voiceLine, true);
        }

        private const int MaxQueuedEvolutionSpotlights = 3;
        private const int MaxEvolutionSpotlightsPerMinute = 3;
        private const int MaxHighLevelExceptionSpotlightsPerMinute = 3;
        private const int HighLevelEvolutionThreshold = 20;
        private readonly Queue<float> recentEvolutionSpotlightTimestamps = new();
        private readonly Queue<float> recentHighLevelExceptionTimestamps = new();
        private float nextMassEvolutionBannerAt;
        private int massEvolutionBurstCount;

        private void PruneEvolutionQuotaTimestamps()
        {
            float cutoff = Time.unscaledTime - 60f;
            while (recentEvolutionSpotlightTimestamps.Count > 0 && recentEvolutionSpotlightTimestamps.Peek() < cutoff)
                recentEvolutionSpotlightTimestamps.Dequeue();
            while (recentHighLevelExceptionTimestamps.Count > 0 && recentHighLevelExceptionTimestamps.Peek() < cutoff)
                recentHighLevelExceptionTimestamps.Dequeue();
        }

        private int GetPlayerLevelOrDefault(string userId)
        {
            return !string.IsNullOrEmpty(userId) && players.TryGetValue(userId, out DragonPlayerData p) && p != null
                ? p.level
                : 1;
        }

        private void PlayLocalEvolutionBurst(DragonActor actor, int level)
        {
            if (actor != null)
            {
                actor.PlayEvolutionVfx();
                actor.ShowFloatingText($"✨ Đột phá Lv.{level}!", new Color(1f, 0.88f, 0.28f));
            }
            massEvolutionBurstCount++;
            if (Time.unscaledTime >= nextMassEvolutionBannerAt)
            {
                int batchCount = massEvolutionBurstCount;
                massEvolutionBurstCount = 0;
                nextMassEvolutionBannerAt = Time.unscaledTime + 6f;
                BannerMessage?.Invoke($"🌟 ĐỒNG LOẠT ĐỘT PHÁ! +{batchCount} chiến rồng vừa thăng cấp sức mạnh!");
                DragonVoicePlayer.Instance?.Say("Quá cháy! Hàng loạt chiến rồng vừa đồng loạt đột phá cảnh giới!", false);
            }
        }

        private void EnqueueEvolution(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return;

            if (actors.TryGetValue(userId, out DragonActor localActor) && localActor != null)
                localActor.RefreshVisuals();

            int level = GetPlayerLevelOrDefault(userId);

            // During 30s Boss pre-warning or active Boss mode, play local VFX only without camera focus
            if (IsBossPreWarningActive || isBossRunning || IsBossModeActive)
            {
                if (localActor != null)
                {
                    localActor.PlayEvolutionVfx();
                    localActor.ShowFloatingText($"✨ Đột phá Lv.{level}!", new Color(1f, 0.88f, 0.28f));
                }
                return;
            }

            PruneEvolutionQuotaTimestamps();
            bool normalQuotaOk = recentEvolutionSpotlightTimestamps.Count < MaxEvolutionSpotlightsPerMinute;
            bool highLevelExceptionOk =
                level > HighLevelEvolutionThreshold &&
                recentHighLevelExceptionTimestamps.Count < MaxHighLevelExceptionSpotlightsPerMinute;

            if (!normalQuotaOk && !highLevelExceptionOk)
            {
                PlayLocalEvolutionBurst(localActor, level);
                return;
            }

            int queuedEvoCount = 0;
            ArenaTask lowestEvoTask = null;
            int lowestEvoLevel = int.MaxValue;
            foreach (ArenaTask t in arenaQueue)
            {
                if (t.EvolutionUserId == userId) return;
                if (!string.IsNullOrEmpty(t.EvolutionUserId))
                {
                    queuedEvoCount++;
                    int queuedLevel = GetPlayerLevelOrDefault(t.EvolutionUserId);
                    if (queuedLevel < lowestEvoLevel)
                    {
                        lowestEvoLevel = queuedLevel;
                        lowestEvoTask = t;
                    }
                }
            }

            // If queue already has 3 evolutions, only replace a lower-level one with this higher-level one
            if (queuedEvoCount >= MaxQueuedEvolutionSpotlights)
            {
                if (lowestEvoTask != null && level > lowestEvoLevel)
                {
                    string displacedUserId = lowestEvoTask.EvolutionUserId;
                    lowestEvoTask.EvolutionUserId = userId;
                    if (actors.TryGetValue(displacedUserId, out DragonActor displacedActor) && displacedActor != null)
                        PlayLocalEvolutionBurst(displacedActor, lowestEvoLevel);
                }
                else
                {
                    PlayLocalEvolutionBurst(localActor, level);
                }
                return;
            }

            arenaQueue.Enqueue(new ArenaTask { EvolutionUserId = userId });
            if (!isArenaRunning)
                StartCoroutine(ProcessArenaQueue());
        }

        private ArenaTask DequeuePrioritizedArenaTask()
        {
            ArenaTask first = arenaQueue.Dequeue();
            if (string.IsNullOrEmpty(first.EvolutionUserId) || arenaQueue.Count == 0)
                return first;

            // Prioritize highest-level evolution among queued evolutions
            List<ArenaTask> remaining = new(arenaQueue);
            ArenaTask bestEvo = first;
            int bestLevel = GetPlayerLevelOrDefault(first.EvolutionUserId);
            int bestIndex = -1;

            for (int i = 0; i < remaining.Count; i++)
            {
                ArenaTask candidate = remaining[i];
                if (string.IsNullOrEmpty(candidate.EvolutionUserId)) continue;
                int candLevel = GetPlayerLevelOrDefault(candidate.EvolutionUserId);
                if (candLevel > bestLevel)
                {
                    bestLevel = candLevel;
                    bestEvo = candidate;
                    bestIndex = i;
                }
            }

            if (bestIndex >= 0)
            {
                remaining[bestIndex] = first;
                arenaQueue.Clear();
                for (int i = 0; i < remaining.Count; i++)
                    arenaQueue.Enqueue(remaining[i]);
            }

            return bestEvo;
        }

        private float nextElementChampionShowcaseAt = 25f;
        private string lastElementChampionUserId;

        private bool TryShowcaseElementChampion()
        {
            nextElementChampionShowcaseAt = Time.unscaledTime + UnityEngine.Random.Range(28f, 40f);

            // Use the exact same TOP 1 Element Emperor logic as RefreshElementEmperors (must be > Lv.10).
            Dictionary<string, DragonElement> emperorBadges = GetElementEmperorBadges();
            List<(DragonPlayerData dragon, DragonElement badgeEl)> champions = new();
            foreach (KeyValuePair<string, DragonElement> kv in emperorBadges)
            {
                if (!players.TryGetValue(kv.Key, out DragonPlayerData d) || d == null || d.level <= 10) continue;
                if (!actors.TryGetValue(d.userId, out DragonActor a) || a == null) continue;
                champions.Add((d, kv.Value));
            }
            if (champions.Count == 0) return false;

            List<(DragonPlayerData dragon, DragonElement badgeEl)> pool = champions;
            if (champions.Count > 1 && !string.IsNullOrEmpty(lastElementChampionUserId))
            {
                List<(DragonPlayerData dragon, DragonElement badgeEl)> filtered = champions.Where(c => c.dragon.userId != lastElementChampionUserId).ToList();
                if (filtered.Count > 0) pool = filtered;
            }

            (DragonPlayerData chosen, DragonElement playedEl) = pool[UnityEngine.Random.Range(0, pool.Count)];
            if (!actors.TryGetValue(chosen.userId, out DragonActor chosenActor) || chosenActor == null) return false;

            lastElementChampionUserId = chosen.userId;
            FocusDragon(chosen, chosenActor, new Vector3(0f, 0.45f, 0f), 6.8f, 5.2f);
            FocusedDragonChanged?.Invoke(chosen);

            DragonSpecies sp = DragonCatalog.GetSpecies(chosen.speciesId);
            StartCoroutine(PlayShowcaseSkillAfterCameraPan(chosenActor, playedEl));
            string spokenOwner = DragonNameFilter.SpeakableName(chosen.nickname);
            string[] lines = playedEl switch
            {
                DragonElement.Loi => new[]
                {
                    $"{spokenOwner} cùng {sp.Name} rảnh rỗi sinh nông nổi, bắn vài tia sét chơi!",
                    $"Đứng xa {spokenOwner} với {sp.Name} ra nha, coi chừng sét đánh đen thui bây giờ!",
                    $"Trùm hệ Lôi {spokenOwner} cùng {sp.Name} đang rò điện, lại gần coi chừng giật dựng tóc gáy giờ!"
                },
                DragonElement.Hoa => new[]
                {
                    $"Né lẹ {spokenOwner} với {sp.Name} ra, lửa bùng cỡ này coi chừng cháy xém cánh bây giờ!",
                    $"{spokenOwner} cho {sp.Name} phun lửa ầm ầm, đứng gần coi chừng thành rồng nướng nha!",
                    $"Trùm hệ Hỏa {spokenOwner} cùng {sp.Name} đang nóng trong người, coi chừng cháy cánh hết cả đám giờ!"
                },
                DragonElement.Phong => new[]
                {
                    $"{spokenOwner} cùng {sp.Name} quạt lốc xoáy vù vù, đứng gần coi chừng bị cuốn bay khỏi bản đồ giờ!",
                    $"Bám chắc vô nha! {sp.Name} của {spokenOwner} vỗ cánh cái coi chừng gió thổi trẹo cánh bây giờ!",
                    $"Trùm hệ Phong {spokenOwner} nổi bão rồi, lạng quạng lại gần coi chừng xoay chóng mặt luôn giờ!"
                },
                DragonElement.Thuy => new[]
                {
                    $"{spokenOwner} với {sp.Name} xả băng tung tóe, đứng gần coi chừng lạnh cóng hết bây giờ!",
                    $"Mặc áo ấm gấp! {sp.Name} của {spokenOwner} bắn thương băng coi chừng trúng gió cảm lạnh nha!",
                    $"Trùm hệ Thủy {spokenOwner} bật máy lạnh hết cỡ, lại gần coi chừng đóng băng cứng ngắc giờ!"
                },
                DragonElement.Dia => new[]
                {
                    $"{spokenOwner} cùng {sp.Name} gọi thiên thạch rơi ầm ầm, né lẹ coi chừng u đầu mẻ trán bây giờ!",
                    $"Đội nón bảo hiểm vô nha! {sp.Name} của {spokenOwner} thả đá bự vầy coi chừng đè bẹp dí giờ!",
                    $"Trùm hệ Địa {spokenOwner} đang ném thiên thạch dạo, đứng dưới coi chừng sập ổ bây giờ!"
                },
                DragonElement.Quang => new[]
                {
                    $"{spokenOwner} với {sp.Name} bật đèn pha thánh quang gắt quá, nhìn lâu coi chừng chói lóa mắt bây giờ!",
                    $"Đeo kính râm lẹ! {sp.Name} của {spokenOwner} chiếu sáng rực trời, coi chừng chói mắt bay đâm vô núi giờ!",
                    $"Trùm hệ Quang {spokenOwner} giáng cột sáng chói chang, đứng gần coi chừng đen da rám nắng nha!"
                },
                _ => new[]
                {
                    $"Tránh xa {spokenOwner} với {sp.Name} ra, hố đen mở rồi coi chừng bị hút vô bây giờ!",
                    $"{spokenOwner} cùng {sp.Name} tung xoáy hắc ám, lơ ngơ lại gần coi chừng bị hút mất tiêu giờ!",
                    $"Trùm hệ Ám {spokenOwner} đang mở cổng bóng tối, đứng sát coi chừng bị kéo vô hư không nha!"
                }
            };
            DragonVoicePlayer.Instance?.InterruptAndSay(PickNonRepeatingVoice($"showcase_{playedEl}", lines));
            return true;
        }

        private static System.Collections.IEnumerator PlayShowcaseSkillAfterCameraPan(DragonActor actor, DragonElement element)
        {
            // Wait for camera pan to reach the dragon, then play 3 waves of ambient elemental skill + SFX.
            yield return new WaitForSeconds(0.42f);
            if (actor == null) yield break;
            DragonSfxPlayer.Instance?.PlayElementSkill(element, 0.24f);
            actor.PlayAmbientElementSkill(element);

            yield return new WaitForSeconds(1.25f);
            if (actor == null) yield break;
            DragonSfxPlayer.Instance?.PlayElementSkill(element, 0.18f);

            yield return new WaitForSeconds(1.25f);
            if (actor == null) yield break;
            DragonSfxPlayer.Instance?.PlayElementSkill(element, 0.18f);
        }

        private void FocusDragon(DragonPlayerData d, DragonActor actor, Vector3 offset, float duration, float orthoSize = 4.8f, bool preserveSpotlight = false)
        {
            if (actor == null) return;
            if (IsBossPreWarningActive && !isBossRunning) return;
            if (!preserveSpotlight && singleFocusSpotlightActive && !isEvolutionRunning && !isPkRunning && !isBossRunning)
            {
                singleFocusSpotlightActive = false;
                ClearSpotlight();
            }
            cameraController?.FocusOn(actor.transform, offset, duration, orthoSize);
            if (d != null)
            {
                SetFocusedOrder(duration, d.userId);
                int tier = DragonCatalog.GetTierForLevel(d.level);
                DragonSfxPlayer.Instance?.PlayDragonMove(d.speciesId, tier, 0.36f);
            }
        }

        private void SetFocusedOrder(float duration, params string[] userIds)
        {
            ClearFocusedOrder();
            if (userIds != null)
            {
                for (int i = 0; i < userIds.Length; i++)
                {
                    string id = userIds[i];
                    if (string.IsNullOrEmpty(id)) continue;
                    focusedOrderIds.Add(id);
                    if (actors.TryGetValue(id, out DragonActor actor) && actor != null)
                        actor.SetFocusedOrder(true);
                }
            }
            focusedOrderUntil = Time.unscaledTime + duration;
        }

        private void ClearFocusedOrder()
        {
            foreach (string id in focusedOrderIds)
            {
                if (actors.TryGetValue(id, out DragonActor actor) && actor != null)
                    actor.SetFocusedOrder(false);
            }
            focusedOrderIds.Clear();
        }

        private void SetSpotlight(params string[] focusedIds)
        {
            HashSet<string> set = new(focusedIds);
            foreach (KeyValuePair<string, DragonActor> pair in actors)
            {
                if (pair.Value != null)
                    pair.Value.SetDimmed(!set.Contains(pair.Key));
            }
        }

        private void ClearSpotlight()
        {
            foreach (DragonActor actor in actors.Values)
            {
                if (actor != null) actor.SetDimmed(false);
            }
            ClearFocusedOrder();
        }

        private System.Collections.IEnumerator ProcessArenaQueue()
        {
            isArenaRunning = true;
            while (arenaQueue.Count > 0)
            {
                ArenaTask task = DequeuePrioritizedArenaTask();
                if (!string.IsNullOrEmpty(task.EvolutionUserId))
                {
                    if (!actors.TryGetValue(task.EvolutionUserId, out DragonActor actor) || actor == null) continue;
                    int evoLevel = GetPlayerLevelOrDefault(task.EvolutionUserId);
                    if (IsBossPreWarningActive)
                    {
                        actor.RefreshVisuals();
                        actor.PlayEvolutionVfx();
                        actor.ShowFloatingText($"✨ Đột phá Lv.{evoLevel}!", new Color(1f, 0.88f, 0.28f));
                        continue;
                    }

                    PruneEvolutionQuotaTimestamps();
                    bool normalQuotaOk = recentEvolutionSpotlightTimestamps.Count < MaxEvolutionSpotlightsPerMinute;
                    bool highLevelExceptionOk =
                        evoLevel > HighLevelEvolutionThreshold &&
                        recentHighLevelExceptionTimestamps.Count < MaxHighLevelExceptionSpotlightsPerMinute;

                    if (!normalQuotaOk && !highLevelExceptionOk)
                    {
                        actor.RefreshVisuals();
                        PlayLocalEvolutionBurst(actor, evoLevel);
                        continue;
                    }

                    if (normalQuotaOk)
                        recentEvolutionSpotlightTimestamps.Enqueue(Time.unscaledTime);
                    else
                        recentHighLevelExceptionTimestamps.Enqueue(Time.unscaledTime);

                    isEvolutionRunning = true;
                    float focusDuration = arenaQueue.Count >= 1 ? 2.6f : 4.5f;
                    float waitDuration = arenaQueue.Count >= 1 ? 2.4f : 4.3f;
                    if (players.TryGetValue(task.EvolutionUserId, out DragonPlayerData d))
                    {
                        FocusedDragonChanged?.Invoke(d);
                        DragonSpecies sp = DragonCatalog.GetSpecies(d.speciesId);
                        DragonVoicePlayer.Instance?.InterruptAndSay(
                            $"Chúc mừng người chơi {DragonNameFilter.SpeakableName(d.nickname)}, {sp.Name} đã đột phá cấp {d.level}!");
                    }

                    SetSpotlight(task.EvolutionUserId);
                    FocusDragon(null, actor, new Vector3(0f, 1.15f, 0f), focusDuration, 4.5f);
                    SetFocusedOrder(focusDuration, task.EvolutionUserId);
                    actor.PlayEvolutionVfx();
                    yield return new WaitForSeconds(waitDuration);
                    isEvolutionRunning = false;
                }
                else if (task.PkRequest != null)
                {
                    if (IsBossPreWarningActive) continue;
                    PkMatchRequest req = task.PkRequest;
                    if (req.ActorA == null || req.ActorD == null) continue;
                    isPkRunning = true;
                    FocusedDragonChanged?.Invoke(req.Attacker);
                    yield return StartCoroutine(PkArenaRoutine(
                        req.Attacker, req.Defender, req.ActorA, req.ActorD,
                        req.AttackerWon, req.ExpGained,
                        req.EndHpPctA, req.EndHpPctD,
                        req.MultA, req.MultD,
                        req.Hits));
                    isPkRunning = false;
                }
                else if (task.IsBossRaid)
                {
                    isBossRunning = true;
                    yield return StartCoroutine(BossRaidRoutine());
                    isBossRunning = false;
                }
            }
            ClearSpotlight();
            isArenaRunning = false;
        }

        private void CmdPk(TikTokEvent ev, string targetQuery)
        {
            if (isBossRunning || IsBossModeActive)
            {
                FeedMessage?.Invoke($"{ev.nickname}: Đang trong chế độ BOSS, tạm khóa PK!", Color.yellow);
                return;
            }
            if (IsBossPreWarningActive)
            {
                FeedMessage?.Invoke($"⏳ Còn dưới 30s nữa BOSS giáng lâm, tạm khóa PK để chuẩn bị!", Color.yellow);
                return;
            }

            if (!players.TryGetValue(ev.userId, out DragonPlayerData attacker))
            {
                FeedMessage?.Invoke($"{ev.nickname}: Hãy gõ nhanrong trước khi PK!", Color.yellow);
                return;
            }

            if (attacker.sk < 30)
            {
                FeedMessage?.Invoke($"{attacker.nickname}: SK dưới 30 ({attacker.sk}/30), không thể PK! Hãy thả tim hoặc tặng quà hồi SK!", Color.red);
                return;
            }

            float sinceLast = Time.unscaledTime - attacker.LastPkTime;
            if (sinceLast < DragonCatalog.PkCooldownSeconds)
            {
                int wait = Mathf.CeilToInt(DragonCatalog.PkCooldownSeconds - sinceLast);
                FeedMessage?.Invoke($"{attacker.nickname}: PK hồi chiêu ({wait}s nữa)!", Color.yellow);
                return;
            }

            if (IsPkRateLimited())
            {
                FeedMessage?.Invoke($"Đấu trường PK đã đủ {MaxPkMatchesPerMinute}/{MaxPkMatchesPerMinute} lượt trong 1 phút, vui lòng chờ!", Color.yellow);
                return;
            }

            DragonPlayerData defender = FindOpponent(attacker, targetQuery);
            if (defender == null)
            {
                string msg = string.IsNullOrWhiteSpace(targetQuery)
                    ? $"{attacker.nickname}: Chưa có đối thủ hợp lệ (SK >= 20) để PK!"
                    : $"{attacker.nickname}: Không tìm thấy đối thủ '{targetQuery}'!";
                FeedMessage?.Invoke(msg, Color.yellow);
                return;
            }

            if (defender.sk < 20)
            {
                FeedMessage?.Invoke($"{attacker.nickname}: Không thể khiêu chiến {defender.nickname} vì SK dưới 20 ({defender.sk})!", Color.yellow);
                return;
            }

            ExecutePk(attacker, defender);
        }

        public void TriggerDemoPk()
        {
            if (isBossRunning || IsBossModeActive)
            {
                FeedMessage?.Invoke("Đang trong chế độ BOSS, không thể bật PK!", Color.yellow);
                return;
            }
            if (players.Count < 2) return;
            DragonPlayerData a = GetRandomDragon();
            DragonPlayerData b = GetRandomOpponent(a);
            if (a != null && b != null)
            {
                a.LastPkTime = -999f;
                if (a.sk < 10) a.sk = 50;
                ExecutePk(a, b);
            }
        }

        public void SwitchBossModeImmediate()
        {
            if (IsBossModeActive)
            {
                AbortActiveArenaState();
                nextBossAt = GetNextHalfHourUnscaledTime();
                FeedMessage?.Invoke("Đã tắt Chế độ Boss, quay về bản đồ thường.", Color.cyan);
                return;
            }

            AbortActiveArenaState();
            if (players.Count == 0)
            {
                SpawnDemoDragons(8, 1);
            }
            else if (!HasEligibleBossParticipants())
            {
                foreach (DragonPlayerData d in players.Values)
                {
                    if (d != null && DragonCatalog.GetSkState(d.sk) == SkState.Exhausted)
                    {
                        d.sk = 80;
                        if (actors.TryGetValue(d.userId, out DragonActor a) && a != null)
                            a.RefreshVisuals();
                    }
                }
            }

            bossPreWarningAnnounced = false;
            nextBossAt = GetNextHalfHourUnscaledTime();
            arenaQueue.Enqueue(new ArenaTask { IsBossRaid = true });
            StartCoroutine(ProcessArenaQueue());
        }

        private void AbortActiveArenaState()
        {
            StopAllCoroutines();
            DragonSfxPlayer.Instance?.StopPkClashLoop();
            arenaQueue.Clear();
            isArenaRunning = false;
            isEvolutionRunning = false;
            isPkRunning = false;
            isBossRunning = false;
            bossPreWarningAnnounced = false;
            singleFocusSpotlightActive = false;
            ActivePkState = null;
            ActiveBossState = null;
            bossSkRainCoinProgress = 0;
            bossSkRainLevel = 0;
            operatorSkRainRemainingSeconds = 0f;
            nextBossSkRainTickAt = 0f;
            bossDanStackByUser.Clear();
            bossDragonCurHpByUser.Clear();
            bossDragonMaxHpByUser.Clear();
            bossDragonReviveAtByUser.Clear();
            bossDragonStartLevelByUser.Clear();
            pendingBossBuffVoices.Clear();

            if (activeBossActor != null)
            {
                Destroy(activeBossActor.gameObject);
                activeBossActor = null;
            }
            if (activePkClashObj != null)
            {
                Destroy(activePkClashObj);
                activePkClashObj = null;
            }
            foreach (DragonActor actor in actors.Values)
            {
                if (actor != null)
                {
                    actor.SetBossCompactMode(false);
                    actor.SetActorVisible(true);
                    actor.EndPkArena();
                }
            }
            ClearSpotlight();
        }

        private bool HasEligibleBossParticipants()
        {
            foreach (DragonPlayerData d in players.Values)
            {
                if (d != null &&
                    DragonCatalog.GetSkState(d.sk) >= SkState.Normal &&
                    actors.TryGetValue(d.userId, out DragonActor a) && a != null)
                {
                    return true;
                }
            }
            return false;
        }

        private void EnqueueBossRaid()
        {
            foreach (ArenaTask t in arenaQueue)
                if (t.IsBossRaid) return;
            arenaQueue.Enqueue(new ArenaTask { IsBossRaid = true });
            if (!isArenaRunning)
                StartCoroutine(ProcessArenaQueue());
        }

        private System.Collections.IEnumerator BossRaidRoutine()
        {
            const float BossMaxBattleSeconds = 300f;
            List<DragonPlayerData> participants = GetEligibleBossParticipants();
            if (participants.Count == 0) yield break;

            bossPreWarningAnnounced = false;
            bossSkRainCoinProgress = 0;
            bossSkRainLevel = 0;
            operatorSkRainRemainingSeconds = 0f;
            nextBossSkRainTickAt = 0f;
            bossDanStackByUser.Clear();
            bossDragonCurHpByUser.Clear();
            bossDragonMaxHpByUser.Clear();
            bossDragonReviveAtByUser.Clear();
            bossDragonStartLevelByUser.Clear();
            pendingBossBuffVoices.Clear();

            int bossPick = (bossSpawnIndex++) % BossSpeciesPool.Length;
            string bossSpeciesId = BossSpeciesPool[bossPick];
            string bossTitle = BossTitles[bossPick];
            DragonSpecies bossSp = DragonCatalog.GetSpecies(bossSpeciesId);

            // V2.6 Section 4.2 & 4.3: BossMaxHP = MAX(100000, SUM(BaseATK / DragonCD) * 240); BossATK = MEDIAN(BaseMaxHP) * 0.03
            double teamDps = 0.0;
            int maxLv = 20;
            List<int> baseHps = new(participants.Count);
            for (int i = 0; i < participants.Count; i++)
            {
                DragonPlayerData pd = participants[i];
                float cd = DragonCatalog.GetBossSkillCooldown(pd.level);
                teamDps += DragonCatalog.GetBaseAtk(pd) / (double)cd;
                int baseMaxHp = DragonCatalog.GetBaseMaxHp(pd);
                baseHps.Add(baseMaxHp);
                bossDragonStartLevelByUser[pd.userId] = pd.level;

                float effMaxHp = Mathf.Max(1f, DragonCatalog.GetMaxHp(pd));
                bossDragonMaxHpByUser[pd.userId] = effMaxHp;
                bossDragonCurHpByUser[pd.userId] = effMaxHp;
                if (pd.level > maxLv) maxLv = pd.level;
            }
            long bossMaxHp = System.Math.Max(100000L, (long)System.Math.Round(teamDps * 240.0));
            long bossHp = bossMaxHp;

            baseHps.Sort();
            double medianDragonHp = baseHps.Count == 0
                ? 10000.0
                : (baseHps.Count % 2 == 1
                    ? baseHps[baseHps.Count / 2]
                    : (baseHps[baseHps.Count / 2 - 1] + baseHps[baseHps.Count / 2]) * 0.5);
            double bossBaseAtk = medianDragonHp * 0.03;

            Vector3 bossCenter = mapBuilder != null
                ? new Vector3(mapBuilder.WorldBounds.center.x, mapBuilder.WorldBounds.center.y + 0.6f, 0f)
                : new Vector3(0f, 0.6f, 0f);
            Rect bounds = mapBuilder != null ? mapBuilder.WorldBounds : new Rect(-30f, -20f, 60f, 40f);

            GameObject bossGo = new("WorldBossDragon");
            bossGo.transform.SetParent(transform, false);
            activeBossActor = bossGo.AddComponent<DragonActor>();
            DragonPlayerData bossData = new()
            {
                userId = "__world_boss__",
                uniqueId = "boss",
                nickname = bossTitle.ToUpperInvariant(),
                speciesId = bossSpeciesId,
                level = Mathf.Min(DragonCatalog.MaxLevel, maxLv + 10),
                sk = DragonCatalog.DefaultSk,
                unlockedCap = DragonCatalog.MaxLevel
            };
            Vector3 bossActorPos = bossCenter + new Vector3(0f, -1.8f, 0f);
            activeBossActor.Initialize(bossData, bossActorPos, bounds);
            activeBossActor.ConfigureAsWorldBoss(bossActorPos, 8.2f);
            activeBossActor.UpdateBossHudHp(bossHp, bossMaxHp);

            ActiveBossState = new BossUiState
            {
                BossName = bossTitle,
                BossElement = bossSp.Element,
                CurrentHp = bossHp,
                MaxHp = bossMaxHp,
                IsVictoryPhase = false
            };

            PkBattleVfx vfx = PkBattleVfx.Instance;
            vfx.PlayIntro(bossCenter + new Vector3(0f, 0.8f, 0f));
            DragonSfxPlayer.Instance?.PlayRoar(0.6f);

            BannerMessage?.Invoke($"BOSS XUẤT HIỆN: {bossTitle.ToUpperInvariant()} (HP {bossMaxHp:N0})!");
            FeedMessage?.Invoke($"BOSS {bossTitle} đã xuất hiện! Quà tặng lúc này hóa thành Long Tức Đan (+1% ST & Hồi 1% HP/viên)!", new Color(1f, 0.45f, 0.25f));
            string[] bossAppearVoices =
            {
                $"Boss {bossTitle} đã xuất hiện! Anh em cùng nhau bao vây xả chiêu khô máu nào!",
                $"Boss {bossTitle} đã xuất hiện giữa bản đồ, cùng nhau dồn sát thương săn thưởng lớn thôi!",
                $"Lộ diện rồi! Boss {bossTitle} đã xuất hiện, cùng nhau hội đồng giật ngôi Top 1 nào!"
            };
            DragonVoicePlayer.Instance?.InterruptAndSay(PickNonRepeatingVoice("boss_spawn", bossAppearVoices));

            Dictionary<string, long> damageByUser = new();
            Dictionary<string, float> nextCastByUser = new();
            HashSet<string> onFieldIds = new();
            HashSet<string> requireMin20Sk = new();
            for (int i = 0; i < participants.Count; i++)
            {
                DragonPlayerData pd = participants[i];
                onFieldIds.Add(pd.userId);
                float cd = DragonCatalog.GetBossSkillCooldown(pd.level);
                nextCastByUser[pd.userId] = UnityEngine.Random.Range(0.4f, cd);
            }
            List<PendingBossImpact> pendingHits = new(24);
            string killerUserId = null;
            bool announcedHp50 = false;
            bool announcedHp20 = false;
            bool announcedHp5 = false;
            int completedRageStages = 0;
            int pendingUltCount = 0;
            float nextUltAllowedAt = 0f;

            // Boss 3-skill state machine (no overlapping skill animations)
            int pendingBossSkillType = 0; // 0=none, 1=Long Trao, 2=Long Vi, 3=Long No
            float pendingBossSkillImpactAt = 0f;
            float bossSkillBusyUntil = 1.5f;
            float nextClawAt = 6.0f;
            float nextTailAt = 20.0f;
            string pendingClawTargetUid = null;
            float pendingTailAngleRad = 0f;

            float elapsed = 0f;
            float nextFormationRefreshAt = 0f;
            const int BossMaxFullVisible = 20;
            const int BossTopDamageKeep = 5;
            const float BossRandomBatchInterval = 20f;
            float nextRandomBatchAt = 0f;
            HashSet<string> randomBatchIds = new();
            HashSet<string> fullVisibleIds = new();
            float nextRegenAt = 10f;
            float nextAllTiredRemindAt = 15f;
            float nextSpotlightCastAt = 6.5f;
            float nextTopDmgFocusAt = 24f;
            float nextIdleBuffCalloutAt = 14f;
            int bossRallyDragonCursor = 0;
            string pendingSpotlightCasterUid = null;
            string lastSpotlightCasterUid = null;
            string lastTopDmgFocusUid = null;
            float wideViewResumeAt = 0f;
            float lastBgSkillVfxAt = -2f;
            float lastPopupAt = -1f;
            float lastSkillSfxAt = -1f;
            float lastHitSfxAt = -1f;

            cameraController?.SetBossLock(true, bossCenter, 13.8f);
            cameraController?.FocusOn(bossCenter, 7.5f, 13.8f);

            while (bossHp > 0 && elapsed < BossMaxBattleSeconds && activeBossActor != null)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                elapsed += dt;
                bossElapsedClock = elapsed;

                // Natural HP regeneration every 10s based on SK tier (Section 4.9)
                if (elapsed >= nextRegenAt)
                {
                    nextRegenAt += 10f;
                    foreach (string uid in onFieldIds)
                    {
                        if (!players.TryGetValue(uid, out DragonPlayerData pd) || pd == null) continue;
                        if (pd.sk <= 0 || bossDragonReviveAtByUser.ContainsKey(uid)) continue;
                        float effMax = Mathf.Max(1f, DragonCatalog.GetMaxHp(pd));
                        bossDragonMaxHpByUser[uid] = effMax;
                        float curHp = bossDragonCurHpByUser.TryGetValue(uid, out float ch) ? ch : effMax;
                        if (curHp <= 0f) continue;
                        float regenPct = DragonCatalog.GetBossNaturalRegenPct(pd.sk);
                        if (regenPct > 0f)
                            bossDragonCurHpByUser[uid] = Mathf.Min(effMax, curHp + effMax * regenPct);
                    }
                }

                if (elapsed >= nextFormationRefreshAt)
                {
                    nextFormationRefreshAt = elapsed + 0.5f;
                    participants = GetEligibleBossParticipants(requireMin20Sk);

                    // Hide any dragon whose SK dropped below 20 (including 0)
                    foreach (string uid in onFieldIds.ToList())
                    {
                        if (!players.TryGetValue(uid, out DragonPlayerData pd) || pd == null || pd.sk < 20)
                        {
                            onFieldIds.Remove(uid);
                            if (actors.TryGetValue(uid, out DragonActor pa) && pa != null)
                            {
                                pa.UpdateBossSkillCooldownHud(false);
                                RemoveDragonFromBossField(pa, bossCenter);
                            }
                        }
                    }

                    RefreshBossFullVisibleSet(
                        participants,
                        damageByUser,
                        elapsed,
                        ref nextRandomBatchAt,
                        randomBatchIds,
                        fullVisibleIds,
                        BossMaxFullVisible,
                        BossTopDamageKeep,
                        BossRandomBatchInterval);

                    string focusedTempUid = elapsed < wideViewResumeAt ? lastSpotlightCasterUid : null;

                    for (int i = 0; i < participants.Count; i++)
                    {
                        DragonPlayerData pd = participants[i];
                        string uid = pd.userId;
                        onFieldIds.Add(uid);
                        if (!bossDragonStartLevelByUser.ContainsKey(uid))
                            bossDragonStartLevelByUser[uid] = pd.level;

                        float effMax = Mathf.Max(1f, DragonCatalog.GetMaxHp(pd));
                        if (!bossDragonMaxHpByUser.ContainsKey(uid))
                        {
                            bossDragonMaxHpByUser[uid] = effMax;
                            bossDragonCurHpByUser[uid] = effMax;
                        }
                        else
                        {
                            SyncDragonBossHpOnStatChange(pd);
                        }

                        // Natural 10s respawn when HP == 0 -> revives at 50% MaxHP if SK >= 20
                        if (bossDragonReviveAtByUser.TryGetValue(uid, out float reviveAt) && elapsed >= reviveAt)
                        {
                            if (pd.sk >= 20)
                            {
                                bossDragonReviveAtByUser.Remove(uid);
                                requireMin20Sk.Remove(uid);
                                bossDragonCurHpByUser[uid] = effMax * 0.5f;
                            }
                        }

                        if (pd.sk >= 20 && !bossDragonReviveAtByUser.ContainsKey(uid))
                            requireMin20Sk.Remove(uid);

                        if (actors.TryGetValue(uid, out DragonActor pa) && pa != null)
                        {
                            bool wounded = bossDragonReviveAtByUser.ContainsKey(uid);
                            float curHp = bossDragonCurHpByUser.TryGetValue(uid, out float ch) ? ch : effMax;
                            int danStack = bossDanStackByUser.TryGetValue(uid, out int ds) ? ds : 0;
                            bool showFull = fullVisibleIds.Contains(uid) || uid == focusedTempUid;
                            pa.SetActorVisible(true);
                            pa.SetBossCompactMode(!showFull);
                            pa.SetDimmed(wounded);
                            pa.SetBossLookTarget(bossCenter);
                            KeepScatteredAroundBoss(pa, bossCenter, i);
                            pa.SetBossDragonHpHud(true, curHp / effMax, wounded, danStack);
                        }
                    }

                    // Ensure any dragon with SK < 20 stays hidden during Boss mode
                    foreach (KeyValuePair<string, DragonActor> pair in actors)
                    {
                        if (pair.Value == null || onFieldIds.Contains(pair.Key)) continue;
                        if (players.TryGetValue(pair.Key, out DragonPlayerData pd) && pd != null && pd.sk < 20)
                        {
                            pair.Value.UpdateBossSkillCooldownHud(false);
                            pair.Value.SetActorVisible(false);
                        }
                    }

                    // Keep wide overview camera on Boss whenever not temporarily spotlighting a casting dragon
                    if (elapsed >= wideViewResumeAt)
                        cameraController?.FocusOn(bossCenter, 3.5f, 13.8f);

                    int activeFighters = 0;
                    for (int i = 0; i < participants.Count; i++)
                    {
                        DragonPlayerData pd = participants[i];
                        if (pd.sk > 0 && (!requireMin20Sk.Contains(pd.userId) || pd.sk >= 20) && !bossDragonReviveAtByUser.ContainsKey(pd.userId))
                            activeFighters++;
                    }
                    if (activeFighters == 0 && elapsed >= nextAllTiredRemindAt)
                    {
                        nextAllTiredRemindAt = elapsed + 18f;
                        FeedMessage?.Invoke("Tất cả rồng đang trọng thương/kiệt sức! Thả tim / tặng quà hồi SK & HP để quay lại!", Color.yellow);
                    }
                }

                // Current Boss Phase (Section 4.6)
                double hpRatioNow = bossMaxHp > 0 ? (double)bossHp / bossMaxHp : 0.0;
                int bossPhase = hpRatioNow > 0.50 ? 1 : (hpRatioNow > 0.20 ? 2 : 3);
                float phaseAtkMult = bossPhase == 1 ? 1.0f : (bossPhase == 2 ? 1.1f : 1.2f);
                float clawCd = bossPhase == 1 ? 6.0f : (bossPhase == 2 ? 5.5f : 5.0f);
                float tailCd = bossPhase == 1 ? 20.0f : (bossPhase == 2 ? 18.0f : 16.0f);

                // Boss 3-skill execution & non-overlapping animation queue (Section 4.4, 4.5, 4.7, 4.13)
                if (pendingBossSkillType != 0 && elapsed >= pendingBossSkillImpactAt)
                {
                    int execType = pendingBossSkillType;
                    pendingBossSkillType = 0;

                    if (execType == 3)
                    {
                        // Long No (Ultimate): map-wide -20 SK, 0 HP dmg
                        nextUltAllowedAt = elapsed + 3.0f;
                        TriggerBossRageUlt(bossTitle, bossSp, bossCenter, vfx, onFieldIds, requireMin20Sk, false,
                            ref wideViewResumeAt, ref nextSpotlightCastAt, ref nextFormationRefreshAt, elapsed);
                    }
                    else if (execType == 2)
                    {
                        // Long Vi (Tail Sweep 180 deg): Damage = MIN(BossATK * PhaseMult * 1.5, TargetMaxHP * 0.12)
                        DragonSfxPlayer.Instance?.PlayElementSkill(bossSp.Element, 0.26f);
                        activeBossActor.PlayGiftBurst();
                        Vector3 sweepDir = new(Mathf.Cos(pendingTailAngleRad), Mathf.Sin(pendingTailAngleRad), 0f);
                        vfx.Explosion(bossCenter + sweepDir * 3.5f, bossSp.AuraColor, Color.white, 2.2f);

                        for (int i = 0; i < participants.Count; i++)
                        {
                            DragonPlayerData td = participants[i];
                            if (td == null || td.sk <= 0 || bossDragonReviveAtByUser.ContainsKey(td.userId)) continue;
                            if (!actors.TryGetValue(td.userId, out DragonActor ta) || ta == null) continue;
                            Vector2 toTarget = (ta.transform.position - bossCenter);
                            if (toTarget.sqrMagnitude > 0.001f && Vector2.Dot(toTarget.normalized, new Vector2(sweepDir.x, sweepDir.y)) < 0f)
                                continue; // Outside 180 deg semicircle

                            float effMax = Mathf.Max(1f, DragonCatalog.GetMaxHp(td));
                            double rawDmg = bossBaseAtk * phaseAtkMult * 1.5;
                            float dmg = (float)System.Math.Min(rawDmg, effMax * 0.12);
                            ApplyDamageToBossParticipant(td, ta, dmg, bossCenter, bossSp.AuraColor, elapsed, requireMin20Sk, "Long Vĩ");
                        }
                    }
                    else if (execType == 1 && !string.IsNullOrEmpty(pendingClawTargetUid))
                    {
                        // Long Trao (Claw): Damage = MIN(BossATK * PhaseMult, TargetMaxHP * 0.08)
                        if (players.TryGetValue(pendingClawTargetUid, out DragonPlayerData td) && td != null &&
                            !bossDragonReviveAtByUser.ContainsKey(td.userId) &&
                            actors.TryGetValue(td.userId, out DragonActor ta) && ta != null)
                        {
                            DragonSfxPlayer.Instance?.PlayPkPunchRandom(0.24f);
                            activeBossActor.BossTurnToward(ta.transform.position);
                            vfx.HitImpact(ta.VisualCenter, bossSp.AuraColor, 1.3f);

                            float effMax = Mathf.Max(1f, DragonCatalog.GetMaxHp(td));
                            double rawDmg = bossBaseAtk * phaseAtkMult;
                            float dmg = (float)System.Math.Min(rawDmg, effMax * 0.08);
                            ApplyDamageToBossParticipant(td, ta, dmg, bossCenter, bossSp.AuraColor, elapsed, requireMin20Sk, "Long Trảo");
                        }
                    }
                }
                else if (pendingBossSkillType == 0 && elapsed >= bossSkillBusyUntil)
                {
                    if (pendingUltCount > 0 && elapsed >= nextUltAllowedAt)
                    {
                        pendingUltCount--;
                        pendingBossSkillType = 3;
                        pendingBossSkillImpactAt = elapsed + 2.0f;
                        bossSkillBusyUntil = elapsed + 2.9f;
                        activeBossActor.PlayBossAction("roar", 2.4f);
                        DragonSfxPlayer.Instance?.PlayRoar(0.45f);
                    }
                    else if (elapsed >= nextTailAt)
                    {
                        nextTailAt = elapsed + tailCd;
                        pendingBossSkillType = 2;
                        pendingTailAngleRad = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                        pendingBossSkillImpactAt = elapsed + 1.5f;
                        bossSkillBusyUntil = elapsed + 2.1f;
                        activeBossActor.PlayBossAction("tail", 1.9f);
                    }
                    else if (elapsed >= nextClawAt)
                    {
                        nextClawAt = elapsed + clawCd;
                        DragonPlayerData clawTarget = SelectBossAggroTarget(damageByUser, participants, requireMin20Sk);
                        if (clawTarget != null && actors.TryGetValue(clawTarget.userId, out DragonActor clawActor) && clawActor != null)
                        {
                            pendingClawTargetUid = clawTarget.userId;
                            pendingBossSkillType = 1;
                            pendingBossSkillImpactAt = elapsed + 0.5f;
                            bossSkillBusyUntil = elapsed + 1.1f;
                            activeBossActor.BossTurnToward(clawActor.transform.position);
                            activeBossActor.PlayBossAction("claw", 1.0f);
                        }
                    }
                }

                // Periodically focus on a Top 1-3 Boss Damage dragon + hype voice
                if (elapsed >= nextTopDmgFocusAt && pendingSpotlightCasterUid == null && ActiveBossState != null && ActiveBossState.TopDamagers.Count > 0)
                {
                    nextTopDmgFocusAt = elapsed + UnityEngine.Random.Range(28f, 40f);
                    if (TrySpotlightTopBossDamager(bossCenter, elapsed, nextCastByUser, out float holdSec, out string topCasterUid, ref lastTopDmgFocusUid))
                    {
                        pendingSpotlightCasterUid = topCasterUid;
                        lastSpotlightCasterUid = topCasterUid;
                        wideViewResumeAt = elapsed + holdSec + 0.2f;
                        nextSpotlightCastAt = Mathf.Max(nextSpotlightCastAt, elapsed + holdSec + 4f);
                        if (actors.TryGetValue(topCasterUid, out DragonActor topFocusAct) && topFocusAct != null)
                            topFocusAct.SetBossCompactMode(false);
                    }
                }

                if (pendingSpotlightCasterUid != null &&
                    (!onFieldIds.Contains(pendingSpotlightCasterUid) ||
                     bossDragonReviveAtByUser.ContainsKey(pendingSpotlightCasterUid) ||
                     !actors.TryGetValue(pendingSpotlightCasterUid, out DragonActor pendingAct) ||
                     pendingAct == null ||
                     (ActiveBossState != null && ActiveBossState.IsRageFlashing)))
                {
                    pendingSpotlightCasterUid = null;
                }

                if (pendingSpotlightCasterUid == null && elapsed >= nextSpotlightCastAt && elapsed >= wideViewResumeAt)
                {
                    DragonPlayerData picked = PickDragonAboutToCast(participants, nextCastByUser, elapsed, lastSpotlightCasterUid, out float remToCast);
                    if (picked != null && !bossDragonReviveAtByUser.ContainsKey(picked.userId) && picked.sk > 0 &&
                        actors.TryGetValue(picked.userId, out DragonActor pickedActor) && pickedActor != null)
                    {
                        pendingSpotlightCasterUid = picked.userId;
                        lastSpotlightCasterUid = picked.userId;
                        float holdDur = remToCast + 2.15f;
                        wideViewResumeAt = elapsed + holdDur + 0.15f;
                        nextSpotlightCastAt = elapsed + holdDur + UnityEngine.Random.Range(7.5f, 12.0f);

                        pickedActor.SetBossCompactMode(false);
                        pickedActor.FaceWorldPoint(bossCenter);
                        activeBossActor.BossTurnToward(pickedActor.transform.position);
                        singleFocusSpotlightActive = true;
                        singleFocusSpotlightUntil = Time.unscaledTime + holdDur;
                        SetSpotlight(picked.userId);
                        activeBossActor.SetFocusedOrder(false);
                        FocusDragon(picked, pickedActor, new Vector3(0f, 0.35f, 0f), holdDur, 5.6f);
                        FocusedDragonChanged?.Invoke(picked);
                    }
                }

                if (elapsed >= nextIdleBuffCalloutAt &&
                    pendingBossBuffVoices.Count == 0 &&
                    pendingGiftVoices.Count == 0 &&
                    DragonVoicePlayer.Instance != null &&
                    !DragonVoicePlayer.Instance.IsBusy &&
                    DragonVoicePlayer.Instance.IdleSeconds >= 11.5f)
                {
                    nextIdleBuffCalloutAt = elapsed + UnityEngine.Random.Range(16f, 23f);
                    PlayBossIdleBuffCallout(bossTitle, participants, ref bossRallyDragonCursor);
                }

                int count = participants.Count;
                for (int i = 0; i < count; i++)
                {
                    DragonPlayerData p = participants[i];
                    if (!actors.TryGetValue(p.userId, out DragonActor striker) || striker == null) continue;

                    bool canAttack = p.sk > 0 &&
                                     (!requireMin20Sk.Contains(p.userId) || p.sk >= 20) &&
                                     !bossDragonReviveAtByUser.ContainsKey(p.userId);
                    if (!canAttack)
                    {
                        striker.UpdateBossSkillCooldownHud(false);
                        continue;
                    }

                    float skillCd = DragonCatalog.GetBossSkillCooldown(p.level);
                    if (!nextCastByUser.TryGetValue(p.userId, out float castAt))
                    {
                        castAt = elapsed + UnityEngine.Random.Range(0.5f, skillCd);
                        nextCastByUser[p.userId] = castAt;
                    }

                    float rem = Mathf.Max(0f, castAt - elapsed);
                    striker.UpdateBossSkillCooldownHud(true, rem, skillCd);
                    if (elapsed < castAt) continue;

                    nextCastByUser[p.userId] = elapsed + skillCd;
                    striker.UpdateBossSkillCooldownHud(true, skillCd, skillCd);

                    DragonSpecies pSp = DragonCatalog.GetSpecies(p.speciesId);
                    DragonElement moveEl = pSp.SecondaryElement.HasValue && UnityEngine.Random.value < 0.35f
                        ? pSp.SecondaryElement.Value
                        : pSp.Element;
                    float mult = DragonCatalog.GetBattleElementMultiplier(pSp, bossSp);
                    bool isAdv = mult > 1.01f;
                    int danStack = bossDanStackByUser.TryGetValue(p.userId, out int ds) ? ds : 0;
                    float danMult = 1f + danStack * 0.01f;
                    int dmg = Mathf.Max(1, Mathf.RoundToInt(DragonCatalog.GetEffectiveAtk(p) * mult * danMult * UnityEngine.Random.Range(0.92f, 1.08f)));

                    striker.FaceWorldPoint(bossCenter);

                    bool doSpotlightFocus = p.userId == pendingSpotlightCasterUid;
                    bool doBgVfx = !doSpotlightFocus && (elapsed - lastBgSkillVfxAt >= 0.08f);

                    if (doSpotlightFocus)
                    {
                        pendingSpotlightCasterUid = null;
                        activeBossActor.BossTurnToward(striker.transform.position);
                        striker.PlayGiftBurst();
                        float impactDelay = vfx.CastElementSkill(moveEl, striker, activeBossActor, true);
                        DragonSfxPlayer.Instance?.PlayElementSkill(moveEl, 0.24f);
                        lastSkillSfxAt = Time.unscaledTime;

                        pendingHits.Add(new PendingBossImpact
                        {
                            At = elapsed + impactDelay,
                            UserId = p.userId,
                            AttackerPos = striker.transform.position,
                            Element = moveEl,
                            Damage = dmg,
                            IsAdvantage = isAdv,
                            ShowVfxImpact = true
                        });
                    }
                    else if (doBgVfx)
                    {
                        lastBgSkillVfxAt = elapsed;
                        striker.PlayGiftBurst();
                        float impactDelay = vfx.CastElementSkill(moveEl, striker, activeBossActor, false);
                        if (Time.unscaledTime - lastSkillSfxAt >= 0.65f)
                        {
                            lastSkillSfxAt = Time.unscaledTime;
                            DragonSfxPlayer.Instance?.PlayElementSkill(moveEl, 0.16f);
                        }
                        pendingHits.Add(new PendingBossImpact
                        {
                            At = elapsed + impactDelay,
                            UserId = p.userId,
                            AttackerPos = striker.transform.position,
                            Element = moveEl,
                            Damage = dmg,
                            IsAdvantage = isAdv,
                            ShowVfxImpact = true
                        });
                    }
                    else
                    {
                        pendingHits.Add(new PendingBossImpact
                        {
                            At = elapsed + 0.15f,
                            UserId = p.userId,
                            AttackerPos = striker.transform.position,
                            Element = moveEl,
                            Damage = dmg,
                            IsAdvantage = isAdv,
                            ShowVfxImpact = false
                        });
                    }
                }

                for (int i = 0; i < pendingHits.Count;)
                {
                    PendingBossImpact hit = pendingHits[i];
                    if (elapsed < hit.At)
                    {
                        i++;
                        continue;
                    }
                    pendingHits.RemoveAt(i);
                    if (bossHp <= 0 || activeBossActor == null) continue;

                    long prevHp = bossHp;
                    long actualDmg = System.Math.Min(prevHp, (long)hit.Damage);
                    bossHp = prevHp - actualDmg;
                    if (prevHp > 0 && bossHp == 0)
                    {
                        killerUserId = hit.UserId;
                        pendingUltCount = 0;
                        pendingBossSkillType = 0;
                    }
                    damageByUser[hit.UserId] = (damageByUser.TryGetValue(hit.UserId, out long prev) ? prev : 0L) + actualDmg;

                    if (hit.ShowVfxImpact || elapsed - lastPopupAt >= 0.45f)
                    {
                        lastPopupAt = elapsed;
                        DragonActor.GetElementVfxColors(hit.Element, out Color prim, out _);
                        activeBossActor.PlayPkHitReact(hit.AttackerPos, hit.IsAdvantage ? 0.35f : 0.18f, Color.Lerp(prim, Color.white, 0.55f));
                        Vector3 hitPt = activeBossActor.GetRandomHitPoint();
                        activeBossActor.SpawnPkDamagePopup((int)System.Math.Min(int.MaxValue, actualDmg), hit.IsAdvantage, hitPt);
                        if (!hit.ShowVfxImpact)
                            vfx.HitImpact(hitPt, prim, 0.85f);
                        if (Time.unscaledTime - lastHitSfxAt >= 0.55f)
                        {
                            lastHitSfxAt = Time.unscaledTime;
                            DragonSfxPlayer.Instance?.PlayPkPunchRandom(0.16f);
                        }
                    }

                    ActiveBossState.CurrentHp = bossHp;
                    RefreshBossDamageBoard(damageByUser);

                    if (bossHp > 0 && bossMaxHp > 0)
                    {
                        double hpPctNow = bossHp * 100.0 / bossMaxHp;
                        if (!announcedHp5 && hpPctNow <= 5.0)
                        {
                            announcedHp5 = announcedHp20 = announcedHp50 = true;
                            AnnounceBossHpMilestone(5, bossTitle, bossCenter, bossSp.AuraColor, vfx);
                        }
                        else if (!announcedHp20 && hpPctNow <= 20.0)
                        {
                            announcedHp20 = announcedHp50 = true;
                            AnnounceBossHpMilestone(20, bossTitle, bossCenter, bossSp.AuraColor, vfx);
                        }
                        else if (!announcedHp50 && hpPctNow <= 50.0)
                        {
                            announcedHp50 = true;
                            AnnounceBossHpMilestone(50, bossTitle, bossCenter, bossSp.AuraColor, vfx);
                        }

                        // Every 10% Boss HP lost (90%..10%) queues Long No Ultimate (never at 0% HP)
                        double lostTenPctUnits = (bossMaxHp - bossHp) * 10.0 / bossMaxHp;
                        int stageNow = Mathf.Min(9, (int)System.Math.Floor(lostTenPctUnits + 0.0001));
                        if (stageNow > completedRageStages)
                        {
                            pendingUltCount += stageNow - completedRageStages;
                            completedRageStages = stageNow;
                        }

                        ActiveBossState.RagePct = Mathf.Clamp01((float)(lostTenPctUnits - completedRageStages));
                    }
                    else
                    {
                        ActiveBossState.RagePct = 0f;
                    }

                    activeBossActor.UpdateBossHudHp(bossHp, bossMaxHp, ActiveBossState.RagePct, ActiveBossState.IsRageFlashing);
                }

                if (activeBossActor != null && ActiveBossState != null && pendingHits.Count == 0)
                    activeBossActor.UpdateBossHudHp(bossHp, bossMaxHp, ActiveBossState.RagePct, ActiveBossState.IsRageFlashing);

                yield return null;
            }

            DragonSfxPlayer.Instance?.StopPkClashLoop();
            RefreshBossDamageBoard(damageByUser);

            foreach (DragonActor actor in actors.Values)
            {
                if (actor != null)
                {
                    actor.SetDimmed(false);
                    actor.UpdateBossSkillCooldownHud(false);
                }
            }

            bool bossDefeated = bossHp <= 0 && ActiveBossState != null;
            if (bossDefeated)
            {
                const float honorDuration = 30f;
                ActiveBossState.CurrentHp = 0;
                ActiveBossState.IsVictoryPhase = true;
                ActiveBossState.HonorSpotlightActive = true;
                ActiveBossState.ActiveHonorSlot = 1;
                ActiveBossState.VictoryTimeLeft = honorDuration;

                DragonActor.GetElementVfxColors(bossSp.Element, out Color bPrim, out Color bSec);
                if (activeBossActor != null)
                {
                    vfx.KnockOut(activeBossActor.VisualCenter, bPrim, bSec);
                    vfx.VictoryBurst(bossCenter + new Vector3(0f, 0.5f, 0f), bossSp.AuraColor);
                    Destroy(activeBossActor.gameObject);
                    activeBossActor = null;
                }
                StartCoroutine(PlayExtraBossFireworks(vfx, bossCenter, bossSp.AuraColor));

                AwardBossRaidRewardsAndStageHeroes(damageByUser, bossMaxHp, killerUserId, bossTitle, bossCenter, bossKilled: true,
                    out DragonPlayerData top1Player, out DragonPlayerData killerPlayer,
                    out DragonActor top1HeroActor, out DragonActor killerHeroActor,
                    out bool twoDistinctHeroes, out string voice1, out string voice2,
                    out string top1HonorFloatText, out string killerHonorFloatText);

                float honorLeft = honorDuration;
                float nextFireworkAt = 3.6f;

                if (top1HeroActor != null)
                {
                    ActiveBossState.ActiveHonorSlot = 1;
                    FocusSingleHonoredHero(bossCenter, top1Player, top1HeroActor, twoDistinctHeroes ? -2.6f : 0f, true, 16f);
                    if (!string.IsNullOrEmpty(top1HonorFloatText))
                        top1HeroActor.ShowFloatingText(top1HonorFloatText, Color.yellow, 6.0f);
                    vfx.VictoryBurst(top1HeroActor.transform.position + new Vector3(0f, 0.4f, 0f), new Color(1f, 0.86f, 0.25f));
                    DragonVoicePlayer.Instance?.InterruptAndSay(voice1);

                    float slotElapsed = 0f;
                    while (honorLeft > 0f && ActiveBossState != null)
                    {
                        float hDt = Mathf.Min(Time.deltaTime, 0.05f);
                        honorLeft = Mathf.Max(0f, honorLeft - hDt);
                        slotElapsed += hDt;
                        ActiveBossState.VictoryTimeLeft = honorLeft;

                        if (honorDuration - honorLeft >= nextFireworkAt)
                        {
                            nextFireworkAt += 4.2f;
                            vfx.VictoryBurst(top1HeroActor.transform.position + new Vector3(UnityEngine.Random.Range(-1.4f, 1.4f), UnityEngine.Random.Range(0.2f, 1.1f), 0f), bossSp.AuraColor);
                        }

                        bool voiceDone = DragonVoicePlayer.Instance == null || (!DragonVoicePlayer.Instance.IsBusy && slotElapsed >= 1.2f);
                        if ((voiceDone && slotElapsed >= 3.0f) || slotElapsed >= 13.5f)
                            break;
                        yield return null;
                    }

                    if (twoDistinctHeroes && killerHeroActor != null && honorLeft > 0f && ActiveBossState != null)
                    {
                        ActiveBossState.ActiveHonorSlot = 2;
                        FocusSingleHonoredHero(bossCenter, killerPlayer, killerHeroActor, 2.6f, false, 16f);
                        if (!string.IsNullOrEmpty(killerHonorFloatText))
                            killerHeroActor.ShowFloatingText(killerHonorFloatText, new Color(0.45f, 0.95f, 1f), 6.0f);
                        vfx.VictoryBurst(killerHeroActor.transform.position + new Vector3(0f, 0.4f, 0f), new Color(0.35f, 0.95f, 1f));
                        DragonVoicePlayer.Instance?.InterruptAndSay(voice2);

                        slotElapsed = 0f;
                        while (honorLeft > 0f && ActiveBossState != null)
                        {
                            float hDt = Mathf.Min(Time.deltaTime, 0.05f);
                            honorLeft = Mathf.Max(0f, honorLeft - hDt);
                            slotElapsed += hDt;
                            ActiveBossState.VictoryTimeLeft = honorLeft;

                            if (honorDuration - honorLeft >= nextFireworkAt)
                            {
                                nextFireworkAt += 4.2f;
                                vfx.VictoryBurst(killerHeroActor.transform.position + new Vector3(UnityEngine.Random.Range(-1.4f, 1.4f), UnityEngine.Random.Range(0.2f, 1.1f), 0f), new Color(0.35f, 0.95f, 1f));
                            }

                            bool voiceDone = DragonVoicePlayer.Instance == null || (!DragonVoicePlayer.Instance.IsBusy && slotElapsed >= 1.2f);
                            if ((voiceDone && slotElapsed >= 3.0f) || slotElapsed >= 13.5f)
                                break;
                            yield return null;
                        }
                    }
                }
                else if (!string.IsNullOrEmpty(voice1))
                {
                    DragonVoicePlayer.Instance?.InterruptAndSay(voice1);
                }

                ReleaseBossHonorStage();

                while (honorLeft > 0f && ActiveBossState != null)
                {
                    float hDt = Mathf.Min(Time.deltaTime, 0.05f);
                    honorLeft = Mathf.Max(0f, honorLeft - hDt);
                    ActiveBossState.VictoryTimeLeft = honorLeft;
                    yield return null;
                }
            }
            else
            {
                // 5-minute timeout: Boss survived -> summarize TOP DMG & award Chiến Thần only.
                // Đồ Long is NOT awarded; previous Đồ Long holder keeps their title.
                if (activeBossActor != null)
                {
                    Destroy(activeBossActor.gameObject);
                    activeBossActor = null;
                }

                const float timeoutHonorDuration = 12f;
                ActiveBossState.IsVictoryPhase = true;
                ActiveBossState.HonorSpotlightActive = true;
                ActiveBossState.ActiveHonorSlot = 1;
                ActiveBossState.VictoryTimeLeft = timeoutHonorDuration;

                AwardBossRaidRewardsAndStageHeroes(damageByUser, bossMaxHp, null, bossTitle, bossCenter, bossKilled: false,
                    out DragonPlayerData top1Player, out _,
                    out DragonActor top1HeroActor, out _,
                    out _, out string voice1, out _,
                    out string top1HonorFloatText, out _);

                if (top1HeroActor != null)
                {
                    FocusSingleHonoredHero(bossCenter, top1Player, top1HeroActor, 0f, true, 16f);
                    if (!string.IsNullOrEmpty(top1HonorFloatText))
                        top1HeroActor.ShowFloatingText(top1HonorFloatText, Color.yellow, 6.0f);
                    vfx.VictoryBurst(top1HeroActor.transform.position + new Vector3(0f, 0.4f, 0f), new Color(1f, 0.86f, 0.25f));
                }
                if (!string.IsNullOrEmpty(voice1))
                    DragonVoicePlayer.Instance?.InterruptAndSay(voice1);

                float honorLeft = timeoutHonorDuration;
                float slotElapsed = 0f;
                while (honorLeft > 0f && ActiveBossState != null)
                {
                    float hDt = Mathf.Min(Time.deltaTime, 0.05f);
                    honorLeft = Mathf.Max(0f, honorLeft - hDt);
                    slotElapsed += hDt;
                    ActiveBossState.VictoryTimeLeft = honorLeft;
                    bool voiceDone = DragonVoicePlayer.Instance == null || (!DragonVoicePlayer.Instance.IsBusy && slotElapsed >= 1.2f);
                    if ((voiceDone && slotElapsed >= 3.0f) || slotElapsed >= timeoutHonorDuration)
                        break;
                    yield return null;
                }

                ReleaseBossHonorStage();
            }

            foreach (DragonActor actor in actors.Values)
            {
                if (actor != null)
                {
                    actor.SetBossCompactMode(false);
                    actor.SetActorVisible(true);
                    actor.EndPkArena();
                }
            }
            bossSkRainCoinProgress = 0;
            bossSkRainLevel = 0;
            operatorSkRainRemainingSeconds = 0f;
            nextBossSkRainTickAt = 0f;
            bossDanStackByUser.Clear();
            bossDragonCurHpByUser.Clear();
            bossDragonMaxHpByUser.Clear();
            bossDragonReviveAtByUser.Clear();
            bossDragonStartLevelByUser.Clear();
            pendingBossBuffVoices.Clear();
            ClearSpotlight();
            cameraController?.SetBossLock(false);
            ActiveBossState = null;
            nextBossAt = GetNextHalfHourUnscaledTime();
            nextExpRainAt = Time.unscaledTime + ExpRainIntervalSeconds;
            DragonPersistence.SaveAll(players.Values);
            CheckTop5Overtake();
        }

        private void ApplyDamageToBossParticipant(
            DragonPlayerData td,
            DragonActor ta,
            float dmg,
            Vector3 bossCenter,
            Color bossColor,
            float elapsed,
            HashSet<string> requireMin20Sk,
            string skillName)
        {
            float effMax = Mathf.Max(1f, DragonCatalog.GetMaxHp(td));
            bossDragonMaxHpByUser[td.userId] = effMax;
            float curHp = bossDragonCurHpByUser.TryGetValue(td.userId, out float ch) ? ch : effMax;
            float nextHp = Mathf.Max(0f, curHp - dmg);
            bossDragonCurHpByUser[td.userId] = nextHp;

            int shownDmg = Mathf.Max(1, Mathf.RoundToInt(dmg));
            ta.PlayPkHitReact(bossCenter, 0.55f, bossColor);
            ta.SpawnPkDamagePopup(shownDmg, false, ta.VisualCenter);

            if (nextHp <= 0f)
            {
                bossDragonReviveAtByUser[td.userId] = elapsed + 10.0f;
                requireMin20Sk.Add(td.userId);
                ta.SetDimmed(true);
            }

            int danStack = bossDanStackByUser.TryGetValue(td.userId, out int ds) ? ds : 0;
            ta.SetBossDragonHpHud(true, nextHp / effMax, nextHp <= 0f, danStack);
        }

        private static void RefreshBossFullVisibleSet(
            List<DragonPlayerData> participants,
            Dictionary<string, long> damageByUser,
            float elapsed,
            ref float nextRandomBatchAt,
            HashSet<string> randomBatchIds,
            HashSet<string> fullVisibleIds,
            int maxTotal,
            int topKeep,
            float batchInterval)
        {
            fullVisibleIds.Clear();
            if (participants == null || participants.Count == 0) return;

            // 1. Always include TOP 5 Damage dealers (sorted by damage desc, then level desc)
            List<DragonPlayerData> byDamage = new(participants);
            byDamage.Sort((a, b) =>
            {
                long da = damageByUser != null && damageByUser.TryGetValue(a.userId, out long va) ? va : 0L;
                long db = damageByUser != null && damageByUser.TryGetValue(b.userId, out long vb) ? vb : 0L;
                int cmp = db.CompareTo(da);
                return cmp != 0 ? cmp : b.level.CompareTo(a.level);
            });

            int topCount = Mathf.Min(topKeep, Mathf.Min(maxTotal, byDamage.Count));
            for (int i = 0; i < topCount; i++)
                fullVisibleIds.Add(byDamage[i].userId);

            // 2. Build pool of remaining eligible participants
            List<string> pool = new(participants.Count);
            HashSet<string> activePoolSet = new();
            for (int i = 0; i < participants.Count; i++)
            {
                string uid = participants[i].userId;
                if (fullVisibleIds.Contains(uid)) continue;
                pool.Add(uid);
                activePoolSet.Add(uid);
            }

            int randomSlots = Mathf.Max(0, maxTotal - fullVisibleIds.Count);
            if (elapsed >= nextRandomBatchAt)
            {
                nextRandomBatchAt = elapsed + batchInterval;
                randomBatchIds.Clear();
            }
            else
            {
                // Prune any dragons from the current 20s batch that left or entered Top 5
                randomBatchIds.RemoveWhere(uid => !activePoolSet.Contains(uid));
            }

            // Keep existing batch members up to randomSlots
            foreach (string uid in randomBatchIds)
            {
                if (fullVisibleIds.Count >= maxTotal) break;
                fullVisibleIds.Add(uid);
            }

            // Fill remaining slots randomly (e.g., on new 20s batch or if dragons dropped out)
            if (fullVisibleIds.Count < maxTotal && pool.Count > 0)
            {
                List<string> candidates = new(pool.Count);
                for (int i = 0; i < pool.Count; i++)
                {
                    if (!fullVisibleIds.Contains(pool[i]))
                        candidates.Add(pool[i]);
                }

                int need = Mathf.Min(randomSlots - (fullVisibleIds.Count - topCount), candidates.Count);
                for (int i = 0; i < need; i++)
                {
                    int swapIdx = UnityEngine.Random.Range(i, candidates.Count);
                    (candidates[i], candidates[swapIdx]) = (candidates[swapIdx], candidates[i]);
                    string chosen = candidates[i];
                    randomBatchIds.Add(chosen);
                    fullVisibleIds.Add(chosen);
                }
            }
        }

        private DragonPlayerData SelectBossAggroTarget(
            Dictionary<string, long> damageByUser,
            List<DragonPlayerData> participants,
            HashSet<string> requireMin20Sk)
        {
            List<DragonPlayerData> alive = new(participants.Count);
            for (int i = 0; i < participants.Count; i++)
            {
                DragonPlayerData pd = participants[i];
                if (pd == null || pd.sk <= 0 || bossDragonReviveAtByUser.ContainsKey(pd.userId)) continue;
                if (requireMin20Sk.Contains(pd.userId) && pd.sk < 20) continue;
                alive.Add(pd);
            }
            if (alive.Count == 0) return null;

            // V2.6 Section 4.7 Aggro weights: TOP1 20%, TOP2 15%, TOP3 10%, TOP4 5%, TOP5 5%, Random alive 45%
            float[] topWeights = { 0.20f, 0.15f, 0.10f, 0.05f, 0.05f };
            List<string> topAliveIds = damageByUser
                .Where(kv => alive.Any(a => a.userId == kv.Key))
                .OrderByDescending(kv => kv.Value)
                .Take(5)
                .Select(kv => kv.Key)
                .ToList();

            float totalWeight = 0.45f; // Random pool weight
            for (int i = 0; i < topAliveIds.Count && i < topWeights.Length; i++)
                totalWeight += topWeights[i];

            float roll = UnityEngine.Random.Range(0f, totalWeight);
            float acc = 0f;
            for (int i = 0; i < topAliveIds.Count && i < topWeights.Length; i++)
            {
                acc += topWeights[i];
                if (roll < acc)
                {
                    DragonPlayerData match = alive.FirstOrDefault(a => a.userId == topAliveIds[i]);
                    if (match != null) return match;
                }
            }
            return alive[UnityEngine.Random.Range(0, alive.Count)];
        }

        private List<DragonPlayerData> GetEligibleBossParticipants(HashSet<string> requireMin20Sk = null)
        {
            return players.Values
                .Where(d => d != null &&
                            d.sk >= 20 &&
                            actors.TryGetValue(d.userId, out DragonActor a) && a != null)
                .OrderByDescending(d => d.sk)
                .ThenByDescending(d => DragonCatalog.GetPowerScore(d))
                .Take(MaxVisibleDragonsOnMap)
                .ToList();
        }

        private void AnnounceBossHpMilestone(int pctMilestone, string bossTitle, Vector3 bossCenter, Color auraColor, PkBattleVfx vfx)
        {
            DragonSfxPlayer.Instance?.PlayRoar(0.52f);
            vfx.Explosion(bossCenter + new Vector3(0f, 1.2f, 0f), auraColor, Color.white, pctMilestone == 5 ? 2.2f : 1.7f);

            if (pctMilestone == 5)
            {
                BannerMessage?.Invoke($"🔥 BOSS {bossTitle.ToUpperInvariant()} CHỈ CÒN 5% HP! Canh đòn KẾT LIỄU ngay!");
                FeedMessage?.Invoke($"CẢNH BÁO: Boss {bossTitle} chỉ còn 5% HP! Dồn toàn lực săn giải Kill Boss!", new Color(1f, 0.35f, 0.3f));
                string[] lines5 =
                {
                    $"Báo động! Boss {bossTitle} chỉ còn 5 phần trăm máu cuối cùng! Anh em dồn toàn lực canh đòn kết liễu Boss ngay!",
                    $"Chỉ còn 5 phần trăm máu thôi! Boss {bossTitle} sắp nổ tung rồi, ai sẽ là người tung đòn kết liễu cuối cùng đây!",
                    $"Hấp hối rồi! Boss {bossTitle} còn đúng 5 phần trăm HP, nhanh tay giật thưởng kết liễu Boss anh em ơi!"
                };
                DragonVoicePlayer.Instance?.InterruptAndSay(PickNonRepeatingVoice("boss_hp_5", lines5));
            }
            else if (pctMilestone == 20)
            {
                BannerMessage?.Invoke($"⚡ BOSS {bossTitle.ToUpperInvariant()} CÒN 20% HP! Bứt tốc đua TOP Sát Thương!");
                FeedMessage?.Invoke($"Boss {bossTitle} còn 20% HP! Giai đoạn nước rút đua Top Sát Thương!", new Color(1f, 0.65f, 0.25f));
                string[] lines20 =
                {
                    $"Boss {bossTitle} chỉ còn 20 phần trăm máu! Giai đoạn nước rút rồi, anh em bơm Long Tức Đan đua Top sát thương lẹ!",
                    $"Nguy kịch cho Boss {bossTitle}, máu tụt còn 20 phần trăm HP! Anh em dồn hỏa lực bứt tốc về đích nào!",
                    $"Còn 20 phần trăm HP! Boss {bossTitle} đang vùng vẫy dữ dội, anh em giữ sức khỏe xả chiêu tiếp đi!"
                };
                DragonVoicePlayer.Instance?.InterruptAndSay(PickNonRepeatingVoice("boss_hp_20", lines20));
            }
            else
            {
                BannerMessage?.Invoke($"⚔ BOSS {bossTitle.ToUpperInvariant()} CÒN 50% HP! Đã qua nửa chặng đường!");
                FeedMessage?.Invoke($"Boss {bossTitle} còn 50% HP! Nhớ thả tim giữ SK để không bị rời sân!", new Color(1f, 0.88f, 0.3f));
                string[] lines50 =
                {
                    $"Boss {bossTitle} đã mất nửa cây máu, còn 50 phần trăm HP! Anh em tiếp tục giữ sức khỏe dồn sát thương nào!",
                    $"Nửa chặng đường rồi! Boss {bossTitle} còn 50 phần trăm máu, cuộc đua Top 1 sát thương đang cực kỳ gay cấn!",
                    $"Máu Boss {bossTitle} vừa chạm mốc 50 phần trăm HP! Anh em nào tụt sức khỏe nhớ thả tim nạp đan ngay nha!"
                };
                DragonVoicePlayer.Instance?.InterruptAndSay(PickNonRepeatingVoice("boss_hp_50", lines50));
            }
        }

        private void TriggerBossRageUlt(
            string bossTitle,
            DragonSpecies bossSp,
            Vector3 bossCenter,
            PkBattleVfx vfx,
            HashSet<string> onFieldIds,
            HashSet<string> requireMin20Sk,
            bool queueAfterMilestoneVoice,
            ref float wideViewResumeAt,
            ref float nextSpotlightCastAt,
            ref float nextFormationRefreshAt,
            float elapsed)
        {
            if (ActiveBossState != null)
                ActiveBossState.RageFlashUntil = Time.unscaledTime + 2.6f;

            // Zoom out wide so everyone sees the colossal map-wide Rage Ultimate
            singleFocusSpotlightActive = false;
            ClearSpotlight();
            if (activeBossActor != null)
                activeBossActor.SetFocusedOrder(true);
            wideViewResumeAt = Mathf.Max(wideViewResumeAt, elapsed + 4.4f);
            nextSpotlightCastAt = Mathf.Max(nextSpotlightCastAt, elapsed + 4.8f);
            cameraController?.FocusOn(bossCenter, 4.4f, 14.6f);

            if (activeBossActor != null)
                activeBossActor.PlayGiftBurst();

            DragonSfxPlayer.Instance?.PlayRoar(0.56f);
            DragonSfxPlayer.Instance?.PlayElementSkill(bossSp.Element, 0.28f);
            vfx.PlayBossMapWideRageSkill(bossSp.Element, bossCenter);

            List<DragonPlayerData> leftFromRage = new();
            foreach (string uid in onFieldIds.ToList())
            {
                if (!players.TryGetValue(uid, out DragonPlayerData pd) || pd == null) continue;
                pd.sk = Mathf.Max(0, pd.sk - 20);
                SyncDragonBossHpOnStatChange(pd);
                if (actors.TryGetValue(uid, out DragonActor pa) && pa != null)
                {
                    pa.RefreshVisuals();
                    pa.PlayPkHitReact(bossCenter, 1.35f, bossSp.AuraColor);
                    if (pd.sk < 20)
                    {
                        requireMin20Sk.Add(uid);
                        leftFromRage.Add(pd);
                        pa.UpdateBossSkillCooldownHud(false);
                        RemoveDragonFromBossField(pa, bossCenter);
                        onFieldIds.Remove(uid);
                    }
                    else
                    {
                    }
                }
            }
            nextFormationRefreshAt = elapsed;

            string[] rageVoices =
            {
                $"Boss {bossTitle} đầy nộ, tung đại chiêu trừ 20 sức khỏe toàn bộ rồng!",
                $"Cảnh báo! Boss {bossTitle} xả nộ, tất cả rồng mất 20 sức khỏe!"
            };
            string rageLine = PickNonRepeatingVoice("boss_rage_ult", rageVoices);
            if (queueAfterMilestoneVoice)
                DragonVoicePlayer.Instance?.Say(rageLine, priority: true);
            else
                DragonVoicePlayer.Instance?.InterruptAndSay(rageLine);

            if (leftFromRage.Count > 0)
                AnnounceBossDragonsLeftField(leftFromRage);
        }

        private static DragonPlayerData PickDragonAboutToCast(
            List<DragonPlayerData> participants,
            Dictionary<string, float> nextCastByUser,
            float elapsed,
            string avoidUserId,
            out float remToCast)
        {
            remToCast = 0f;
            if (participants == null || participants.Count == 0) return null;

            List<(DragonPlayerData player, float rem)> preferred = null;
            List<(DragonPlayerData player, float rem)> fallback = null;

            for (int i = 0; i < participants.Count; i++)
            {
                DragonPlayerData p = participants[i];
                if (p == null || !nextCastByUser.TryGetValue(p.userId, out float castAt)) continue;
                float rem = castAt - elapsed;
                // Only pick dragons whose countdown is almost finished (0.65s..1.35s) so camera pans in and watches them cast!
                if (rem < 0.65f || rem > 1.35f) continue;

                if (participants.Count > 1 && p.userId == avoidUserId)
                {
                    fallback ??= new List<(DragonPlayerData, float)>(2);
                    fallback.Add((p, rem));
                }
                else
                {
                    preferred ??= new List<(DragonPlayerData, float)>(8);
                    preferred.Add((p, rem));
                }
            }

            List<(DragonPlayerData player, float rem)> chosenList = preferred ?? fallback;
            if (chosenList == null || chosenList.Count == 0) return null;

            var chosen = chosenList[UnityEngine.Random.Range(0, chosenList.Count)];
            remToCast = chosen.rem;
            return chosen.player;
        }

        private bool TrySpotlightTopBossDamager(
            Vector3 bossCenter,
            float elapsed,
            Dictionary<string, float> nextCastByUser,
            out float holdSeconds,
            out string casterUserId,
            ref string lastFocusedUid)
        {
            holdSeconds = 4.2f;
            casterUserId = null;
            if (ActiveBossState == null || ActiveBossState.TopDamagers.Count == 0) return false;

            int topLimit = Mathf.Min(3, ActiveBossState.TopDamagers.Count);
            List<int> candidates = new(topLimit);
            for (int i = 0; i < topLimit; i++)
            {
                string uid = ActiveBossState.TopDamagers[i].UserId;
                if (players.TryGetValue(uid, out DragonPlayerData pd) && pd != null &&
                    DragonCatalog.GetSkState(pd.sk) >= SkState.Normal &&
                    actors.TryGetValue(uid, out DragonActor a) && a != null)
                {
                    candidates.Add(i);
                }
            }
            if (candidates.Count == 0) return false;

            string prevUid = lastFocusedUid;
            List<int> pool = candidates;
            if (candidates.Count > 1 && !string.IsNullOrEmpty(prevUid))
            {
                List<int> nonRepeat = candidates.Where(idx => ActiveBossState.TopDamagers[idx].UserId != prevUid).ToList();
                if (nonRepeat.Count > 0) pool = nonRepeat;
            }

            // Prefer a Top 1-3 dragon whose skill countdown is already close to ready (0.65s..1.65s)
            int pickedIdx = -1;
            float bestDist = float.MaxValue;
            for (int i = 0; i < pool.Count; i++)
            {
                int idx = pool[i];
                string uid = ActiveBossState.TopDamagers[idx].UserId;
                if (nextCastByUser.TryGetValue(uid, out float cAt))
                {
                    float rem = cAt - elapsed;
                    if (rem >= 0.65f && rem <= 1.65f)
                    {
                        float dist = Mathf.Abs(rem - 0.95f);
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            pickedIdx = idx;
                        }
                    }
                }
            }
            if (pickedIdx < 0)
                pickedIdx = pool[UnityEngine.Random.Range(0, pool.Count)];

            BossDamageEntry entry = ActiveBossState.TopDamagers[pickedIdx];
            int rank = pickedIdx + 1;
            if (!players.TryGetValue(entry.UserId, out DragonPlayerData target) ||
                !actors.TryGetValue(entry.UserId, out DragonActor targetActor) || targetActor == null)
                return false;

            // Ensure its countdown finishes ~0.85s..1.45s after camera starts panning so it always casts on camera!
            float curRem = nextCastByUser.TryGetValue(entry.UserId, out float existingAt) ? existingAt - elapsed : 0.9f;
            if (curRem < 0.70f || curRem > 1.50f)
            {
                curRem = 0.90f;
                nextCastByUser[entry.UserId] = elapsed + curRem;
            }

            lastFocusedUid = entry.UserId;
            casterUserId = entry.UserId;
            holdSeconds = Mathf.Max(4.0f, curRem + 2.6f);
            singleFocusSpotlightActive = true;
            singleFocusSpotlightUntil = Time.unscaledTime + holdSeconds;
            SetSpotlight(target.userId);
            if (activeBossActor != null)
                activeBossActor.SetFocusedOrder(false);
            FocusDragon(target, targetActor, new Vector3(0f, 0.38f, 0f), holdSeconds, 5.4f);
            FocusedDragonChanged?.Invoke(target);

            DragonSpecies sp = DragonCatalog.GetSpecies(target.speciesId);
            targetActor.FaceWorldPoint(bossCenter);
            if (activeBossActor != null)
                activeBossActor.BossTurnToward(targetActor.transform.position);

            string spokenOwner = DragonNameFilter.SpeakableName(target.nickname);
            string[] lines = rank switch
            {
                1 => new[]
                {
                    $"Đang dẫn đầu bảng sát thương là {spokenOwner} cùng {sp.Name}, gánh còng lưng cả bản đồ!",
                    $"Quá khét! {spokenOwner} đang chễm chệ Top 1 sát thương, vả Boss không trượt phát nào!",
                    $"Top 1 sát thương tạm thời gọi tên {spokenOwner}! Ai muốn soán ngôi thì bơm Long Tức Đan lẹ nào!",
                    $"Nhìn {sp.Name} của {spokenOwner} xả chiêu kìa, đang giữ Top 1 sát thương cực kỳ uy tín!"
                },
                2 => new[]
                {
                    $"Bám sát ngay sau lưng là Top 2 sát thương {spokenOwner} cùng {sp.Name}, chỉ chờ thời cơ lật kèo!",
                    $"Top 2 sát thương {spokenOwner} đang tăng tốc cực gắt, Top 1 coi chừng mất ghế nha!",
                    $"Gương mặt vàng Top 2 sát thương gọi tên {spokenOwner}, xả chiêu nhiệt hết nấc!"
                },
                _ => new[]
                {
                    $"Top 3 sát thương {spokenOwner} cùng {sp.Name} vẫn đang miệt mài cấu máu Boss từng giây!",
                    $"Đừng đùa với Top 3 sát thương {spokenOwner}, âm thầm xả chiêu nhưng sát thương cực rát!"
                }
            };
            DragonVoicePlayer.Instance?.Say(PickNonRepeatingVoice($"boss_topdmg_{rank}", lines), false);
            return true;
        }

        private void PlayBossIdleBuffCallout(string bossTitle, List<DragonPlayerData> participants, ref int cursor)
        {
            if (DragonVoicePlayer.Instance == null) return;

            if (participants == null || participants.Count == 0)
            {
                string[] emptyFieldLines =
                {
                    $"Boss {bossTitle} đang đứng ngạo nghễ một mình kìa! Anh em mau thả tim hồi sức khỏe và tặng quà bơm sát thương đưa rồng của mình trở lại sân đấu ngay!",
                    "Rồng đang đói nghỉ mệt hết rồi anh em ơi! Tiếp sức khỏe và bơm Long Tức Đan tăng sát thương để rồng của mình vào săn Boss nhận thưởng vĩnh viễn nào!",
                    "Sân đấu đang trống trải quá! Gõ nhận rồng hoặc tặng quà hồi sức khỏe, bơm sát thương cho rồng của mình vào vả Boss lẹ anh em ơi!"
                };
                DragonVoicePlayer.Instance.SayLow(PickNonRepeatingVoice("boss_idle_empty", emptyFieldLines));
                return;
            }

            // 35% chance to remind about Long Tuc Dan
            if (UnityEngine.Random.value < 0.35f)
            {
                DragonVoicePlayer.Instance.SayLow("Long Tức Đan có thể tăng thêm phần trăm sát thương lên Boss.");
                return;
            }

            string[] generalRallyLines =
            {
                "Anh em ơi đừng để rồng đánh chay! Tặng quà đổi Long Tức Đan bơm sát thương cho rồng của mình leo Top nhận công máu vĩnh viễn nào!",
                "Muốn rồng của mình vả Boss đau gấp bội? Nạp ngay Long Tức Đan bơm thẳng phần trăm sát thương và hồi đầy sức khỏe nhé anh em!",
                "Nhắc nhẹ anh em! Đánh Boss càng nhiều sát thương, cuối trận nhận càng nhiều kinh nghiệm, chỉ 5 phần trăm máu Boss là lên ngay một cấp!",
                "Bảng xếp hạng sát thương vẫn đang đổi ngôi liên tục! Mau bơm sát thương cho rồng của mình để bứt tốc giật giải Top 1 nào!",
                "Đừng quên thả tim giữ sức khỏe và tặng quà bơm sát thương cho rồng của mình! Sức khỏe vượt mốc 100 đến 500 còn được tăng thêm máu và công cực gắt!",
                "Cơ hội cày cấp thần tốc đây rồi! Anh em mau tiếp lửa bơm sát thương cho rồng của mình vả Boss nổ đom đóm luôn đi!",
                "Ai sẽ là trùm sát thương trận này đây? Bơm Long Tức Đan tăng sát thương cho rồng của mình ngay trước khi Boss gục ngã nha anh em!"
            };
            DragonVoicePlayer.Instance.SayLow(PickNonRepeatingVoice("boss_idle_rally", generalRallyLines), persistCache: true);
        }

        private void KeepScatteredAroundBoss(DragonActor actor, Vector3 center, int indexHint)
        {
            Vector2 delta = (Vector2)(actor.HomePosition - center);
            float dist = delta.magnitude;
            // Keep dragons in the lower semicircle around the Boss [4.8 .. 11.8], leaving the upper half empty
            if (delta.y <= -1.2f && dist >= 4.8f && dist <= 11.8f) return;

            float t = (indexHint * 0.6180339887f) % 1f;
            float angle = Mathf.Lerp(-Mathf.PI * 0.92f, -Mathf.PI * 0.08f, t) + UnityEngine.Random.Range(-0.08f, 0.08f);
            angle = Mathf.Clamp(angle, -Mathf.PI * 0.94f, -Mathf.PI * 0.06f);
            float rx = UnityEngine.Random.Range(5.4f, 10.6f);
            float ry = UnityEngine.Random.Range(4.0f, 8.0f);
            Vector3 scattered = center + new Vector3(Mathf.Cos(angle) * rx, Mathf.Sin(angle) * ry, 0f);
            actor.SetHomePosition(scattered);
        }

        private void RefreshBossDamageBoard(Dictionary<string, long> damageByUser)
        {
            if (ActiveBossState == null) return;
            ActiveBossState.TopDamagers.Clear();
            long totalDmg = 0;
            foreach (long v in damageByUser.Values) totalDmg += v;
            if (totalDmg <= 0) return;

            foreach (KeyValuePair<string, long> pair in damageByUser.OrderByDescending(k => k.Value).Take(5))
            {
                if (!players.TryGetValue(pair.Key, out DragonPlayerData p) || p == null) continue;
                ActiveBossState.TopDamagers.Add(new BossDamageEntry
                {
                    UserId = p.userId,
                    Nickname = p.nickname,
                    SpeciesId = p.speciesId,
                    Level = p.level,
                    Damage = pair.Value,
                    SharePct = (float)(pair.Value * 100.0 / totalDmg)
                });
            }
        }

        private static System.Collections.IEnumerator PlayExtraBossFireworks(PkBattleVfx vfx, Vector3 center, Color auraColor)
        {
            yield return new WaitForSeconds(0.32f);
            vfx.VictoryBurst(center + new Vector3(-2.6f, 1.1f, 0f), new Color(1f, 0.55f, 0.25f));
            yield return new WaitForSeconds(0.32f);
            vfx.VictoryBurst(center + new Vector3(2.6f, 1.1f, 0f), auraColor);
            yield return new WaitForSeconds(0.45f);
            vfx.VictoryBurst(center + new Vector3(0f, 1.6f, 0f), new Color(0.35f, 0.95f, 1f));
        }

        private void RemoveDragonFromBossField(DragonActor actor, Vector3 bossCenter)
        {
            actor.EndPkArena();
            actor.UpdateBossSkillCooldownHud(false);
            actor.SetActorVisible(false);
        }

        private void AnnounceBossDragonsLeftField(List<DragonPlayerData> leftList)
        {
            if (leftList == null || leftList.Count == 0) return;
            DragonPlayerData first = leftList[0];
            DragonSpecies sp = DragonCatalog.GetSpecies(first.speciesId);
            string spoken = DragonNameFilter.SpeakableName(first.nickname);

            if (leftList.Count == 1)
            {
                FeedMessage?.Invoke($"{first.nickname}: {sp.Name} cạn SK rời sân Boss! Thả tim/tặng quà để quay lại!", new Color(1f, 0.5f, 0.4f));
                string[] lines =
                {
                    $"{sp.Name} của {spoken} hết sạch sức khỏe đã rời sân, nạp tim quay lại lẹ nào!",
                    $"Đói hoa mắt! {sp.Name} của {spoken} xin phép rời sân đi kiếm miếng ăn đã!",
                    $"{spoken} ơi, {sp.Name} tụt huyết áp rời sân rồi, bơm đan hồi sức gấp!",
                    $"Hết bình năng lượng! {sp.Name} của {spoken} tạm rút khỏi vòng vây Boss!"
                };
                DragonVoicePlayer.Instance?.Say(PickNonRepeatingVoice("boss_leave", lines), false);
            }
            else
            {
                FeedMessage?.Invoke($"{first.nickname} và {leftList.Count - 1} rồng khác đã hết SK rời sân Boss!", new Color(1f, 0.5f, 0.4f));
                string[] multiLines =
                {
                    $"{spoken} cùng {leftList.Count - 1} chiến long đã hết sức khỏe rời sân, anh em tiếp sức gấp!",
                    $"Căng rồi! {spoken} và {leftList.Count - 1} rồng vừa đói bụng rời sân, mau thả tim kéo lại nào!"
                };
                DragonVoicePlayer.Instance?.Say(PickNonRepeatingVoice("boss_leave_multi", multiLines), false);
            }
        }

        private void FocusSingleHonoredHero(Vector3 center, DragonPlayerData heroData, DragonActor heroActor, float offsetX, bool faceRight, float holdSeconds)
        {
            if (heroActor == null) return;
            Vector3 stagePos = center + new Vector3(offsetX, -0.15f, 0f);
            heroActor.SetBossCompactMode(false);
            heroActor.SetActorVisible(true);
            heroActor.SetPkArenaPose(stagePos, faceRight, holdSeconds);
            // Keep high-level dragons at 1.0x (only slightly boost tiny Lv.1-9 dragons) so they never overflow the screen
            int lv = heroData != null ? heroData.level : (heroActor.Data != null ? heroActor.Data.level : 1);
            float honorScaleMult = lv < 10 ? 1.25f : (lv < 20 ? 1.10f : 1.0f);
            heroActor.MoveToPkCenter(stagePos, honorScaleMult);
            heroActor.PlayGiftBurst();

            float s = heroActor.VisualScale;
            float camAspect = Camera.main != null ? Mathf.Max(0.45f, Camera.main.aspect) : 9f / 16f;
            float orthoFromW = (s * 1.85f) / (2f * 0.76f * camAspect);
            float orthoFromH = (s * 2.15f) / (2f * 0.62f);
            float fitOrtho = Mathf.Clamp(Mathf.Max(orthoFromW, orthoFromH), 4.6f, 10.5f);

            string uid = heroData != null ? heroData.userId : (heroActor.Data != null ? heroActor.Data.userId : "");
            SetSpotlight(uid);
            SetFocusedOrder(holdSeconds, uid);
            cameraController?.FocusOn(heroActor.transform, new Vector3(0f, s * 0.14f, 0f), holdSeconds, fitOrtho);
            if (heroData != null)
                FocusedDragonChanged?.Invoke(heroData);
        }

        private void ReleaseBossHonorStage()
        {
            if (ActiveBossState != null)
            {
                ActiveBossState.HonorSpotlightActive = false;
                ActiveBossState.ActiveHonorSlot = 0;
            }
            foreach (DragonActor actor in actors.Values)
            {
                if (actor != null)
                {
                    actor.SetBossCompactMode(false);
                    actor.SetActorVisible(true);
                    actor.EndPkArena();
                }
            }
            ClearSpotlight();
            ClearFocusedOrder();
            cameraController?.SetBossLock(false);
            cameraController?.ReleaseFocus();
            FocusedDragonChanged?.Invoke(null);
        }

        private void AwardBossRaidRewardsAndStageHeroes(
            Dictionary<string, long> damageByUser, long bossMaxHp, string killerUserId, string bossTitle, Vector3 bossCenter, bool bossKilled,
            out DragonPlayerData top1Player, out DragonPlayerData killerPlayer,
            out DragonActor top1HeroActor, out DragonActor killerHeroActor,
            out bool twoDistinctHeroes, out string voice1, out string voice2,
            out string top1HonorFloatText, out string killerHonorFloatText)
        {
            top1Player = null;
            killerPlayer = null;
            top1HeroActor = null;
            killerHeroActor = null;
            twoDistinctHeroes = false;
            voice1 = string.Empty;
            voice2 = string.Empty;
            top1HonorFloatText = string.Empty;
            killerHonorFloatText = string.Empty;

            List<KeyValuePair<string, long>> ranked = damageByUser
                .Where(k => k.Value > 0)
                .OrderByDescending(k => k.Value)
                .ToList();
            long refHp = System.Math.Max(1L, bossMaxHp);

            string top1Uid = ranked.Count > 0 ? ranked[0].Key : null;
            if (bossKilled && string.IsNullOrEmpty(killerUserId)) killerUserId = top1Uid;

            bool anyLeveledUp = false;
            int top1TotalExp = 0;
            int killerTotalExp = 0;

            for (int i = 0; i < ranked.Count; i++)
            {
                string uid = ranked[i].Key;
                if (!players.TryGetValue(uid, out DragonPlayerData p) || p == null) continue;

                // V2.8 Section 4.11 & 4.12: Snapshot StartLevel, RequiredEXP = 25 * StartLevel^2, single ROUND at end
                int startLv = Mathf.Clamp(bossDragonStartLevelByUser.TryGetValue(uid, out int slv) ? slv : p.level, 1, DragonCatalog.MaxLevel);
                double requiredExp = 25.0 * startLv * startLv;
                double decay = DragonCatalog.GetBossExpDecay(startLv);
                double contributionRatio = ranked[i].Value / (double)refHp;
                double damageRewardExp = requiredExp * contributionRatio * DragonCatalog.BossDamageExpMultiplier * decay;

                bool isTop1 = uid == top1Uid;
                bool isKiller = bossKilled && uid == killerUserId;

                double rankRatio = DragonCatalog.GetBossRankExpRatio(i + 1);
                double lastHitRatio = isKiller ? DragonCatalog.BossLastHitExpRatio : 0.0;
                double rankRewardExp = requiredExp * rankRatio * decay;
                double lastHitRewardExp = requiredExp * lastHitRatio * decay;

                int totalGainedExp = System.Math.Max(0, (int)System.Math.Round(damageRewardExp + rankRewardExp + lastHitRewardExp));
                if (isTop1) top1TotalExp = totalGainedExp;
                if (isKiller) killerTotalExp = totalGainedExp;

                DragonCatalog.ApplyExp(p, totalGainedExp, out bool lvUp, out _);
                if (lvUp) anyLeveledUp = true;

                if (actors.TryGetValue(uid, out DragonActor actor) && actor != null)
                {
                    actor.RefreshVisuals();
                    actor.PlayGiftBurst();
                    string badge = (isTop1 && isKiller)
                        ? "ĐỒ LONG CHIẾN THẦN! "
                        : isTop1
                            ? "CHIẾN THẦN (TOP 1)! "
                            : isKiller
                                ? "ĐỒ LONG (LAST HIT)! "
                                : "";
                    string floatMsg = $"{badge}+{totalGainedExp:N0} EXP";
                    if (isTop1)
                        top1HonorFloatText = floatMsg;
                    else if (bossKilled && isKiller)
                        killerHonorFloatText = floatMsg;
                    else
                    {
                        Color txtCol = isTop1 ? Color.yellow : new Color(0.45f, 1f, 0.75f);
                        actor.ShowFloatingText(floatMsg, txtCol, 6.0f);
                    }
                }
            }

            if (anyLeveledUp)
                DragonSfxPlayer.Instance?.PlayLevelUp(0.45f);

            top1Player = !string.IsNullOrEmpty(top1Uid) && players.TryGetValue(top1Uid, out DragonPlayerData t1) ? t1 : null;
            if (top1Player != null) actors.TryGetValue(top1Player.userId, out top1HeroActor);
            chienThanUserId = top1Player != null ? top1Player.userId : null;

            if (!bossKilled)
            {
                // Boss survived 5m timeout: keep previous doLongUserId unchanged, honor Chiến Thần (Top 1 DMG) only.
                RefreshBossTitles();
                foreach (KeyValuePair<string, DragonActor> pair in actors)
                {
                    if (pair.Value == null) continue;
                    bool honored = top1Player != null && pair.Key == top1Player.userId;
                    pair.Value.EndPkArena();
                    pair.Value.SetBossCompactMode(false);
                    pair.Value.SetActorVisible(honored);
                }

                if (ActiveBossState != null && top1Player != null)
                {
                    double t1Pct = ranked[0].Value * 100.0 / refHp;
                    ActiveBossState.Top1Nickname = DragonNameFilter.MaskBanned(top1Player.nickname);
                    ActiveBossState.Top1Summary = $"{ranked[0].Value:N0} ST ({t1Pct:0.#}%) • Danh hiệu Chiến Thần • +{top1TotalExp:N0} EXP";
                    ActiveBossState.KillerNickname = string.Empty;
                    ActiveBossState.KillerSummary = "Chưa có Đồ Long mới (giữ nguyên chủ cũ)";
                    ActiveBossState.TwoDistinctHeroes = false;
                }

                if (top1Player != null)
                {
                    double top1Pct = ranked[0].Value * 100.0 / refHp;
                    string maskedTop1 = DragonNameFilter.MaskBanned(top1Player.nickname);
                    string spokenTop1 = DragonNameFilter.SpeakableName(top1Player.nickname);
                    BannerMessage?.Invoke($"HẾT GIỜ BOSS {bossTitle.ToUpperInvariant()}! CHIẾN THẦN: {maskedTop1} (+{top1TotalExp:N0} EXP)!");
                    FeedMessage?.Invoke($"Chiến Thần (TOP 1 ST): {maskedTop1} ({top1Pct:0.#}% • +{top1TotalExp:N0} EXP) • Đồ Long: Giữ nguyên chủ cũ", Color.yellow);
                    voice1 = $"Hết 5 phút, Boss {bossTitle} đã rút lui! Tổng kết Top 1 sát thương vinh danh Chiến Thần {spokenTop1}, nhận {top1TotalExp:N0} kinh nghiệm! Danh hiệu Đồ Long vẫn giữ nguyên chủ cũ!";
                }
                else
                {
                    BannerMessage?.Invoke($"HẾT GIỜ BOSS {bossTitle.ToUpperInvariant()}! Boss đã rút lui.");
                    voice1 = $"Hết 5 phút, Boss {bossTitle} đã rút lui!";
                }
                return;
            }

            killerPlayer = !string.IsNullOrEmpty(killerUserId) && players.TryGetValue(killerUserId, out DragonPlayerData kl) ? kl : top1Player;

            if (killerPlayer != null) actors.TryGetValue(killerPlayer.userId, out killerHeroActor);
            twoDistinctHeroes = top1Player != null && killerPlayer != null && top1Player.userId != killerPlayer.userId;
            doLongUserId = twoDistinctHeroes && killerPlayer != null ? killerPlayer.userId : null;
            RefreshBossTitles();

            foreach (KeyValuePair<string, DragonActor> pair in actors)
            {
                if (pair.Value == null) continue;
                bool honored = (top1Player != null && pair.Key == top1Player.userId) ||
                               (killerPlayer != null && pair.Key == killerPlayer.userId);
                pair.Value.EndPkArena();
                pair.Value.SetBossCompactMode(false);
                pair.Value.SetActorVisible(honored);
            }
            if (twoDistinctHeroes && top1HeroActor != null && killerHeroActor != null)
            {
                Vector3 leftPos = bossCenter + new Vector3(-2.6f, -0.15f, 0f);
                Vector3 rightPos = bossCenter + new Vector3(2.6f, -0.15f, 0f);
                top1HeroActor.SetPkArenaPose(leftPos, true, 20f);
                top1HeroActor.MoveToPkCenter(leftPos, 1.0f);
                killerHeroActor.SetPkArenaPose(rightPos, false, 20f);
                killerHeroActor.MoveToPkCenter(rightPos, 1.0f);
            }

            if (ActiveBossState != null && top1Player != null)
            {
                double t1Pct = ranked[0].Value * 100.0 / refHp;
                ActiveBossState.Top1Nickname = DragonNameFilter.MaskBanned(top1Player.nickname);
                ActiveBossState.Top1Summary = $"{ranked[0].Value:N0} ST ({t1Pct:0.#}%) • Danh hiệu Chiến Thần • +{top1TotalExp:N0} EXP";
                ActiveBossState.KillerNickname = killerPlayer != null ? DragonNameFilter.MaskBanned(killerPlayer.nickname) : ActiveBossState.Top1Nickname;
                ActiveBossState.KillerSummary = $"Danh hiệu Đồ Long • +{killerTotalExp:N0} EXP";
                ActiveBossState.TwoDistinctHeroes = twoDistinctHeroes;
            }

            if (top1Player != null)
            {
                double top1Pct = ranked[0].Value * 100.0 / refHp;
                string maskedTop1 = DragonNameFilter.MaskBanned(top1Player.nickname);
                string spokenTop1 = DragonNameFilter.SpeakableName(top1Player.nickname);

                if (!twoDistinctHeroes)
                {
                    BannerMessage?.Invoke($"ĐỒ LONG CHIẾN THẦN: {maskedTop1} (+{top1TotalExp:N0} EXP)!");
                    FeedMessage?.Invoke($"ĐỒ LONG CHIẾN THẦN: {maskedTop1} ({top1Pct:0.#}% ST • +{top1TotalExp:N0} EXP)!", Color.yellow);
                    voice1 = $"Boss {bossTitle} đã nổ tung! Vinh danh Đồ Long Chiến Thần {spokenTop1} lập cú đúp vừa đứng Top 1 sát thương vừa tự tay kết liễu Boss, nhận {top1TotalExp:N0} kinh nghiệm!";
                }
                else
                {
                    string maskedKiller = DragonNameFilter.MaskBanned(killerPlayer.nickname);
                    string spokenKiller = DragonNameFilter.SpeakableName(killerPlayer.nickname);
                    BannerMessage?.Invoke($"CHIẾN THẦN: {maskedTop1} (+{top1TotalExp:N0} EXP) • ĐỒ LONG: {maskedKiller} (+{killerTotalExp:N0} EXP)");
                    FeedMessage?.Invoke($"Chiến Thần (TOP 1 ST): {maskedTop1} ({top1Pct:0.#}% • +{top1TotalExp:N0} EXP)", Color.yellow);
                    FeedMessage?.Invoke($"Đồ Long (Last Hit): {maskedKiller} (+{killerTotalExp:N0} EXP)", new Color(0.45f, 0.95f, 1f));

                    voice1 = $"Boss {bossTitle} đã gục ngã! Vinh danh Chiến Thần Top 1 sát thương {spokenTop1}, nhận {top1TotalExp:N0} kinh nghiệm!";
                    voice2 = $"Và xin gọi tên Đồ Long {spokenKiller}, người đã tung đòn chí mạng kết liễu Boss ngoạn mục, nhận {killerTotalExp:N0} kinh nghiệm!";
                }
            }
            else
            {
                voice1 = $"Boss {bossTitle} đã bị tiêu diệt hoàn toàn!";
            }
        }

        private DragonPlayerData GetRandomOpponent(DragonPlayerData attacker)
        {
            if (attacker == null) return null;
            List<DragonPlayerData> eligible = players.Values
                .Where(p => p.userId != attacker.userId && p.sk >= 20)
                .ToList();
            if (eligible.Count == 0) return null;

            // Prioritize same-level (or closest-level) opponent
            int minDiff = eligible.Min(p => Mathf.Abs(p.level - attacker.level));
            List<DragonPlayerData> closest = eligible
                .Where(p => Mathf.Abs(p.level - attacker.level) == minDiff)
                .ToList();
            return closest[UnityEngine.Random.Range(0, closest.Count)];
        }

        private DragonPlayerData FindOpponent(DragonPlayerData attacker, string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return GetRandomOpponent(attacker);
            string q = query.Trim().ToLowerInvariant();
            return players.Values.FirstOrDefault(p =>
                p.userId != attacker.userId &&
                ((!string.IsNullOrEmpty(p.uniqueId) && p.uniqueId.ToLowerInvariant().Contains(q)) ||
                 (!string.IsNullOrEmpty(p.nickname) && p.nickname.ToLowerInvariant().Contains(q))));
        }

        private bool IsPkRateLimited()
        {
            float now = Time.unscaledTime;
            while (recentPkTimestamps.Count > 0 && now - recentPkTimestamps.Peek() >= ArenaPkCooldownSeconds)
                recentPkTimestamps.Dequeue();
            return recentPkTimestamps.Count >= MaxPkMatchesPerMinute;
        }

        private void ExecutePk(DragonPlayerData attacker, DragonPlayerData defender)
        {
            if (isBossRunning || IsBossModeActive) return;
            if (attacker == null || defender == null || attacker.sk < 30 || defender.sk < 20) return;
            recentPkTimestamps.Enqueue(Time.unscaledTime);
            attacker.LastPkTime = Time.unscaledTime;
            attacker.sk = Mathf.Max(0, attacker.sk - DragonCatalog.PkSkCost);

            DragonSpecies spA = DragonCatalog.GetSpecies(attacker.speciesId);
            DragonSpecies spD = DragonCatalog.GetSpecies(defender.speciesId);

            float multA = DragonCatalog.GetBattleElementMultiplier(spA, spD);
            float multD = DragonCatalog.GetBattleElementMultiplier(spD, spA);

            int hpA = DragonCatalog.GetMaxHp(attacker);
            int hpD = DragonCatalog.GetMaxHp(defender);
            int maxHpA = hpA;
            int maxHpD = hpD;

            int atkA = DragonCatalog.GetEffectiveAtk(attacker);
            int atkD = DragonCatalog.GetEffectiveAtk(defender);

            bool aAwakened = DragonCatalog.GetSkState(attacker.sk) == SkState.Awakened;
            bool dAwakened = DragonCatalog.GetSkState(defender.sk) == SkState.Awakened;
            bool aFirst = aAwakened && !dAwakened;

            List<PkHitEvent> hits = new(32);
            int rounds = 0;
            while (hpA > 0 && hpD > 0 && rounds < 30)
            {
                rounds++;
                float frenzy = rounds > 8 ? 1f + (rounds - 8) * 0.25f : 1f;
                if (aFirst)
                {
                    int dmgA = Mathf.Max(1, Mathf.RoundToInt(atkA * multA * frenzy * UnityEngine.Random.Range(0.92f, 1.08f)));
                    hpD -= dmgA;
                    hits.Add(new PkHitEvent { TargetIsDefender = true, Damage = dmgA, TargetHpPctAfter = Mathf.Clamp01((float)Mathf.Max(0, hpD) / maxHpD), IsAdvantage = multA > 1.01f });
                    if (hpD <= 0) break;

                    int dmgD = Mathf.Max(1, Mathf.RoundToInt(atkD * multD * frenzy * UnityEngine.Random.Range(0.92f, 1.08f)));
                    hpA -= dmgD;
                    hits.Add(new PkHitEvent { TargetIsDefender = false, Damage = dmgD, TargetHpPctAfter = Mathf.Clamp01((float)Mathf.Max(0, hpA) / maxHpA), IsAdvantage = multD > 1.01f });
                }
                else
                {
                    int dmgD = Mathf.Max(1, Mathf.RoundToInt(atkD * multD * frenzy * UnityEngine.Random.Range(0.92f, 1.08f)));
                    hpA -= dmgD;
                    hits.Add(new PkHitEvent { TargetIsDefender = false, Damage = dmgD, TargetHpPctAfter = Mathf.Clamp01((float)Mathf.Max(0, hpA) / maxHpA), IsAdvantage = multD > 1.01f });
                    if (hpA <= 0) break;

                    int dmgA = Mathf.Max(1, Mathf.RoundToInt(atkA * multA * frenzy * UnityEngine.Random.Range(0.92f, 1.08f)));
                    hpD -= dmgA;
                    hits.Add(new PkHitEvent { TargetIsDefender = true, Damage = dmgA, TargetHpPctAfter = Mathf.Clamp01((float)Mathf.Max(0, hpD) / maxHpD), IsAdvantage = multA > 1.01f });
                }
            }

            bool attackerWon = (float)hpA / maxHpA >= (float)hpD / maxHpD;
            int expGained = 0;

            if (attackerWon)
            {
                attacker.wins++;
                defender.losses++;
                expGained = 50 + defender.level * 15;
                if (attacker.level < defender.level) expGained = Mathf.RoundToInt(expGained * 1.5f);
                DragonCatalog.ApplyExp(attacker, expGained, out _, out _);
            }
            else
            {
                attacker.losses++;
                defender.wins++;
                attacker.sk = Mathf.Max(0, attacker.sk - DragonCatalog.PkLoseExtraSkPenalty);
                expGained = 50 + attacker.level * 15;
                if (defender.level < attacker.level) expGained = Mathf.RoundToInt(expGained * 1.5f);
                DragonCatalog.ApplyExp(defender, expGained, out _, out _);
            }

            if (actors.TryGetValue(attacker.userId, out DragonActor actorA) &&
                actors.TryGetValue(defender.userId, out DragonActor actorD))
            {
                bool useFullArena = !isArenaRunning && (Time.unscaledTime - lastArenaPkAt >= ArenaPkCooldownSeconds);
                if (useFullArena)
                {
                    lastArenaPkAt = Time.unscaledTime;
                    arenaQueue.Enqueue(new ArenaTask
                    {
                        PkRequest = new PkMatchRequest
                        {
                            Attacker = attacker,
                            Defender = defender,
                            ActorA = actorA,
                            ActorD = actorD,
                            AttackerWon = attackerWon,
                            ExpGained = expGained,
                            EndHpPctA = Mathf.Clamp01((float)Mathf.Max(0, hpA) / maxHpA),
                            EndHpPctD = Mathf.Clamp01((float)Mathf.Max(0, hpD) / maxHpD),
                            MultA = multA,
                            MultD = multD,
                            Hits = hits
                        }
                    });
                    if (!isArenaRunning)
                        StartCoroutine(ProcessArenaQueue());
                }
                else
                {
                    // Fast Map PK: show overhead PK icon on both dragons, no camera lock / arena mode
                    actorA.ShowOverheadPkIcon(2.8f);
                    actorD.ShowOverheadPkIcon(2.8f);
                    actorA.PlayGiftBurst();
                    actorD.PlayGiftBurst();
                    if (attackerWon)
                    {
                        actorA.ShowFloatingText($"PK THẮNG +{expGained} EXP!", new Color(0.35f, 1f, 0.55f), 2.8f);
                        actorD.ShowFloatingText("PK THUA!", new Color(1f, 0.45f, 0.45f), 2.5f);
                    }
                    else
                    {
                        actorA.ShowFloatingText("PK THUA (-30 SK)!", new Color(1f, 0.45f, 0.45f), 2.8f);
                        actorD.ShowFloatingText(expGained > 0 ? $"THỦ THẮNG +{expGained} EXP!" : "THỦ THẮNG!", Color.cyan, 2.8f);
                    }
                    DragonSfxPlayer.Instance?.PlayPkIcon(0.35f);
                    string spokenAtk = DragonNameFilter.SpeakableName(attacker.nickname);
                    string spokenDef = DragonNameFilter.SpeakableName(defender.nickname);
                    string shortVoice = attackerWon
                        ? $"{spokenAtk} khiêu chiến thắng!"
                        : $"{spokenDef} thủ thắng!";
                    DragonVoicePlayer.Instance?.Say(shortVoice, false);
                }
            }

            string resultMsg = attackerWon
                ? $"PK: {attacker.nickname} thắng {defender.nickname} (+{expGained} EXP | x{multA:0.##} hệ)"
                : (expGained > 0
                    ? $"PK: {attacker.nickname} thua {defender.nickname} (+{expGained} EXP thủ thắng | mất 30 SK!)"
                    : $"PK: {attacker.nickname} thua {defender.nickname} (mất tổng 30 SK!)");
            FeedMessage?.Invoke(resultMsg, attackerWon ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.4f, 0.4f));
            BannerMessage?.Invoke(resultMsg);
            DragonPersistence.SaveAll(players.Values);
            CheckTop5Overtake();
        }

        private static float GetDragonBaseVisualScale(int level)
        {
            DragonEvolutionStage stage = DragonCatalog.GetEvolutionStage(level);
            float stageBonus = stage switch
            {
                DragonEvolutionStage.ThieuLong => 0.25f,
                DragonEvolutionStage.CuLong => 0.50f,
                _ => 0f
            };
            return 1.2f + Mathf.Clamp(level - 1, 0, DragonCatalog.MaxLevel - 1) * 0.02f + stageBonus;
        }

        private System.Collections.IEnumerator PkArenaRoutine(
            DragonPlayerData attacker, DragonPlayerData defender,
            DragonActor actorA, DragonActor actorD,
            bool attackerWon, int expGained,
            float endHpPctA, float endHpPctD,
            float multA, float multD,
            List<PkHitEvent> hits)
        {
            isPkRunning = true;
            SetSpotlight(attacker.userId, defender.userId);
            SetFocusedOrder(11f, attacker.userId, defender.userId);

            Vector3 arenaCenter = (actorA.transform.position + actorD.transform.position) * 0.5f;
            float baseScaleA = GetDragonBaseVisualScale(attacker.level);
            float baseScaleD = GetDragonBaseVisualScale(defender.level);
            const float targetPkScale = 1.95f;
            float pkMultA = Mathf.Clamp(targetPkScale / Mathf.Max(0.5f, baseScaleA), 0.65f, 1.75f);
            float pkMultD = Mathf.Clamp(targetPkScale / Mathf.Max(0.5f, baseScaleD), 0.65f, 1.75f);

            const float sideOffset = 2.15f;
            Vector3 leftPos = arenaCenter + new Vector3(-sideOffset, -0.25f, 0f);
            Vector3 rightPos = arenaCenter + new Vector3(sideOffset, -0.25f, 0f);

            float aspect = Camera.main != null ? Camera.main.aspect : 0.5625f;
            float halfSpanX = sideOffset + 1.55f;
            float requiredOrtho = Mathf.Clamp(halfSpanX / Mathf.Max(0.4f, aspect), 4.6f, 8.8f);

            int hitCount = hits != null ? hits.Count : 0;
            const float firstHitAt = 0.9f;
            const float endBuffer = 1.25f;
            const float idealHitStep = 0.68f;
            float clashDuration = hitCount <= 1
                ? 10.0f
                : Mathf.Clamp(firstHitAt + (hitCount - 1) * idealHitStep + endBuffer, 10.0f, 18.0f);

            cameraController?.FocusOn(arenaCenter, clashDuration + 3.5f, requiredOrtho);
            actorA.SetPkArenaPose(leftPos, true, clashDuration + 3.2f);
            actorA.MoveToPkCenter(leftPos, pkMultA);
            actorD.SetPkArenaPose(rightPos, false, clashDuration + 3.2f);
            actorD.MoveToPkCenter(rightPos, pkMultD);

            float clashHeight = Mathf.Clamp(requiredOrtho * 0.42f, 2.2f, 3.4f);
            Vector3 clashBasePos = arenaCenter + new Vector3(0f, clashHeight, -0.1f);
            GameObject clashObj = new("PkClashIcon");
            activePkClashObj = clashObj;
            clashObj.transform.position = clashBasePos;

            GameObject auraObj = new("ClashAura");
            auraObj.transform.SetParent(clashObj.transform, false);
            SpriteRenderer auraRenderer = auraObj.AddComponent<SpriteRenderer>();
            auraRenderer.sprite = DragonSpriteLibrary.GetSoftGlow();
            auraRenderer.color = new Color(0.22f, 0.72f, 1f, 0.45f);
            auraRenderer.sortingOrder = 133;

            GameObject leftBladeObj = new("LeftBlade");
            leftBladeObj.transform.SetParent(clashObj.transform, false);
            SpriteRenderer leftBladeRenderer = leftBladeObj.AddComponent<SpriteRenderer>();
            leftBladeRenderer.sprite = DragonSpriteLibrary.GetClashBladeLeftSprite();
            leftBladeRenderer.sortingOrder = 135;

            GameObject rightBladeObj = new("RightBlade");
            rightBladeObj.transform.SetParent(clashObj.transform, false);
            SpriteRenderer rightBladeRenderer = rightBladeObj.AddComponent<SpriteRenderer>();
            rightBladeRenderer.sprite = DragonSpriteLibrary.GetClashBladeRightSprite();
            rightBladeRenderer.sortingOrder = 136;

            bool clashIntroImpactDone = false;
            int lastClashCycle = -1;
            float nextBladeSmokeAt = 0.14f;
            DragonSfxPlayer.Instance?.PlayPkIcon(0.5f);
            PkBattleVfx vfx = PkBattleVfx.Instance;
            vfx.PlayIntro(arenaCenter + new Vector3(0f, 0.45f, 0f));
            DragonSfxPlayer.Instance?.PlayElementSkill(DragonElement.Loi, 0.24f);
            DragonSpecies spAtk = DragonCatalog.GetSpecies(attacker.speciesId);
            DragonSpecies spDef = DragonCatalog.GetSpecies(defender.speciesId);

            ActivePkState = new PkUiState
            {
                Attacker = attacker,
                Defender = defender,
                AttackerHpPct = 1f,
                DefenderHpPct = 1f,
                AttackerWon = attackerWon,
                ExpGained = expGained,
                MultA = multA,
                MultD = multD,
                TimeLeft = clashDuration,
                IsVictoryPhase = false
            };
            FocusedDragonChanged?.Invoke(attacker);

            float elapsed = 0f;
            int nextHitIdx = 0;
            float hitSpan = clashDuration - firstHitAt - endBuffer;
            float hitStep = hitCount > 1 ? hitSpan / (hitCount - 1) : 1f;
            float nextHitAt = hitCount == 1 ? clashDuration * 0.45f : firstHitAt;
            float voiceTriggerAt = clashDuration * 0.6f;
            List<PendingPkImpact> pendingImpacts = new(8);
            float targetHpPctA = 1f;
            float targetHpPctD = 1f;
            bool pkVoiceTriggered = false;
            bool switchedFocusToDefender = false;
            Color atkHpCol = new(0.25f, 0.92f, 0.45f);
            Color defHpCol = new(1f, 0.35f, 0.35f);
            actorA.SetPkHud(true, 1f, multA, atkHpCol);
            actorD.SetPkHud(true, 1f, multD, defHpCol);
            DragonSfxPlayer.Instance?.StartPkClashLoop(0.38f);

            while (elapsed < clashDuration)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                elapsed += dt;

                if (!switchedFocusToDefender && elapsed >= clashDuration * 0.5f)
                {
                    switchedFocusToDefender = true;
                    FocusedDragonChanged?.Invoke(defender);
                }

                if (!pkVoiceTriggered && elapsed >= voiceTriggerAt)
                {
                    pkVoiceTriggered = true;
                    DragonSfxPlayer.Instance?.StopPkClashLoop();
                    string spokenAtk = DragonNameFilter.SpeakableName(attacker.nickname);
                    string spokenDef = DragonNameFilter.SpeakableName(defender.nickname);
                    string pkVoice = attackerWon
                        ? (expGained > 0
                            ? $"Người chơi {spokenAtk} khiêu chiến {spokenDef} thành công, được cộng {expGained} kinh nghiệm!"
                            : $"Người chơi {spokenAtk} khiêu chiến {spokenDef} thành công!")
                        : (expGained > 0
                            ? $"Người chơi {spokenAtk} khiêu chiến {spokenDef} thất bại, bị trừ 30 điểm sức khỏe! {spokenDef} thủ thắng được cộng {expGained} kinh nghiệm!"
                            : $"Người chơi {spokenAtk} khiêu chiến {spokenDef} thất bại, bị trừ 30 điểm sức khỏe!");
                    DragonVoicePlayer.Instance?.InterruptAndSay(pkVoice);
                }

                while (nextHitIdx < hitCount && elapsed >= nextHitAt)
                {
                    int hitIdx = nextHitIdx++;
                    PkHitEvent hit = hits[hitIdx];
                    nextHitAt += hitStep;
                    bool atkIsA = hit.TargetIsDefender;
                    DragonActor striker = atkIsA ? actorA : actorD;
                    DragonActor victim = atkIsA ? actorD : actorA;
                    DragonSpecies strikerSp = atkIsA ? spAtk : spDef;
                    bool isFinal = hitIdx == hitCount - 1;
                    float impactDelay = StartPkAttackMove(vfx, striker, victim, strikerSp, hit, hitIdx, isFinal, hitStep,
                        out DragonElement moveElement, out bool isMelee);
                    pendingImpacts.Add(new PendingPkImpact
                    {
                        At = elapsed + impactDelay,
                        Hit = hit,
                        Attacker = striker,
                        Target = victim,
                        Element = moveElement,
                        IsMelee = isMelee,
                        IsFinal = isFinal
                    });
                }

                for (int i = 0; i < pendingImpacts.Count;)
                {
                    PendingPkImpact imp = pendingImpacts[i];
                    if (elapsed < imp.At)
                    {
                        i++;
                        continue;
                    }
                    pendingImpacts.RemoveAt(i);
                    ApplyPkImpact(vfx, imp);
                    if (imp.Hit.TargetIsDefender) targetHpPctD = imp.Hit.TargetHpPctAfter;
                    else targetHpPctA = imp.Hit.TargetHpPctAfter;
                }

                ActivePkState.TimeLeft = Mathf.Max(0f, clashDuration - elapsed);
                ActivePkState.AttackerHpPct = Mathf.Lerp(ActivePkState.AttackerHpPct, targetHpPctA, dt * 12f);
                ActivePkState.DefenderHpPct = Mathf.Lerp(ActivePkState.DefenderHpPct, targetHpPctD, dt * 12f);
                actorA.SetPkHud(true, ActivePkState.AttackerHpPct, multA, atkHpCol);
                actorD.SetPkHud(true, ActivePkState.DefenderHpPct, multD, defHpCol);

                UpdateDualBladeClashAnimation(
                    elapsed,
                    clashBasePos,
                    clashObj.transform,
                    leftBladeObj.transform,
                    rightBladeObj.transform,
                    auraObj.transform,
                    leftBladeRenderer,
                    rightBladeRenderer,
                    auraRenderer,
                    vfx,
                    ref clashIntroImpactDone,
                    ref lastClashCycle);

                if (elapsed >= nextBladeSmokeAt)
                {
                    nextBladeSmokeAt = elapsed + 0.07f;
                    vfx.EmitBladeSmoke(leftBladeObj.transform, rightBladeObj.transform);
                }

                yield return null;
            }

            foreach (PendingPkImpact imp in pendingImpacts)
                ApplyPkImpact(vfx, imp);
            pendingImpacts.Clear();

            if (activePkClashObj == clashObj) activePkClashObj = null;
            Destroy(clashObj);
            actorA.SetPkHud(false);
            actorD.SetPkHud(false);

            ActivePkState.IsVictoryPhase = true;
            ActivePkState.TimeLeft = 3f;

            Vector3 winCenter = arenaCenter + new Vector3(0f, -0.1f, 0f);
            DragonActor loserActor = attackerWon ? actorD : actorA;
            DragonSpecies loserSp = attackerWon ? spDef : spAtk;
            DragonActor.GetElementVfxColors(loserSp.Element, out Color loserPrim, out Color loserSec);
            vfx.KnockOut(loserActor.VisualCenter, loserPrim, loserSec);
            DragonSfxPlayer.Instance?.PlayRoar(0.5f);

            if (attackerWon)
            {
                actorD.SetActorVisible(false);
                SetSpotlight(attacker.userId);
                FocusedDragonChanged?.Invoke(attacker);
                actorA.RefreshVisuals();
                actorA.MoveToPkCenter(winCenter, 1.5f);
                actorA.PlayGiftBurst();
                actorA.ShowFloatingText($"CHIẾN THẮNG +{expGained} EXP!", Color.yellow, 3.0f);
                vfx.VictoryBurst(winCenter + new Vector3(0f, 0.6f, 0f), spAtk.AuraColor);
            }
            else
            {
                actorA.SetActorVisible(false);
                SetSpotlight(defender.userId);
                FocusedDragonChanged?.Invoke(defender);
                actorD.RefreshVisuals();
                actorD.MoveToPkCenter(winCenter, 1.5f);
                actorD.PlayGiftBurst();
                actorD.ShowFloatingText(expGained > 0 ? $"PHÒNG THỦ THẮNG +{expGained} EXP!" : "PHÒNG THỦ THẮNG!", Color.cyan, 3.0f);
                vfx.VictoryBurst(winCenter + new Vector3(0f, 0.6f, 0f), spDef.AuraColor);
            }

            yield return new WaitForSeconds(3.0f);

            actorA.SetActorVisible(true);
            actorD.SetActorVisible(true);
            actorA.EndPkArena();
            actorD.EndPkArena();
            ActivePkState = null;
        }

        /// <summary>
        /// Picks and starts the attack animation for one PK hit. Returns seconds until the hit lands.
        /// Fast fights (many hits) use quick slashes/skills, slower fights alternate dash attacks and skills,
        /// and the final blow is always an ultimate with sky lightning.
        /// </summary>
        private float StartPkAttackMove(PkBattleVfx vfx, DragonActor striker, DragonActor victim, DragonSpecies sp,
            PkHitEvent hit, int hitIdx, bool isFinal, float hitStep, out DragonElement element, out bool isMelee)
        {
            element = sp.SecondaryElement.HasValue && UnityEngine.Random.value < 0.35f
                ? sp.SecondaryElement.Value
                : sp.Element;
            isMelee = false;

            if (isFinal)
            {
                striker.ShowFloatingText("TUYỆT KỸ!", Color.Lerp(sp.AuraColor, Color.white, 0.3f), 1.4f);
                DragonSfxPlayer.Instance?.PlayRoar(0.5f);
                float finisherDelay = vfx.CastFinisher(element, striker, victim);
                StartCoroutine(PlayDelayedSkillSfx(finisherDelay - 0.05f, DragonElement.Loi, 0.3f));
                return finisherDelay;
            }

            // Hits alternate between the two dragons (hitIdx 0, 2, 4... vs 1, 3, 5...),
            // so per-dragon strike index alternates dash and skill evenly for both sides.
            int dragonStrikeIdx = hitIdx / 2;
            bool canDash = hitStep >= 0.42f;
            bool useSkill = (dragonStrikeIdx % 2 == 1) || !canDash || (hit.IsAdvantage && UnityEngine.Random.value < 0.35f);

            if (useSkill)
            {
                if (UnityEngine.Random.value < 0.65f)
                    DragonSfxPlayer.Instance?.PlayElementSkill(element, hit.IsAdvantage ? 0.28f : 0.24f);
                return vfx.CastElementSkill(element, striker, victim, hit.IsAdvantage);
            }

            isMelee = true;
            return striker.PlayPkDashAttack(victim.transform.position, Mathf.Min(0.75f, hitStep * 0.92f));
        }

        private static System.Collections.IEnumerator PlayDelayedSkillSfx(float delay, DragonElement element, float volume)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            DragonSfxPlayer.Instance?.PlayElementSkill(element, volume);
        }

        private static void UpdateDualBladeClashAnimation(
            float elapsed,
            Vector3 basePos,
            Transform root,
            Transform leftBlade,
            Transform rightBlade,
            Transform aura,
            SpriteRenderer leftSr,
            SpriteRenderer rightSr,
            SpriteRenderer auraSr,
            PkBattleVfx vfx,
            ref bool introImpactDone,
            ref int lastClashCycle)
        {
            const float slashDuration = 0.22f;
            const float settleDuration = 0.36f;
            const float cyclePeriod = 1.35f;

            if (elapsed < slashDuration)
            {
                float t = Mathf.Clamp01(elapsed / slashDuration);
                float ease = t * t;
                float sepX = Mathf.Lerp(1.35f, 0f, ease);
                float sepY = Mathf.Lerp(0.75f, 0f, ease);
                float tilt = Mathf.Lerp(32f, 0f, ease);
                float scale = Mathf.Lerp(0.55f, 1.42f, ease);
                float alpha = Mathf.Clamp01(elapsed / 0.08f);

                root.position = basePos;
                root.rotation = Quaternion.identity;
                leftBlade.localPosition = new Vector3(-sepX, sepY, 0f);
                rightBlade.localPosition = new Vector3(sepX, sepY, 0f);
                leftBlade.localRotation = Quaternion.Euler(0f, 0f, tilt);
                rightBlade.localRotation = Quaternion.Euler(0f, 0f, -tilt);
                leftBlade.localScale = Vector3.one * scale;
                rightBlade.localScale = Vector3.one * scale;

                Color bladeCol = new(1f, 1f, 1f, alpha);
                leftSr.color = bladeCol;
                rightSr.color = bladeCol;
                aura.localScale = Vector3.one * Mathf.Lerp(0.6f, 2.2f, ease);
                auraSr.color = new Color(0.22f, 0.78f, 1f, 0.25f + 0.55f * ease);
                return;
            }

            if (!introImpactDone)
            {
                introImpactDone = true;
                vfx?.PlayBladeClashBurst(basePos, 1.35f);
            }

            if (elapsed < settleDuration)
            {
                float t = (elapsed - slashDuration) / (settleDuration - slashDuration);
                float rebound = Mathf.Sin(t * Mathf.PI) * 0.14f;
                float scale = Mathf.Lerp(1.42f, 1.18f, t) - rebound * 0.4f;
                float vib = Mathf.Sin(elapsed * 52f) * (1f - t) * 0.035f;

                root.position = basePos + new Vector3(vib, 0f, 0f);
                root.rotation = Quaternion.identity;
                leftBlade.localPosition = new Vector3(-rebound, rebound * 0.4f, 0f);
                rightBlade.localPosition = new Vector3(rebound, rebound * 0.4f, 0f);
                leftBlade.localRotation = Quaternion.Euler(0f, 0f, rebound * 28f);
                rightBlade.localRotation = Quaternion.Euler(0f, 0f, -rebound * 28f);
                leftBlade.localScale = Vector3.one * scale;
                rightBlade.localScale = Vector3.one * scale;

                leftSr.color = Color.white;
                rightSr.color = Color.white;
                aura.localScale = Vector3.one * (2.3f - t * 0.45f);
                auraSr.color = new Color(0.32f, 0.85f, 1f, Mathf.Lerp(0.85f, 0.48f, t));
                return;
            }

            float loopTime = elapsed - settleDuration;
            int cycleIdx = Mathf.FloorToInt(loopTime / cyclePeriod);
            float cycle = loopTime - cycleIdx * cyclePeriod;

            float parrySep = 0f;
            float parryTilt = 0f;
            float strikeBoost = 0f;
            float postStrikeVib = 0f;

            if (cycle >= 0.85f && cycle < 1.08f)
            {
                // Wind-up: blades draw apart slightly before striking together
                float w = (cycle - 0.85f) / 0.23f;
                float smooth = Mathf.Sin(w * Mathf.PI * 0.5f);
                parrySep = 0.15f * smooth;
                parryTilt = 7.5f * smooth;
            }
            else if (cycle >= 1.08f && cycle < 1.20f)
            {
                // Snap strike together
                float s = (cycle - 1.08f) / 0.12f;
                parrySep = 0.15f * (1f - s * s);
                parryTilt = 7.5f * (1f - s * s);
                strikeBoost = Mathf.Sin(s * Mathf.PI) * 0.14f;
                if (lastClashCycle != cycleIdx)
                {
                    lastClashCycle = cycleIdx;
                    vfx?.PlayBladeClashBurst(root.position, 0.72f);
                }
            }
            else if (cycle >= 1.20f)
            {
                float d = 1f - (cycle - 1.20f) / (cyclePeriod - 1.20f);
                postStrikeVib = Mathf.Sin(elapsed * 46f) * d * 0.018f;
            }

            float floatY = Mathf.Sin(elapsed * 3.2f) * 0.055f;
            float rootSway = Mathf.Sin(elapsed * 2.4f) * 3.5f;
            float counterTilt = Mathf.Sin(elapsed * 5.5f) * 2.5f;
            float baseScale = 1.16f + Mathf.Sin(elapsed * 7.5f) * 0.04f + strikeBoost;

            root.position = basePos + new Vector3(postStrikeVib, floatY, 0f);
            root.rotation = Quaternion.Euler(0f, 0f, rootSway);

            leftBlade.localPosition = new Vector3(-parrySep, parrySep * 0.35f, 0f);
            rightBlade.localPosition = new Vector3(parrySep, parrySep * 0.35f, 0f);
            leftBlade.localRotation = Quaternion.Euler(0f, 0f, parryTilt + counterTilt);
            rightBlade.localRotation = Quaternion.Euler(0f, 0f, -(parryTilt + counterTilt));
            leftBlade.localScale = Vector3.one * baseScale;
            rightBlade.localScale = Vector3.one * baseScale;

            float auraPulse = 1.75f + Mathf.Sin(elapsed * 6.5f) * 0.22f + strikeBoost * 2.2f;
            aura.localScale = Vector3.one * auraPulse;
            float auraAlpha = 0.42f + Mathf.Sin(elapsed * 6.5f) * 0.12f + strikeBoost * 2.4f;
            auraSr.color = new Color(0.24f, 0.78f, 1f, Mathf.Clamp01(auraAlpha));
        }

        private void ApplyPkImpact(PkBattleVfx vfx, PendingPkImpact imp)
        {
            if (imp.Attacker == null || imp.Target == null) return;
            DragonActor.GetElementVfxColors(imp.Element, out Color prim, out Color sec);
            float strength = imp.IsFinal ? 2.0f : imp.Hit.IsAdvantage ? 1.4f : 1f;

            DragonSfxPlayer.Instance?.PlayPkPunchRandom(imp.IsFinal ? 0.24f : 0.2f);
            Vector3 hitPos = imp.Target.VisualCenter;
            if (imp.IsMelee)
                vfx.ClawSlash(hitPos, imp.Attacker.FacingRight, sec, Mathf.Clamp(imp.Target.VisualScale * 0.8f, 1f, 1.8f));
            vfx.HitImpact(hitPos, prim, strength);

            imp.Target.PlayPkHitReact(imp.Attacker.transform.position, strength, Color.Lerp(prim, Color.white, 0.55f));
            imp.Target.SpawnPkDamagePopup(imp.Hit.Damage, imp.Hit.IsAdvantage);
        }

        private void QueueVipGiftVoice(string userId, string nickname, string dragonName, string giftName, int diamonds)
        {
            if (pendingGiftVoices.TryGetValue(userId, out PendingGiftVoice existing))
            {
                existing.ExpiresAt = Time.unscaledTime + 2.2f;
                if (diamonds > existing.Diamonds)
                {
                    existing.Diamonds = diamonds;
                    existing.GiftName = giftName;
                    existing.DragonName = dragonName;
                }
                return;
            }

            pendingGiftVoices[userId] = new PendingGiftVoice
            {
                Nickname = nickname,
                DragonName = dragonName,
                GiftName = giftName,
                Diamonds = diamonds,
                ExpiresAt = Time.unscaledTime + 2.2f
            };
        }

        private void QueueBossBuffVoice(string userId, string nickname, string dragonName, int addPct, int totalPct)
        {
            if (pendingBossBuffVoices.TryGetValue(userId, out PendingBossBuffVoice existing))
            {
                existing.ExpiresAt = Time.unscaledTime + 1.8f;
                existing.AddedPct += addPct;
                existing.TotalPct = totalPct;
                return;
            }
            pendingBossBuffVoices[userId] = new PendingBossBuffVoice
            {
                Nickname = nickname,
                DragonName = dragonName,
                AddedPct = addPct,
                TotalPct = totalPct,
                ExpiresAt = Time.unscaledTime + 1.8f
            };
        }

        private void QueueLevelUpVoice(string userId, string nickname, string dragonName, int level)
        {
            if (pendingLevelUpVoices.TryGetValue(userId, out PendingLevelUpVoice existing))
            {
                existing.ExpiresAt = Time.unscaledTime + 2.2f;
                existing.Level = level;
                existing.Nickname = nickname;
                existing.DragonName = dragonName;
                return;
            }

            pendingLevelUpVoices[userId] = new PendingLevelUpVoice
            {
                Nickname = nickname,
                DragonName = dragonName,
                Level = level,
                ExpiresAt = Time.unscaledTime + 2.2f
            };
        }

        private void FlushPendingGiftVoices()
        {
            if (pendingBossBuffVoices.Count > 0)
            {
                List<string> readyBuff = null;
                foreach (KeyValuePair<string, PendingBossBuffVoice> pair in pendingBossBuffVoices)
                {
                    if (Time.unscaledTime >= pair.Value.ExpiresAt)
                    {
                        readyBuff ??= new List<string>();
                        readyBuff.Add(pair.Key);
                    }
                }
                if (readyBuff != null)
                {
                    foreach (string key in readyBuff)
                    {
                        PendingBossBuffVoice b = pendingBossBuffVoices[key];
                        pendingBossBuffVoices.Remove(key);
                        string spoken = DragonNameFilter.SpeakableName(b.Nickname);
                        DragonVoicePlayer.Instance?.Say($"{b.DragonName} của {spoken} đã cắn Long Tức Đan", true);
                    }
                }
            }

            if (pendingGiftVoices.Count > 0)
            {
                List<string> ready = null;
                foreach (KeyValuePair<string, PendingGiftVoice> pair in pendingGiftVoices)
                {
                    if (Time.unscaledTime >= pair.Value.ExpiresAt)
                    {
                        ready ??= new List<string>();
                        ready.Add(pair.Key);
                    }
                }
                if (ready != null)
                {
                    foreach (string key in ready)
                    {
                        PendingGiftVoice v = pendingGiftVoices[key];
                        pendingGiftVoices.Remove(key);
                        pendingLevelUpVoices.Remove(key);
                        string spokenVipOwner = DragonNameFilter.SpeakableName(v.Nickname);
                        string giftMention = string.IsNullOrWhiteSpace(v.GiftName) ? "thịt rồng thượng hạng" : v.GiftName;
                        string[] vipLines =
                        {
                            $"Cảm ơn {spokenVipOwner} đã buff {giftMention}! {v.DragonName} thực lực tăng mạnh!",
                            $"Quá đẳng cấp {spokenVipOwner} ơi! Nhờ {giftMention} mà {v.DragonName} thực lực tăng mạnh, chuẩn bị càn quét!",
                            $"{spokenVipOwner} vừa gửi {giftMention}! {v.DragonName} thực lực tăng mạnh, đối thủ tới công chuyện rồi!",
                            $"Cảm ơn cao thủ {spokenVipOwner} với phần {giftMention}! {v.DragonName} thực lực tăng mạnh, gầm vang trời đất!",
                            $"Đỉnh quá {spokenVipOwner} ơi! {v.DragonName} vừa nhận {giftMention}, thực lực tăng mạnh không đối thủ!",
                            $"{spokenVipOwner} tiếp tế {giftMention}! {v.DragonName} thực lực tăng mạnh, chuẩn bị làm gỏi cả bản đồ!"
                        };
                        string chosen = PickNonRepeatingVoice("vip", vipLines);
                        DragonVoicePlayer.Instance?.Say(chosen, true);
                    }
                }
            }

            if (pendingLevelUpVoices.Count > 0)
            {
                List<string> readyLv = null;
                foreach (KeyValuePair<string, PendingLevelUpVoice> pair in pendingLevelUpVoices)
                {
                    if (Time.unscaledTime >= pair.Value.ExpiresAt)
                    {
                        readyLv ??= new List<string>();
                        readyLv.Add(pair.Key);
                    }
                }
                if (readyLv != null)
                {
                    foreach (string key in readyLv)
                    {
                        PendingLevelUpVoice lv = pendingLevelUpVoices[key];
                        pendingLevelUpVoices.Remove(key);
                        if (pendingGiftVoices.ContainsKey(key)) continue;
                        string spokenLvOwner = DragonNameFilter.SpeakableName(lv.Nickname);
                        string[] levelUpLines =
                        {
                            $"Chúc mừng {spokenLvOwner}! {lv.DragonName} vừa lên cấp {lv.Level} rồi!",
                            $"Quá đỉnh {spokenLvOwner} ơi! {lv.DragonName} chính thức đạt cấp {lv.Level}!",
                            $"Ting ting! {lv.DragonName} của {spokenLvOwner} vừa cán mốc cấp {lv.Level}, chiến lực tăng vù vù!",
                            $"Hoan hô {spokenLvOwner}! {lv.DragonName} lên cấp {lv.Level}, chuẩn bị làm gỏi cả bản đồ!",
                            $"Ngon luôn {spokenLvOwner} ơi! {lv.DragonName} vừa thăng lên cấp {lv.Level}, uy lực ngày càng khét!",
                            $"Cháy quá {spokenLvOwner}! {lv.DragonName} lên cấp {lv.Level} nhẹ tênh, sẵn sàng cân kèo P K!"
                        };
                        DragonVoicePlayer.Instance?.Say(PickNonRepeatingVoice("levelup", levelUpLines), false);
                    }
                }
            }
        }

        private void UpdateCameraDragonArea()
        {
            if (cameraController == null || actors.Count == 0) return;
            bool first = true;
            Vector3 min = Vector3.zero, max = Vector3.zero;
            foreach (DragonActor actor in actors.Values)
            {
                if (actor == null) continue;
                Vector3 p = actor.transform.position;
                if (first)
                {
                    min = max = p;
                    first = false;
                }
                else
                {
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
            }
            if (!first)
            {
                Vector3 center = (min + max) * 0.5f;
                cameraController.SetDragonArea(center, max.x - min.x, max.y - min.y);
            }
        }

        private DragonActor SpawnActor(DragonPlayerData data)
        {
            if (actors.TryGetValue(data.userId, out DragonActor existing)) return existing;

            int slot = order.Count;
            order.Add(data.userId);
            Vector3 pos = mapBuilder != null ? mapBuilder.GetSlotPosition(slot) : Vector3.zero;
            if (mapBuilder?.Terrain != null)
            {
                if (!mapBuilder.Terrain.IsWalkable(new Vector2(pos.x, pos.y)) &&
                    mapBuilder.Terrain.GetRandomWalkablePosition(out Vector2 walkablePos))
                {
                    pos = new Vector3(walkablePos.x, walkablePos.y, 0f);
                }
                else
                {
                    Vector2 clamped = mapBuilder.Terrain.ClampAndPushOutOfBlocked(new Vector2(pos.x, pos.y));
                    pos = new Vector3(clamped.x, clamped.y, 0f);
                }
            }
            Rect bounds = mapBuilder != null ? mapBuilder.WorldBounds : new Rect(-30f, -20f, 60f, 40f);

            GameObject go = new($"Dragon_{data.userId}");
            go.transform.SetParent(transform, false);
            DragonActor actor = go.AddComponent<DragonActor>();
            actor.Initialize(data, pos, bounds);
            actor.SetMapTerrain(mapBuilder?.Terrain);
            actors[data.userId] = actor;
            return actor;
        }
    }

    public sealed class PkUiState
    {
        public DragonPlayerData Attacker;
        public DragonPlayerData Defender;
        public float AttackerHpPct;
        public float DefenderHpPct;
        public bool AttackerWon;
        public int ExpGained;
        public float MultA;
        public float MultD;
        public float TimeLeft;
        public bool IsVictoryPhase;
    }

    internal sealed class ArenaTask
    {
        public string EvolutionUserId;
        public PkMatchRequest PkRequest;
        public bool IsBossRaid;
    }

    public sealed class BossUiState
    {
        public string BossName;
        public DragonElement BossElement;
        public long CurrentHp;
        public long MaxHp;
        public float RagePct;
        public float RageFlashUntil;
        public bool IsRageFlashing => Time.unscaledTime < RageFlashUntil;
        public bool IsVictoryPhase;
        public bool HonorSpotlightActive;
        public int ActiveHonorSlot;
        public float VictoryTimeLeft;
        public bool TwoDistinctHeroes;
        public string Top1Nickname;
        public string Top1Summary;
        public string KillerNickname;
        public string KillerSummary;
        public readonly List<BossDamageEntry> TopDamagers = new();
    }

    public struct BossDamageEntry
    {
        public string UserId;
        public string Nickname;
        public string SpeciesId;
        public int Level;
        public long Damage;
        public float SharePct;
    }

    internal struct PendingBossImpact
    {
        public float At;
        public string UserId;
        public Vector3 AttackerPos;
        public DragonElement Element;
        public int Damage;
        public bool IsAdvantage;
        public bool ShowVfxImpact;
    }

    internal sealed class PkMatchRequest
    {
        public DragonPlayerData Attacker;
        public DragonPlayerData Defender;
        public DragonActor ActorA;
        public DragonActor ActorD;
        public bool AttackerWon;
        public int ExpGained;
        public float EndHpPctA;
        public float EndHpPctD;
        public float MultA;
        public float MultD;
        public List<PkHitEvent> Hits;
    }

    internal struct PkHitEvent
    {
        public bool TargetIsDefender;
        public int Damage;
        public float TargetHpPctAfter;
        public bool IsAdvantage;
    }

    internal struct PendingPkImpact
    {
        public float At;
        public PkHitEvent Hit;
        public DragonActor Attacker;
        public DragonActor Target;
        public DragonElement Element;
        public bool IsMelee;
        public bool IsFinal;
    }

    internal sealed class PendingGiftVoice
    {
        public string Nickname;
        public string DragonName;
        public string GiftName;
        public int Diamonds;
        public float ExpiresAt;
    }

    internal sealed class PendingLevelUpVoice
    {
        public string Nickname;
        public string DragonName;
        public int Level;
        public float ExpiresAt;
    }

    internal sealed class PendingBossBuffVoice
    {
        public string Nickname;
        public string DragonName;
        public int AddedPct;
        public int TotalPct;
        public float ExpiresAt;
    }
}

