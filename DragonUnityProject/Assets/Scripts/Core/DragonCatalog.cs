using System;
using System.Collections.Generic;
using UnityEngine;

namespace TikTokLiveGame
{
    public static class DragonCatalog
    {
        public const int BaseHpPerLevel = 1000;
        public const int BaseAtkPerLevel = 100;
        public const int MaxFreeSwaps = 3;
        public const int FreeSwapLevelLimit = 10;
        public const int PkSkCost = 10;
        public const int PkLoseExtraSkPenalty = 20;
        public const float PkCooldownSeconds = 45f;
        public const int BreakthroughGiftMinDiamonds = 50;
        public const int SwapGiftMinDiamonds = 99;
        public const int VipFoodMinDiamonds = 100;

        private static readonly DragonSpecies[] SpeciesList =
        {
            // Hoa (3 don he + 1 song he)
            new("hoa_1", "Hỏa Long Tiểu", DragonElement.Hoa, new Color(1f, 0.55f, 0.35f), new Color(1f, 0.32f, 0.1f)),
            new("hoa_2", "Xích Diễm Long", DragonElement.Hoa, Color.white, new Color(1f, 0.2f, 0.05f)),
            new("hoa_3", "Phần Thiên Long", DragonElement.Hoa, new Color(1f, 0.65f, 0.25f), new Color(1f, 0.45f, 0.08f)),
            new("hoa_4", "Viêm Hoàng Lôi Long", DragonElement.Hoa, new Color(1f, 0.35f, 0.35f), new Color(1f, 0.15f, 0.15f), DragonElement.Loi),

            // Phong (3 don he + 1 song he)
            new("phong_1", "Thanh Long Thần Tôn", DragonElement.Phong, Color.white, new Color(0.2f, 0.95f, 0.55f)),
            new("phong_2", "Cuồng Phong Long", DragonElement.Phong, Color.white, new Color(0.15f, 0.9f, 0.7f)),
            new("phong_3", "Bão Tố Long", DragonElement.Phong, Color.white, new Color(0.35f, 1f, 0.35f)),
            new("phong_4", "Thiên Phong Thủy Long", DragonElement.Phong, Color.white, new Color(0.4f, 1f, 0.75f), DragonElement.Thuy),

            // Dia (3 don he + 1 song he)
            new("dia_1", "Nham Thạch Long", DragonElement.Dia, new Color(0.95f, 0.78f, 0.48f), new Color(0.85f, 0.55f, 0.2f)),
            new("dia_2", "Hoàng Thổ Long", DragonElement.Dia, new Color(1f, 0.85f, 0.38f), new Color(0.95f, 0.7f, 0.15f)),
            new("dia_3", "Thiết Giáp Long", DragonElement.Dia, new Color(0.82f, 0.75f, 0.62f), new Color(0.7f, 0.6f, 0.4f)),
            new("dia_4", "Cự Nham Hỏa Long", DragonElement.Dia, Color.white, new Color(0.8f, 0.45f, 0.18f), DragonElement.Hoa),

            // Thuy (3 don he + 1 song he)
            new("thuy_1", "Thủy Triều Long", DragonElement.Thuy, new Color(0.45f, 0.82f, 1f), new Color(0.15f, 0.65f, 1f)),
            new("thuy_2", "Hải Vương Long", DragonElement.Thuy, new Color(0.35f, 0.68f, 1f), new Color(0.1f, 0.45f, 1f)),
            new("thuy_3", "Băng Tuyết Long", DragonElement.Thuy, new Color(0.72f, 0.95f, 1f), new Color(0.45f, 0.9f, 1f)),
            new("thuy_4", "Thương Hải Băng Lôi", DragonElement.Thuy, new Color(0.4f, 0.9f, 0.95f), new Color(0.15f, 0.8f, 0.9f), DragonElement.Loi),
            new("thuy_5", "Hàn Băng Long", DragonElement.Thuy, Color.white, new Color(0.35f, 0.88f, 1f)),

            // Quang (1 song he hiem + 1 don he)
            new("quang_1", "Bạch Kim Thánh Long", DragonElement.Quang, Color.white, new Color(1f, 0.9f, 0.35f), DragonElement.Phong),
            new("quang_2", "Thánh Quang Long", DragonElement.Quang, Color.white, new Color(1f, 0.95f, 0.55f)),

            // Am (1 song he hiem + 1 don he)
            new("am_1", "Hỗn Mang Nguyên Thủy Long", DragonElement.Am, Color.white, new Color(0.55f, 0.2f, 0.9f), DragonElement.Loi),
            new("am_2", "U Minh Long", DragonElement.Am, Color.white, new Color(0.45f, 0.12f, 0.75f)),
            new("am_3", "Hàn Băng Hắc Ám Long", DragonElement.Am, Color.white, new Color(0.42f, 0.65f, 1f), DragonElement.Thuy),

            // Loi (4 don he)
            new("loi_1", "Lôi Đình Long", DragonElement.Loi, Color.white, new Color(0.22f, 0.76f, 1f)),
            new("loi_2", "Thiên Lôi Long", DragonElement.Loi, Color.white, new Color(0.25f, 0.82f, 1f)),
            new("loi_3", "Cuồng Lôi Long", DragonElement.Loi, Color.white, new Color(0.18f, 0.68f, 1f)),
            new("loi_4", "Tử Lôi Long", DragonElement.Loi, Color.white, new Color(0.35f, 0.75f, 1f))
        };

