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
        private float nextWelcomeVoiceAt;

        public event Action<string, Color> FeedMessage;
        public event Action<string> BannerMessage;
        public event Action<DragonPlayerData> FocusedDragonChanged;

        public int Count => players.Count;
        public bool IsEvolutionBusy => isArenaRunning || arenaQueue.Count > 0 || isEvolutionRunning || isPkRunning;
        public PkUiState ActivePkState { get; private set; }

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

            foreach (DragonPlayerData saved in DragonPersistence.LoadAll())
            {
                if (string.IsNullOrWhiteSpace(saved.userId)) continue;
                players[saved.userId] = saved;
                SpawnActor(saved);
            }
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
            if (singleFocusSpotlightActive && !isEvolutionRunning && !isPkRunning && Time.unscaledTime >= singleFocusSpotlightUntil)
            {
                singleFocusSpotlightActive = false;
                ClearSpotlight();
            }

            if (focusedOrderIds.Count > 0 && !isEvolutionRunning && !isPkRunning && Time.unscaledTime >= focusedOrderUntil)
            {
                ClearFocusedOrder();
            }

            if (spotlightOverlay != null)
            {
                bool showOverlay = isEvolutionRunning || isPkRunning || singleFocusSpotlightActive;
                float targetAlpha = showOverlay ? 0.68f : 0f;
                Color c = spotlightOverlay.color;
                c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 5f);
                spotlightOverlay.color = c;
            }
            if (Time.unscaledTime >= nextSkDecayAt)
            {
                nextSkDecayAt = Time.unscaledTime + 60f;
                TickSkDecay();
            }

            if (Time.unscaledTime >= nextSaveAt)
            {
                nextSaveAt = Time.unscaledTime + 30f;
                DragonPersistence.SaveAll(players.Values);
            }

            FlushPendingGiftVoices();
            UpdateCameraDragonArea();
            TryPlayIdleTipVoice();

            bool camBusy = cameraController != null && (cameraController.IsInWideRest || cameraController.IsWideRestDue || cameraController.IsFocused);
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
                DragonPersistence.SaveAll(players.Values);
                CheckTop5Overtake();
            }
        }

        public IEnumerable<DragonPlayerData> GetTopDragons(int count = 5)
        {
            return players.Values
                .Where(d => d != null && actors.TryGetValue(d.userId, out DragonActor actor) && actor != null && actor.gameObject.activeInHierarchy)
                .OrderByDescending(d => d.level)
                .ThenByDescending(d => DragonCatalog.GetEffectiveAtk(d))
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
                "Gõ chấm than nhận rồng để nhận rồng miễn phí, được đổi 3 lần trước cấp 10!",
                "Rồng hiếm song hệ cực mạnh, quay trúng sẽ được vinh danh toàn server!",
                "Gõ chấm than P K kèm tên để tỷ thí! Khắc hệ tăng thêm 25 phần trăm sát thương!",
                "Sức khỏe vượt 100, 150, 200 sẽ tăng tới 40 phần trăm công và được đánh trước!",
                "Chạm mốc đột phá, gửi thịt cao cấp để mở cấp và tiến hóa!",
                "Lạc mất rồng? Gõ chấm than tìm rồng để camera tìm lại ngay!",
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
                "Chào mừng mọi người đến với Long Tộc Đại Chiến! Sân chơi không dành cho người yếu tim, gõ chấm than nhận rồng thử vận may ngay!",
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
        }

        public void ResetAllGame()
        {
            StopAllCoroutines();
            isArenaRunning = false;
            isEvolutionRunning = false;
            isPkRunning = false;
            ActivePkState = null;
            singleFocusSpotlightActive = false;
            DragonSfxPlayer.Instance?.StopPkClashLoop();

            arenaQueue.Clear();
            pendingGiftVoices.Clear();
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
                    sk = 100,
                    freeSwapsUsed = 0,
                    unlockedCap = 5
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

        private void HandleLike(TikTokEvent ev)
        {
            if (string.IsNullOrWhiteSpace(ev.userId)) return;
            if (!players.TryGetValue(ev.userId, out DragonPlayerData d)) return;
            if (Time.unscaledTime - d.LastLikeRewardAt < 5f) return;
            d.LastLikeRewardAt = Time.unscaledTime;

            int likes = Mathf.Max(1, ev.likeCount);
            int gainSk = Mathf.Clamp(likes / 10, 1, 5);
            int gainExp = Mathf.Clamp(likes / 2, 2, 25);
            d.sk += gainSk;
            DragonCatalog.ApplyExp(d, gainExp, out _, out _);

            if (actors.TryGetValue(d.userId, out DragonActor actor))
            {
                actor.RefreshVisuals();
                actor.ShowFloatingText($"+{gainSk} SK (Tim)", new Color(1f, 0.55f, 0.78f), 1.8f);
            }
            CheckTop5Overtake();
        }

        private void HandleFollow(TikTokEvent ev)
        {
            if (string.IsNullOrWhiteSpace(ev.userId)) return;
            DragonPlayerData d = EnsureDragon(ev, out bool createdNow);
            if (Time.unscaledTime - d.LastFollowRewardAt < 120f) return;
            d.LastFollowRewardAt = Time.unscaledTime;

            d.sk += 15;
            DragonCatalog.ApplyExp(d, 40, out _, out _);
            if (actors.TryGetValue(d.userId, out DragonActor actor))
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

            d.sk += 20;
            DragonCatalog.ApplyExp(d, 60, out _, out _);
            if (actors.TryGetValue(d.userId, out DragonActor actor))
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
                        $"Chào mừng {spokenName} vào Long Tộc! Gõ chấm than nhận rồng để rước bé rồng miễn phí nha!",
                        $"Hello {spokenName}! Vào chơi Long Tộc Đại Chiến đi, gõ chấm than nhận rồng là có ngay chiến hữu!",
                        $"Ơ kìa {spokenName} mới ghé chơi! Gõ chấm than nhận rồng để thử vận may săn rồng song hệ nhé!",
                        $"Hoan hô {spokenName} gia nhập đấu trường rồng! Gõ chấm than nhận rồng để bắt đầu cày cấp ngay nào!",
                        $"Chào {spokenName} nhé! Đấu trường đang nóng lắm rồi, gõ chấm than nhận rồng tham chiến thôi!",
                        $"Mừng {spokenName} tới thăm Long Tộc! Nhanh tay gõ chấm than nhận rồng kẻo lỡ kèo P K nha!"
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
            string raw = ev.comment.Trim();
            string lower = raw.ToLowerInvariant();

            if (lower.StartsWith("!nhanrong"))
            {
                CmdClaimDragon(ev);
            }
            else if (lower.StartsWith("!doirong"))
            {
                CmdSwapDragon(ev);
            }
            else if (lower.StartsWith("!timrong"))
            {
                CmdFindDragon(ev);
            }
            else if (lower.StartsWith("!pk"))
            {
                string targetQuery = raw.Length > 3 ? raw[3..].Trim().TrimStart('@') : string.Empty;
                CmdPk(ev, targetQuery);
            }
        }

        private void CmdFindDragon(TikTokEvent ev)
        {
            if (!players.TryGetValue(ev.userId, out DragonPlayerData d) ||
                !actors.TryGetValue(d.userId, out DragonActor actor) || actor == null)
            {
                string who = string.IsNullOrWhiteSpace(ev.nickname) ? ev.uniqueId : ev.nickname;
                FeedMessage?.Invoke($"{who}: Bạn chưa có rồng! Gõ !nhanrong để nhận rồng.", Color.yellow);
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
                FocusDragon(d, actor, Vector3.zero, 4.5f, 4.5f);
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
                sk = 100,
                freeSwapsUsed = 0,
                unlockedCap = 5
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

            if (d.level < DragonCatalog.FreeSwapLevelLimit && d.freeSwapsUsed < DragonCatalog.MaxFreeSwaps)
            {
                DragonSpecies nextSp = DragonCatalog.PickRandomSpecies(d.speciesId);
                d.speciesId = nextSp.Id;
                d.freeSwapsUsed++;
                d.PendingPaidSwap = false;
                if (actors.TryGetValue(d.userId, out DragonActor actor))
                {
                    actor.RefreshVisuals();
                    actor.PlayGiftBurst();
                    actor.ShowFloatingText($"ĐỔI: {nextSp.Name}!", nextSp.AuraColor);
                    if (!IsEvolutionBusy)
                        FocusDragon(d, actor, Vector3.zero, 3f, 4.8f);
                }
                FocusedDragonChanged?.Invoke(d);
                DragonPersistence.SaveAll(players.Values);
                int left = DragonCatalog.MaxFreeSwaps - d.freeSwapsUsed;
                FeedMessage?.Invoke($"{d.nickname} đổi sang {nextSp.Name} (còn {left} lượt free)", nextSp.AuraColor);
                AnnounceIfDualElement(d, nextSp);
            }
            else
            {
                d.PendingPaidSwap = true;
                FocusedDragonChanged?.Invoke(d);
                FeedMessage?.Invoke($"{d.nickname}: Đã khóa đổi free (Lv.10+/hết lượt). Tặng quà >=99 xu để Đổi Giống!", Color.yellow);
                if (actors.TryGetValue(d.userId, out DragonActor actor))
                    actor.ShowFloatingText("Cần Quà Đổi Giống!", Color.yellow);
            }
        }

        public void HandleGift(TikTokEvent ev)
        {
            if (string.IsNullOrWhiteSpace(ev.userId)) return;
            lastLiveEventTime = Time.unscaledTime;
            lastGiftTime = Time.unscaledTime;
            DragonPlayerData d = EnsureDragon(ev, out _);
            int diamonds = Mathf.Max(1, ev.diamondCount * Mathf.Max(1, ev.repeatCount));

            int addedSk = Mathf.Max(5, diamonds * 2);
            int addedExp = diamonds * 15;
            d.sk += addedSk;

            // Check Paid Swap (>= 99 diamonds when PendingPaidSwap or gift name requests swap)
            string giftLower = (ev.giftName ?? string.Empty).ToLowerInvariant();
            bool isSwapGift = diamonds >= DragonCatalog.SwapGiftMinDiamonds &&
                              (d.PendingPaidSwap || giftLower.Contains("doi") || giftLower.Contains("đổi"));

            if (isSwapGift)
            {
                int keptExp = Mathf.RoundToInt(d.totalExpEarned * 0.5f);
                DragonSpecies nextSp = DragonCatalog.PickRandomSpecies(d.speciesId);
                d.speciesId = nextSp.Id;
                d.PendingPaidSwap = false;
                DragonCatalog.RecalculateFromKeptTotalExp(d, keptExp);
                BannerMessage?.Invoke($"ĐỔI GIỐNG! {d.nickname} hóa thân {nextSp.Name} (giữ 50% EXP -> Lv.{d.level})");
                FeedMessage?.Invoke($"{d.nickname} đổi giống -> {nextSp.Name} (Lv.{d.level})", nextSp.AuraColor);
                AnnounceIfDualElement(d, nextSp);
            }

            // Check Breakthrough (5 lvls <10, 2 lvls <20, 1 lvl >=20)
            bool didBreakthrough = false;
            if (d.level >= d.unlockedCap && diamonds >= DragonCatalog.BreakthroughGiftMinDiamonds)
            {
                didBreakthrough = true;
                d.unlockedCap = DragonCatalog.GetNextCap(d.unlockedCap);
                DragonCatalog.GetBreakthroughBonus(d.unlockedCap, out int btHp, out int btAtk);
                d.breakthroughHp += btHp;
                d.breakthroughAtk += btAtk;
                BannerMessage?.Invoke($"ĐỘT PHÁ CẢNH GIỚI! {d.nickname} mở khóa Lv.{d.unlockedCap} (+{btHp} HP | +{btAtk} ATK)");
                FeedMessage?.Invoke($"{d.nickname} ĐỘT PHÁ thành công! Mở giới hạn Lv.{d.unlockedCap}", new Color(1f, 0.8f, 0.2f));
            }

            // Check VIP Food (>= 100 diamonds)
            if (diamonds >= DragonCatalog.VipFoodMinDiamonds)
            {
                d.bonusHp += 500;
                d.bonusAtk += 80;
                FeedMessage?.Invoke($"{d.nickname} ăn Thức Ăn VIP (+500 HP | +80 ATK vĩnh viễn)", new Color(1f, 0.55f, 0.9f));
                DragonSpecies vipSp = DragonCatalog.GetSpecies(d.speciesId);
                string giftLabel = string.IsNullOrWhiteSpace(ev.giftName) ? "quà VIP" : ev.giftName;
                QueueVipGiftVoice(d.userId, d.nickname, vipSp.Name, giftLabel, diamonds);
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
                    string giftLabel = string.IsNullOrWhiteSpace(ev.giftName) ? "thịt" : ev.giftName;
                    string spokenNormalOwner = DragonNameFilter.SpeakableName(d.nickname);
                    string[] normalLines =
                    {
                        $"Cảm ơn {spokenNormalOwner} đã cho {normalSp.Name} ăn {giftLabel}, có thực mới vực được đạo!",
                        $"{spokenNormalOwner} vừa tiếp tế {giftLabel} cho {normalSp.Name}, đỡ đói rồi nha!",
                        $"Nhờ {giftLabel} của {spokenNormalOwner} mà {normalSp.Name} lại có sức bay tiếp!",
                        $"{normalSp.Name} vừa nhai rộp rộp món {giftLabel} từ {spokenNormalOwner}, ngon hết nước chấm!",
                        $"Món {giftLabel} của {spokenNormalOwner} tiếp sức quá chuẩn, {normalSp.Name} cảm ơn nha!",
                        $"{spokenNormalOwner} gửi nhẹ {giftLabel}, {normalSp.Name} lắc đuôi cảm ơn rối rít!",
                        $"Có thêm {giftLabel} từ {spokenNormalOwner}, {normalSp.Name} chuẩn bị vươn vai lớn nhanh như thổi!",
                        $"Chủ nhân {spokenNormalOwner} chu đáo quá, {normalSp.Name} lại có {giftLabel} lót dạ rồi!"
                    };
                    DragonVoicePlayer.Instance?.SayLow(PickNonRepeatingVoice("normal_gift", normalLines));
                }
            }

            DragonCatalog.ApplyExp(d, addedExp, out bool leveledUp, out bool hitCap);
            if (leveledUp)
            {
                DragonEvolutionStage stage = DragonCatalog.GetEvolutionStage(d.level);
                FeedMessage?.Invoke($"{d.nickname} lên Lv.{d.level} ({DragonCatalog.StageName(stage)})!", Color.green);
                if (!didBreakthrough && d.level >= 10)
                {
                    DragonSpecies lvSp = DragonCatalog.GetSpecies(d.speciesId);
                    string spokenLvOwner = DragonNameFilter.SpeakableName(d.nickname);
                    string[] levelUpLines =
                    {
                        $"Chúc mừng {spokenLvOwner}! {lvSp.Name} vừa lên cấp {d.level} rồi!",
                        $"Quá đỉnh {spokenLvOwner} ơi! {lvSp.Name} chính thức đạt cấp {d.level}!",
                        $"Ting ting! {lvSp.Name} của {spokenLvOwner} vừa cán mốc cấp {d.level}, chiến lực tăng vù vù!",
                        $"Hoan hô {spokenLvOwner}! {lvSp.Name} lên cấp {d.level}, chuẩn bị làm gỏi cả bản đồ!",
                        $"Ngon luôn {spokenLvOwner} ơi! {lvSp.Name} vừa thăng lên cấp {d.level}, uy lực ngày càng khét!",
                        $"Cháy quá {spokenLvOwner}! {lvSp.Name} lên cấp {d.level} nhẹ tênh, sẵn sàng cân kèo P K!"
                    };
                    DragonVoicePlayer.Instance?.Say(PickNonRepeatingVoice("levelup", levelUpLines), false);
                }
            }
            if (hitCap)
            {
                FeedMessage?.Invoke($"{d.nickname} chạm trần Lv.{d.unlockedCap}! Cần Quà Đột Phá (>=50 xu).", Color.yellow);
            }

            bool evolved = didBreakthrough;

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
                    actor.ShowFloatingText($"+{addedSk} SK  +{addedExp} EXP", new Color(0.4f, 1f, 0.7f));
                    if (!IsEvolutionBusy && diamonds >= 50 && Time.unscaledTime >= nextGiftFocusAt)
                    {
                        nextGiftFocusAt = Time.unscaledTime + 12f;
                        FocusDragon(d, actor, Vector3.zero, 4.0f, 4.8f);
                    }
                }
            }

            if (diamonds >= 50 && !isSwapGift)
                BannerMessage?.Invoke($"{d.nickname} tặng {ev.giftName} (+{addedSk} SK | SK: {d.sk})");

            if (!IsEvolutionBusy)
                FocusedDragonChanged?.Invoke(d);
            DragonPersistence.SaveAll(players.Values);
            CheckTop5Overtake();
        }

        private void AnnounceIfDualElement(DragonPlayerData d, DragonSpecies sp)
        {
            if (d == null || sp == null || !sp.IsDualElement) return;
            string els = DragonCatalog.FormatElements(sp);
            BannerMessage?.Invoke($"RỒNG HIẾM SONG HỆ! {DragonNameFilter.MaskBanned(d.nickname)} triệu hồi {sp.Name} [{els}]!");
            DragonVoicePlayer.Instance?.Say(
                $"Xin chúc mừng {DragonNameFilter.SpeakableName(d.nickname)} nhân phẩm cực đỉnh! Đã nhận được rồng hiếm song hệ {sp.Name}, mang sức mạnh {els}!", true);
        }

        private void EnqueueEvolution(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return;
            foreach (ArenaTask t in arenaQueue)
                if (t.EvolutionUserId == userId) return;
            arenaQueue.Enqueue(new ArenaTask { EvolutionUserId = userId });
            if (!isArenaRunning)
                StartCoroutine(ProcessArenaQueue());
        }

        private void FocusDragon(DragonPlayerData d, DragonActor actor, Vector3 offset, float duration, float orthoSize = 4.8f)
        {
            if (actor == null) return;
            cameraController?.FocusOn(actor.transform, offset, duration, orthoSize);
            if (d != null)
                SetFocusedOrder(duration, d.userId);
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
                ArenaTask task = arenaQueue.Dequeue();
                if (!string.IsNullOrEmpty(task.EvolutionUserId))
                {
                    if (!actors.TryGetValue(task.EvolutionUserId, out DragonActor actor) || actor == null) continue;
                    isEvolutionRunning = true;
                    if (players.TryGetValue(task.EvolutionUserId, out DragonPlayerData d))
                    {
                        FocusedDragonChanged?.Invoke(d);
                        DragonSpecies sp = DragonCatalog.GetSpecies(d.speciesId);
                        DragonVoicePlayer.Instance?.InterruptAndSay(
                            $"Chúc mừng người chơi {DragonNameFilter.SpeakableName(d.nickname)}, {sp.Name} đã đột phá cấp {d.level}!");
                    }

                    SetSpotlight(task.EvolutionUserId);
                    FocusDragon(null, actor, new Vector3(0f, 1.15f, 0f), 4.5f, 4.5f);
                    SetFocusedOrder(4.5f, task.EvolutionUserId);
                    actor.PlayEvolutionVfx();
                    yield return new WaitForSeconds(4.3f);
                    isEvolutionRunning = false;
                }
                else if (task.PkRequest != null)
                {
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
            }
            ClearSpotlight();
            isArenaRunning = false;
        }

        private void CmdPk(TikTokEvent ev, string targetQuery)
        {
            if (!players.TryGetValue(ev.userId, out DragonPlayerData attacker))
            {
                FeedMessage?.Invoke($"{ev.nickname}: Hãy gõ !nhanrong trước khi PK!", Color.yellow);
                return;
            }

            if (attacker.sk < DragonCatalog.PkSkCost)
            {
                FeedMessage?.Invoke($"{attacker.nickname}: Rồng đang Kiệt sức (SK {attacker.sk} < 10), cần tặng quà hồi SK!", Color.red);
                return;
            }

            float sinceLast = Time.unscaledTime - attacker.LastPkTime;
            if (sinceLast < DragonCatalog.PkCooldownSeconds)
            {
                int wait = Mathf.CeilToInt(DragonCatalog.PkCooldownSeconds - sinceLast);
                FeedMessage?.Invoke($"{attacker.nickname}: PK hồi chiêu ({wait}s nữa)!", Color.yellow);
                return;
            }

            DragonPlayerData defender = FindOpponent(attacker, targetQuery);
            if (defender == null)
            {
                FeedMessage?.Invoke($"{attacker.nickname}: Không tìm thấy đối thủ '{targetQuery}'!", Color.yellow);
                return;
            }

            ExecutePk(attacker, defender);
        }

        public void TriggerDemoPk()
        {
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

        private DragonPlayerData GetRandomOpponent(DragonPlayerData attacker)
        {
            if (attacker == null) return null;
            List<DragonPlayerData> sameLevel = players.Values
                .Where(p => p.userId != attacker.userId && p.level == attacker.level)
                .ToList();
            if (sameLevel.Count > 0)
                return sameLevel[UnityEngine.Random.Range(0, sameLevel.Count)];
            return GetRandomDragon(attacker.userId);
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

        private void ExecutePk(DragonPlayerData attacker, DragonPlayerData defender)
        {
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
                if (!(attacker.level > 10 && defender.level < 10))
                {
                    expGained = 50 + defender.level * 15;
                    if (attacker.level < defender.level) expGained = Mathf.RoundToInt(expGained * 1.5f);
                    DragonCatalog.ApplyExp(attacker, expGained, out _, out _);
                }
            }
            else
            {
                attacker.losses++;
                defender.wins++;
                attacker.sk = Mathf.Max(0, attacker.sk - DragonCatalog.PkLoseExtraSkPenalty);
                if (!(defender.level > 10 && attacker.level < 10))
                {
                    expGained = 50 + attacker.level * 15;
                    if (defender.level < attacker.level) expGained = Mathf.RoundToInt(expGained * 1.5f);
                    DragonCatalog.ApplyExp(defender, expGained, out _, out _);
                }
            }

            if (actors.TryGetValue(attacker.userId, out DragonActor actorA) &&
                actors.TryGetValue(defender.userId, out DragonActor actorD))
            {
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
            float maxScale = Mathf.Max(
                1.2f + Mathf.Min(Mathf.Max(0, attacker.level - 1), 40) * 0.06f,
                1.2f + Mathf.Min(Mathf.Max(0, defender.level - 1), 40) * 0.06f);
            float sideOffset = 1.85f + 0.35f * maxScale;
            Vector3 leftPos = arenaCenter + new Vector3(-sideOffset, -0.25f, 0f);
            Vector3 rightPos = arenaCenter + new Vector3(sideOffset, -0.25f, 0f);

            float aspect = Camera.main != null ? Camera.main.aspect : 0.5625f;
            float halfSpanX = sideOffset + 1.45f * maxScale;
            float requiredOrtho = Mathf.Max(7.2f, halfSpanX / Mathf.Max(0.4f, aspect));

            cameraController?.FocusOn(arenaCenter, 10.5f, requiredOrtho);
            actorA.SetPkArenaPose(leftPos, true, 10.2f);
            actorD.SetPkArenaPose(rightPos, false, 10.2f);

            GameObject clashObj = new("PkClashIcon");
            clashObj.transform.position = arenaCenter + new Vector3(0f, 0.45f, -0.1f);
            SpriteRenderer clashRenderer = clashObj.AddComponent<SpriteRenderer>();
            clashRenderer.sprite = DragonSpriteLibrary.GetClashIconSprite();
            clashRenderer.sortingOrder = 135;
            DragonSfxPlayer.Instance?.PlayPkIcon(0.9f);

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
                TimeLeft = 7f,
                IsVictoryPhase = false
            };

            const float clashDuration = 7.0f;
            float elapsed = 0f;
            int hitCount = hits != null ? hits.Count : 0;
            int nextHitIdx = 0;
            float hitSpan = clashDuration - 0.9f;
            float hitStep = hitCount > 1 ? hitSpan / (hitCount - 1) : 1f;
            float nextHitAt = hitCount == 1 ? clashDuration * 0.5f : 0.45f;
            float targetHpPctA = 1f;
            float targetHpPctD = 1f;
            bool pkVoiceTriggered = false;
            Color atkHpCol = new(0.25f, 0.92f, 0.45f);
            Color defHpCol = new(1f, 0.35f, 0.35f);
            actorA.SetPkHud(true, 1f, multA, atkHpCol);
            actorD.SetPkHud(true, 1f, multD, defHpCol);
            DragonSfxPlayer.Instance?.StartPkClashLoop(0.65f);

            while (elapsed < clashDuration)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                elapsed += dt;

                if (!pkVoiceTriggered && elapsed >= 4.0f)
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
                    PkHitEvent hit = hits[nextHitIdx++];
                    nextHitAt += hitStep;
                    if (hit.TargetIsDefender)
                    {
                        targetHpPctD = hit.TargetHpPctAfter;
                        actorA.PlayGiftBurst();
                        actorD.SpawnPkDamagePopup(hit.Damage, hit.IsAdvantage);
                    }
                    else
                    {
                        targetHpPctA = hit.TargetHpPctAfter;
                        actorD.PlayGiftBurst();
                        actorA.SpawnPkDamagePopup(hit.Damage, hit.IsAdvantage);
                    }
                }

                ActivePkState.TimeLeft = Mathf.Max(0f, clashDuration - elapsed);
                ActivePkState.AttackerHpPct = Mathf.Lerp(ActivePkState.AttackerHpPct, targetHpPctA, dt * 12f);
                ActivePkState.DefenderHpPct = Mathf.Lerp(ActivePkState.DefenderHpPct, targetHpPctD, dt * 12f);
                actorA.SetPkHud(true, ActivePkState.AttackerHpPct, multA, atkHpCol);
                actorD.SetPkHud(true, ActivePkState.DefenderHpPct, multD, defHpCol);

                float pulse = 1.15f + Mathf.Sin(elapsed * 10f) * 0.18f;
                clashObj.transform.localScale = Vector3.one * pulse;
                clashObj.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 6f) * 8f);

                yield return null;
            }

            Destroy(clashObj);
            actorA.SetPkHud(false);
            actorD.SetPkHud(false);

            ActivePkState.IsVictoryPhase = true;
            ActivePkState.TimeLeft = 3f;

            Vector3 winCenter = arenaCenter + new Vector3(0f, -0.1f, 0f);
            if (attackerWon)
            {
                actorD.SetActorVisible(false);
                SetSpotlight(attacker.userId);
                actorA.RefreshVisuals();
                actorA.MoveToPkCenter(winCenter, 1.5f);
                actorA.PlayGiftBurst();
                actorA.ShowFloatingText($"CHIẾN THẮNG +{expGained} EXP!", Color.yellow, 3.0f);
            }
            else
            {
                actorA.SetActorVisible(false);
                SetSpotlight(defender.userId);
                actorD.RefreshVisuals();
                actorD.MoveToPkCenter(winCenter, 1.5f);
                actorD.PlayGiftBurst();
                actorD.ShowFloatingText(expGained > 0 ? $"PHÒNG THỦ THẮNG +{expGained} EXP!" : "PHÒNG THỦ THẮNG!", Color.cyan, 3.0f);
            }

            yield return new WaitForSeconds(3.0f);

            actorA.SetActorVisible(true);
            actorD.SetActorVisible(true);
            actorA.EndPkArena();
            actorD.EndPkArena();
            ActivePkState = null;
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

        private void FlushPendingGiftVoices()
        {
            if (pendingGiftVoices.Count == 0) return;
            List<string> ready = null;
            foreach (KeyValuePair<string, PendingGiftVoice> pair in pendingGiftVoices)
            {
                if (Time.unscaledTime >= pair.Value.ExpiresAt)
                {
                    ready ??= new List<string>();
                    ready.Add(pair.Key);
                }
            }
            if (ready == null) return;
            foreach (string key in ready)
            {
                PendingGiftVoice v = pendingGiftVoices[key];
                pendingGiftVoices.Remove(key);
                string spokenVipOwner = DragonNameFilter.SpeakableName(v.Nickname);
                string[] vipLines =
                {
                    $"Cảm ơn {spokenVipOwner} đã buff {v.GiftName}! {v.DragonName} ăn no căng bụng, thực lực đại tăng!",
                    $"Quá đẳng cấp {spokenVipOwner} ơi! Nhờ {v.GiftName} mà {v.DragonName} được cộng 500 máu, 80 tấn công, chuẩn bị đi càn quét!",
                    $"{spokenVipOwner} vừa gửi {v.GiftName} xịn xò! {v.DragonName} thực lực đại tăng, phen này đối thủ tới công chuyện rồi!",
                    $"Xin cảm ơn cao thủ {spokenVipOwner} với món {v.GiftName}! {v.DragonName} tăng vĩnh viễn 500 máu và 80 công, gầm vang trời đất!",
                    $"Đỉnh nóc kịch trần {spokenVipOwner} ơi! {v.DragonName} vừa húp trọn {v.GiftName}, thực lực đại tăng không đối thủ!",
                    $"Trời ơi đất hỡi {spokenVipOwner} ơi! {v.DragonName} ăn {v.GiftName} xong cơ bắp cuồn cuộn, tăng 500 máu 80 công!",
                    $"{spokenVipOwner} tiếp tế hẳn {v.GiftName} thượng hạng! {v.DragonName} thực lực đại tăng, chuẩn bị làm gỏi cả bản đồ!"
                };
                string chosen = PickNonRepeatingVoice("vip", vipLines);
                DragonVoicePlayer.Instance?.Say(chosen, true);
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
            Rect bounds = mapBuilder != null ? mapBuilder.WorldBounds : new Rect(-30f, -20f, 60f, 40f);

            GameObject go = new($"Dragon_{data.userId}");
            go.transform.SetParent(transform, false);
            DragonActor actor = go.AddComponent<DragonActor>();
            actor.Initialize(data, pos, bounds);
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

    internal sealed class PendingGiftVoice
    {
        public string Nickname;
        public string DragonName;
        public string GiftName;
        public int Diamonds;
        public float ExpiresAt;
    }
}