        private static readonly HashSet<string> DisabledSpeciesIds = new()
        {
            "hoa_1", "hoa_3",
            "phong_1", "phong_2",
            "thuy_1", "thuy_4", "thuy_5",
            "quang_2",
            "am_3",
            "loi_2"
        };

        private static readonly Dictionary<string, DragonSpecies> ById = BuildMap();

        private static Dictionary<string, DragonSpecies> BuildMap()
        {
            Dictionary<string, DragonSpecies> map = new(SpeciesList.Length);
            foreach (DragonSpecies s in SpeciesList) map[s.Id] = s;
            return map;
        }

        public static IReadOnlyList<DragonSpecies> AllSpecies => SpeciesList;
        public static bool IsSpeciesAvailable(string id) => !string.IsNullOrEmpty(id) && ById.ContainsKey(id) && !DisabledSpeciesIds.Contains(id);

        public static DragonSpecies GetSpecies(string id)
        {
            if (!string.IsNullOrEmpty(id) && ById.TryGetValue(id, out DragonSpecies found)) return found;
            return SpeciesList[1]; // hoa_2 fallback if missing
        }

        public static DragonSpecies PickRandomSpecies(string excludeId = null)
        {
            int totalWeight = 0;
            foreach (DragonSpecies s in SpeciesList)
            {
                if (s.Id == excludeId || DisabledSpeciesIds.Contains(s.Id)) continue;
                totalWeight += s.RarityWeight;
            }
            if (totalWeight <= 0) return GetSpecies("hoa_2");

            int roll = UnityEngine.Random.Range(0, totalWeight);
            int acc = 0;
            foreach (DragonSpecies s in SpeciesList)
            {
                if (s.Id == excludeId || DisabledSpeciesIds.Contains(s.Id)) continue;
                acc += s.RarityWeight;
                if (roll < acc) return s;
            }
            return GetSpecies("hoa_2");
        }

        public static string FormatElements(DragonSpecies sp)
        {
            if (sp == null) return "Hỏa";
            return sp.SecondaryElement.HasValue
                ? $"{ElementName(sp.Element)} • {ElementName(sp.SecondaryElement.Value)}"
                : ElementName(sp.Element);
        }

        public static float GetBattleElementMultiplier(DragonSpecies attacker, DragonSpecies defender)
        {
            if (attacker == null || defender == null) return 1.0f;
            float best = 1.0f;
            DragonElement[] atkEls = attacker.SecondaryElement.HasValue
                ? new[] { attacker.Element, attacker.SecondaryElement.Value }
                : new[] { attacker.Element };
            DragonElement[] defEls = defender.SecondaryElement.HasValue
                ? new[] { defender.Element, defender.SecondaryElement.Value }
                : new[] { defender.Element };

            foreach (DragonElement a in atkEls)
            {
                foreach (DragonElement d in defEls)
                {
                    float m = GetElementMultiplier(a, d);
                    if (m > best) best = m;
                }
            }
            return best;
        }

        public static string ElementName(DragonElement el) => el switch
        {
            DragonElement.Hoa => "Hỏa",
            DragonElement.Phong => "Phong",
            DragonElement.Dia => "Địa",
            DragonElement.Thuy => "Thủy",
            DragonElement.Quang => "Quang",
            DragonElement.Am => "Ám",
            DragonElement.Loi => "Lôi",
            _ => "Hỏa"
        };

        public static float GetElementMultiplier(DragonElement attacker, DragonElement defender)
        {
            if (attacker == DragonElement.Quang && defender == DragonElement.Am) return 1.25f;
            if (attacker == DragonElement.Am && defender == DragonElement.Quang) return 1.25f;

            return (attacker, defender) switch
            {
                (DragonElement.Hoa, DragonElement.Phong) => 1.25f,
                (DragonElement.Phong, DragonElement.Dia) => 1.25f,
                (DragonElement.Dia, DragonElement.Thuy) => 1.25f,
                (DragonElement.Thuy, DragonElement.Hoa) => 1.25f,
                (DragonElement.Loi, DragonElement.Thuy) => 1.25f,
                (DragonElement.Dia, DragonElement.Loi) => 1.25f,

                _ => 1.0f
            };
        }

        public static DragonEvolutionStage GetEvolutionStage(int level)
        {
            if (level >= 20) return DragonEvolutionStage.CuLong;
            if (level >= 10) return DragonEvolutionStage.ThieuLong;
            return DragonEvolutionStage.AuLong;
        }

        public static int GetTierForLevel(int level)
        {
            if (level >= 20) return 3;
            if (level >= 10) return 2;
            return 1;
        }

        public static string StageName(DragonEvolutionStage stage) => stage switch
        {
            DragonEvolutionStage.AuLong => "Ấu Long",
            DragonEvolutionStage.ThieuLong => "Thiếu Long",
            DragonEvolutionStage.CuLong => "Cự Long",
            _ => "Ấu Long"
        };

        public static SkState GetSkState(int sk)
        {
            if (sk <= 20) return SkState.Exhausted;
            if (sk <= 100) return SkState.Normal;
            if (sk < 150) return SkState.Excited;
            if (sk < 200) return SkState.Frenzied;
            return SkState.Awakened;
        }

        public static string SkStateLabel(SkState state) => state switch
        {
            SkState.Exhausted => "Kiệt sức (-50% ATK)",
            SkState.Normal => "Bình thường",
            SkState.Excited => "Hưng phấn (+10% ATK)",
            SkState.Frenzied => "Cuồng nộ (+25% ATK)",
            SkState.Awakened => "Thức tỉnh (+40% ATK | Đánh trước)",
            _ => ""
        };

        public static int GetMaxHp(DragonPlayerData d)
        {
            return Mathf.Max(1000, d.level * BaseHpPerLevel + d.bonusHp + d.breakthroughHp);
        }

        public static int GetBaseAtk(DragonPlayerData d)
        {
            return Mathf.Max(100, d.level * BaseAtkPerLevel + d.bonusAtk + d.breakthroughAtk);
        }

        public static int GetEffectiveAtk(DragonPlayerData d)
        {
            float baseAtk = GetBaseAtk(d);
            float mult = GetSkState(d.sk) switch
            {
                SkState.Exhausted => 0.5f,
                SkState.Excited => 1.10f,
                SkState.Frenzied => 1.25f,
                SkState.Awakened => 1.40f,
                _ => 1.0f
            };
            return Mathf.RoundToInt(baseAtk * mult);
        }

        public static int GetNextCap(int currentCap)
        {
            if (currentCap < 10) return currentCap + 5;
            if (currentCap < 20) return currentCap + 2;
            return currentCap + 1;
        }

        public static void GetBreakthroughBonus(int newCap, out int hpBonus, out int atkBonus)
        {
            if (newCap <= 10) { hpBonus = 1000; atkBonus = 100; }
            else if (newCap <= 20) { hpBonus = 500; atkBonus = 50; }
            else { hpBonus = 300; atkBonus = 30; }
        }

        public static int GetExpToNextLevel(int level)
        {
            int lv = Mathf.Max(1, level);
            int tier = (lv - 1) / 10;
            double baseCurve = 100.0 * Math.Pow(1.5, (lv - 1) % 10);
            double tierMult = Math.Pow(2.5, tier) * (1 + tier * 2.0);
            return Mathf.Max(100, (int)Math.Round(baseCurve * tierMult));
        }

        /// <summary>Boss mode skill cooldown: Lv.1 = 5.0s, Lv.2 = 4.9s, Lv.3 = 4.8s... (min 1.5s).</summary>
        public static float GetBossSkillCooldown(int level)
        {
            return Mathf.Max(1.5f, 5.0f - Mathf.Max(0, level - 1) * 0.1f);
        }

        public static bool ApplyExp(DragonPlayerData d, int gainedExp, out bool leveledUp, out bool hitCap)
        {
            leveledUp = false;
            hitCap = false;
            if (gainedExp <= 0) return false;
            d.exp += gainedExp;
            d.totalExpEarned += gainedExp;

            while (true)
            {
                int needed = GetExpToNextLevel(d.level);
                if (d.exp < needed) break;
                if (d.level >= d.unlockedCap)
                {
                    hitCap = true;
                    break;
                }
                d.exp -= needed;
                d.level++;
                leveledUp = true;
            }
            return leveledUp;
        }

        public static void RecalculateFromKeptTotalExp(DragonPlayerData d, int keptTotalExp)
        {
            d.level = 1;
            d.exp = Mathf.Max(0, keptTotalExp);
            d.totalExpEarned = d.exp;
            d.unlockedCap = 10;
            d.breakthroughHp = 0;
            d.breakthroughAtk = 0;

            while (d.level < d.unlockedCap)
            {
                int needed = GetExpToNextLevel(d.level);
                if (d.exp < needed) break;
                d.exp -= needed;
                d.level++;
            }
        }

        private static readonly string[] DemoExampleNames =
        {
            "KemDâuXinh", "BôngBéo", "MiuMiuCute", "MâyHồngNhỏ", "KẹoNgọtNhàMiu",
            "BánhMìSữa", "BéOreo", "DâuTâyNhỏ", "BánhCuốnDễThương", "SữaTươiXinh",
            "Cá Xinh", "BéHạtTiêu", "CôNàngBánhTráng", "ChanhTươiChanhXả", "MắtCườiLấpLánh",
            "NấmLùnDễThương", "ThỏLười", "XoàiĐángYêu", "BéBúnBò", "GạoNếpNhỏ",
            "MlemMlem", "HạXinhXắn", "MộcLanNhỏ", "CúcHọaMi", "HoaMaiNụ",
            "TràSữaNgọtNgào", "MùaXuânCủaEm", "ÁnhNắngNhỏ", "MơMộngXinh", "HươngDâu",
            "HạMây", "LoliXinh", "BabyXinhXinh", "KittyChanhSa", "MeoMeoOfficial",
            "JenniePhiênBảnViệt", "LấpLánhGirl", "PinkiePie", "Bunny99", "Doll_97",
            "CutieStyle", "Cô Gái Tháng Năm", "Nhím Nhỏ Tinh Nghịch", "Thỏ Bảy Màu", "Hải Âu Tự Do",
            "Đóa Hoa Hướng Dương", "Cánh Cụt", "Gấu Trúc", "Nấm Lùn", "Kẹo Bông",
            "Tóc đen thui", "Tóc xoăn tít", "Cô bé mùa đồng", "Cô bé tóc xù", "Mắt hip",
            "Mắt biếc", "Người hèn hay hứa", "Cô Thắm về làng", "Hà Bán Muối", "Thủy Thủ Mặt Trăng",
            "Kẻ Ngủ Ngày", "Cô Bé Trái Cấm", "Tiểu Muội", "Chị Ong Nâu", "Ngọc Nữ",
            "Mèo Con Lạc Lối", "Lọ Lem", "Tiểu Điệp", "Kỵ sĩ và ánh sao", "Kẻ ôm mộng bắt cóc",
            "SweetiePie", "LovelyLily", "CandyCloud", "HoneyBear", "CherryBlossom",
            "BabyBloom", "SugarPlum", "AngelBabe", "CupcakeQueen", "DaisyDream",
            "🌸 Hạnh 🌸", "🌷 Linh 🌷", "🌼 Ngọc 🌼", "🌿 Thanh 🌿", "🎀 Myy 🎀",
            "☁️ Mây Mây ☁️", "Bé 🦊 Cáo", "Chiếc Lá 🍃", "Bánh Bèo 🍓 Viuuu", "Tiểu 👑 Thư",
            "Nàng 🧚🏻♀️ Tiên", "Mộng Mơ ☁️ Của ✨ Em", "Chiếc 🗝️ Hộp Cổ 🕰️", "Cánh 🦋 Bướm Đêm 🌙", "Tiên 🧚🏻♀️ Tử Nhỏ",
            "✦Glitchy.Girl✦", "꧁༺Stylish༻꧂", "⌬Pastel.Punk⌬", "★₊˚Spicy.Babe˚₊★", "✿Neon.Chic✿",
            "⋆｡°✩ Y2K.Princess ✩°｡⋆", "︵‿︵✧Retro.Vibe✧︵‿︵", "❀Street.Girl❀", "✦Coquette.Diary✦", "꒰💋꒱ BoldLook ꒰💋꒱",
            "🛒Shop.With.Me🛒", "✿TryOn.Girl✿", "₊˚✩ Closet.Haul ✩˚₊", "🎀Review.Cute🎀", "❀Shopaholic❀",
            "✧My.Fashion.Haul✧", "👜Bag.Lover👜", "✿Dress.Up✿", "˚₊‧꒰ა StyleWithMe ໒꒱‧₊˚", "❥ShopMyCloset❥",
            "✿Cozy.Girl✿", "˚₊· ͟͟͞͞➳❥ Chill.Babe", "⋆｡°✩ Daily.Mood ✩°｡⋆", "★彡 Style.Journey 彡★", "♡Glow.Up♡",
            "🪞Mirror.Selfie🪞", "✧Vlog.Babe✧", "꒰🍓꒱ BerryCute ꒰🍓꒱", "˚₊‧꒰ა DayDreamer ໒꒱‧₊˚", "❥Mix.Match❥",
            "♔Queen.Style♔", "✦Glam.Goddess✦", "♡Stylish.Bae♡", "⋆｡°✩ Chic.Barbie ✩°｡⋆", "❀OOTD.Princess❀",
            "✿Closet.Diary✿", "⌗Trend.Alert⌗", "✧Fashion.Fairy✧", "｡ﾟ☁Outfit.Mood☁ﾟ｡", "₊˚✩ Stylish.Dream ✩°｡⋆",
            "✿Sweetie✿", "˚₊‧꒰ა Pretty.ღ ໒꒱‧₊˚", "♡CherryBabe♡", "✧Sugar.Plum✧", "❀Blush.Girl❀",
            "ღ_MilkTea_Girlღ", "૮₍˶ᵔ ᵕ ᵔ˶₎ა Cute.Bunny", "꒰💗꒱ Lovely.Me ꒰💗꒱", "︵‿︵✿ Pink.Vibes ✿︵‿︵", "☆ミ Peachy☆Looks",
            "Sói Không Ngủ", "Não Cá Vàng", "Hệ Điều Hành Bất Ổn", "Thánh Tấu Hài", "Ông Chú Lắm Chiêu",
            "Chuyên Gia Mất Tích", "Cục Pin Yếu", "Chúa Tể Trễ Giờ", "Hơi Bị Khùng", "Người Chơi Hệ Khó",
            "Không Ổn Nhưng Vui", "Đang Nghĩ Tên", "Nay Lại Lười", "Tỉnh Táo Có Hạn", "Thánh Lạc Đường",
            "Cười Trước Tính Sau", "Kẻ Hay Mơ Mộng", "Hôm Nay Không Ổn", "Bá Đạo Có Điều Kiện", "Chuyện Gì Cũng Biết",
            "Anh Bạn Hàng Xóm", "Chuyên Gia Cà Khịa", "Chủ Shop Không Ngủ", "Trùm Chốt Đơn", "Bà Chủ Online",
            "Ông Chủ Chốt Đơn", "Dân Buôn Chính Hiệu", "Tiệm Nhỏ Lãi To", "Chuyện Nhà Bán Hàng", "Nhật Ký Chủ Shop",
            "Một Ngày Của Chủ Shop", "Hội Những Người Chốt Đơn", "Chốt Đơn Mỗi Ngày", "Bán Hàng Có Nghề", "Buôn Bán Có Tâm",
            "Chủ Shop Thực Chiến", "Sổ Tay Chủ Shop", "Chuyện Buôn Bán Online", "Kho Hàng Nhà Tôi", "Shop Nhà Có Gì",
            "Nay Chốt Đơn Gì", "Bán Hàng Không Khó", "Từ Shop Nhỏ Đến Thương Hiệu", "Kinh Doanh Có Tâm", "Nhật Ký Bán Hàng",
            "Chuyện Chủ Shop", "Nhà Buôn Thời 4.0", "✦Sói_Đêm✦", "꧁༺BóngMaPhố༻꧂", "⚡TrùmPhố⚡",
            "🕶️DarkMode🕶️", "SóiĐêm", "BóngĐêm", "MaPhongTrần", "QuỷPhố",
            "BóngMaPhố", "ĐêmKhuya", "SátThủNgầm", "KẻVôDanh", "LãoĐạiBóngTối",
            "HắcPhong", "TraiHưChínhHiệu", "DânChơiNgầm", "KẻNổiLoạn", "NgangTàng",
            "ĐờiLàChill", "KhôngSợAi", "ChơiTớiBến", "KhôngCầnHợpLý", "ĐộcCôCầuBại",
            "ĐạpĐổLuậtLệ", "CafeBuổiSáng", "TraiPhố", "GãLangThang", "ChàngThíchChill",
            "PhốKhuya", "GãPhongTrần", "AnhHàngXóm", "SángNắngChiềuMưa", "ĐiĐâuCũngĐược",
            "AnhChàngCoolNgầu", "BossCuối", "GameThủX", "Level99", "KẻĐiSăn",
            "HackerNgầm", "BẻGãyMeta", "Player1", "KhôngAiCảnNổi", "LênRankLiênTục",
            "ProMax", "ĐườngPhốXám", "BóngHìnhLạ", "MaCàBông", "SươngĐêm",
            "QuáiKiệt", "NgườiTrongBóngTối", "LạnhLùngNhưngNgầu", "CoiThườngThếGiới", "KẻSănĐêm",
            "ÁcMộngĐêm", "Jayden Brooks", "Leo Fox", "Caleb Stone", "Mason King",
            "Ryder Black", "Hunter Grey", "Ethan Carter", "Finn Zane", "Kai",
            "The Urban Wanderer", "Digital Nomad", "The Last Knight", "Rebel with a Cause", "King of Comedy",
            "The Storyteller", "Pixel Pusher", "The Dream Weaver", "Lost in Thoughts", "Soul Survivor",
            "BossMode", "GameOverX", "PixelWarrior", "CriticalHit", "RageQuitter",
            "NextRespawn", "CyberHunter", "MetaBreaker", "PlayerOne", "IronFist",
            "AlphaWolf", "TitanSoul", "DarkKnight", "ColdBlooded", "StormBreaker",
            "BadAssGuy", "LoneSamurai", "ZeroFear", "SteelMind", "Cậu 3 Đồng Xoài",
            "Cô Ba Sài Gòn", "Họa sĩ của gió", "Kẻ mộng mơ", "Người đi săn cá",
            "Anh Da Đen Bán Kem Trộn", "Chị Em Sống Sót"
        };

        public static string GetDemoNickname(int index)
        {
            int safeIdx = Mathf.Max(0, index);
            return DemoExampleNames[safeIdx % DemoExampleNames.Length];
        }
    }
}

