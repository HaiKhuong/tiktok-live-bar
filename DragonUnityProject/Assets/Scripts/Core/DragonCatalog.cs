using System;
using System.Collections.Generic;
using UnityEngine;

namespace TikTokLiveGame
{
    public static class DragonCatalog
    {
        public const int MaxLevel = 60;
        public const int DefaultSk = 100;
        public const int MaxSk = 500;
        public const int ExpBase = 25;
        public const int MaxFreeSwaps = 3;
        public const int FreeSwapLevelLimit = 10;
        public const int PkSkCost = 10;
        public const int PkLoseExtraSkPenalty = 20;
        public const float PkCooldownSeconds = 1f;
        public const int LikeRequired = 20;
        public const int LikeExpReward = 10;
        public const int LikeSkReward = 5;
        public const float LikeCooldownSeconds = 15f;
        public const int MaxDanStack = 400;

        private static readonly DragonSpecies[] SpeciesList =
        {
            // Hoa (3 don he + 1 song he)
            new("hoa_1", "Hỏa Long Tiểu", DragonElement.Hoa, new Color(1f, 0.55f, 0.35f), new Color(1f, 0.32f, 0.1f), tendency: DragonTendency.Attack),
            new("hoa_2", "Xích Diễm Long", DragonElement.Hoa, Color.white, new Color(1f, 0.2f, 0.05f), tendency: DragonTendency.Attack),
            new("hoa_3", "Phần Thiên Long", DragonElement.Hoa, new Color(1f, 0.65f, 0.25f), new Color(1f, 0.45f, 0.08f), tendency: DragonTendency.Balanced),
            new("hoa_4", "Viêm Hoàng Lôi Long", DragonElement.Hoa, new Color(1f, 0.35f, 0.35f), new Color(1f, 0.15f, 0.15f), DragonElement.Loi, DragonTendency.Attack),

            // Phong (3 don he + 1 song he)
            new("phong_1", "Thanh Long Thần Tôn", DragonElement.Phong, Color.white, new Color(0.2f, 0.95f, 0.55f), tendency: DragonTendency.Balanced),
            new("phong_2", "Cuồng Phong Long", DragonElement.Phong, Color.white, new Color(0.15f, 0.9f, 0.7f), tendency: DragonTendency.Attack),
            new("phong_3", "Bão Tố Long", DragonElement.Phong, Color.white, new Color(0.35f, 1f, 0.35f), tendency: DragonTendency.Balanced),
            new("phong_4", "Thiên Phong Thủy Long", DragonElement.Phong, Color.white, new Color(0.4f, 1f, 0.75f), DragonElement.Thuy, DragonTendency.Balanced),

            // Dia (3 don he + 1 song he)
            new("dia_1", "Nham Thạch Long", DragonElement.Dia, new Color(0.95f, 0.78f, 0.48f), new Color(0.85f, 0.55f, 0.2f), tendency: DragonTendency.Defense),
            new("dia_2", "Hoàng Thổ Long", DragonElement.Dia, new Color(1f, 0.85f, 0.38f), new Color(0.95f, 0.7f, 0.15f), tendency: DragonTendency.Defense),
            new("dia_3", "Thiết Giáp Long", DragonElement.Dia, new Color(0.82f, 0.75f, 0.62f), new Color(0.7f, 0.6f, 0.4f), tendency: DragonTendency.Defense),
            new("dia_4", "Cự Nham Hỏa Long", DragonElement.Dia, Color.white, new Color(0.8f, 0.45f, 0.18f), DragonElement.Hoa, DragonTendency.Defense),

            // Thuy (3 don he + 1 song he)
            new("thuy_1", "Thủy Triều Long", DragonElement.Thuy, new Color(0.45f, 0.82f, 1f), new Color(0.15f, 0.65f, 1f), tendency: DragonTendency.Balanced),
            new("thuy_2", "Hải Vương Long", DragonElement.Thuy, new Color(0.35f, 0.68f, 1f), new Color(0.1f, 0.45f, 1f), tendency: DragonTendency.Defense),
            new("thuy_3", "Băng Tuyết Long", DragonElement.Thuy, new Color(0.72f, 0.95f, 1f), new Color(0.45f, 0.9f, 1f), tendency: DragonTendency.Balanced),
            new("thuy_4", "Thương Hải Băng Lôi", DragonElement.Thuy, new Color(0.4f, 0.9f, 0.95f), new Color(0.15f, 0.8f, 0.9f), DragonElement.Loi, DragonTendency.Attack),
            new("thuy_5", "Hàn Băng Long", DragonElement.Thuy, Color.white, new Color(0.35f, 0.88f, 1f), tendency: DragonTendency.Balanced),

            // Quang (1 song he hiem + 1 don he)
            new("quang_1", "Bạch Kim Thánh Long", DragonElement.Quang, Color.white, new Color(1f, 0.9f, 0.35f), DragonElement.Phong, DragonTendency.Balanced),
            new("quang_2", "Thánh Quang Long", DragonElement.Quang, Color.white, new Color(1f, 0.95f, 0.55f), tendency: DragonTendency.Balanced),

            // Am (1 song he hiem + 1 don he)
            new("am_1", "Hỗn Mang Nguyên Thủy Long", DragonElement.Am, Color.white, new Color(0.55f, 0.2f, 0.9f), DragonElement.Loi, DragonTendency.Attack),
            new("am_2", "U Minh Long", DragonElement.Am, Color.white, new Color(0.45f, 0.12f, 0.75f), tendency: DragonTendency.Attack),
            new("am_3", "Hàn Băng Hắc Ám Long", DragonElement.Am, Color.white, new Color(0.42f, 0.65f, 1f), DragonElement.Thuy, DragonTendency.Balanced),

            // Loi (4 don he)
            new("loi_1", "Lôi Đình Long", DragonElement.Loi, Color.white, new Color(0.22f, 0.76f, 1f), tendency: DragonTendency.Attack),
            new("loi_2", "Thiên Lôi Long", DragonElement.Loi, Color.white, new Color(0.25f, 0.82f, 1f), tendency: DragonTendency.Attack),
            new("loi_3", "Cuồng Lôi Long", DragonElement.Loi, Color.white, new Color(0.18f, 0.68f, 1f), tendency: DragonTendency.Attack),
            new("loi_4", "Tử Lôi Long", DragonElement.Loi, Color.white, new Color(0.35f, 0.75f, 1f), tendency: DragonTendency.Balanced)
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
            if (level >= 40) return DragonEvolutionStage.CuLong;
            if (level >= 20) return DragonEvolutionStage.ThieuLong;
            return DragonEvolutionStage.AuLong;
        }

        public static int GetTierForLevel(int level)
        {
            if (level >= 40) return 3;
            if (level >= 20) return 2;
            return 1;
        }

        public static string StageName(DragonEvolutionStage stage) => stage switch
        {
            DragonEvolutionStage.AuLong => "Ấu Long",
            DragonEvolutionStage.ThieuLong => "Trung Long",
            DragonEvolutionStage.CuLong => "Trưởng Thành",
            _ => "Ấu Long"
        };

        public static double GetBreakthroughMultiplier(int level)
        {
            if (level >= 60) return 27.0;
            if (level >= 50) return 13.5;
            if (level >= 40) return 9.0;
            if (level >= 30) return 4.5;
            if (level >= 20) return 3.0;
            if (level >= 10) return 1.5;
            return 1.0;
        }

        public static string GetRealmName(int level)
        {
            if (level >= 60) return "Long Thần";
            if (level >= 50) return "Long Vương";
            if (level >= 40) return "Trưởng Thành";
            if (level >= 30) return "Trung Long Tinh Anh";
            if (level >= 20) return "Trung Long";
            if (level >= 10) return "Ấu Long Tinh Anh";
            return "Ấu Long";
        }

        public static SkState GetSkState(int sk)
        {
            if (sk <= 0) return SkState.Exhausted;
            if (sk <= 19) return SkState.Weak;
            if (sk <= 49) return SkState.Tired;
            if (sk <= 100) return SkState.Normal;
            if (sk <= 199) return SkState.Excited;
            if (sk <= 299) return SkState.Strong;
            if (sk <= 399) return SkState.Frenzied;
            if (sk <= 499) return SkState.Fierce;
            return SkState.Awakened;
        }

        public static void GetSkMultipliers(int sk, out float hpMult, out float atkMult)
        {
            if (sk <= 0) { hpMult = 0f; atkMult = 0f; return; }
            if (sk <= 19) { hpMult = 0.80f; atkMult = 0.80f; return; }
            if (sk <= 49) { hpMult = 0.90f; atkMult = 0.90f; return; }
            if (sk <= 100) { hpMult = 1.00f; atkMult = 1.00f; return; }
            if (sk <= 199) { hpMult = 1.05f; atkMult = 1.03f; return; }
            if (sk <= 299) { hpMult = 1.10f; atkMult = 1.06f; return; }
            if (sk <= 399) { hpMult = 1.15f; atkMult = 1.09f; return; }
            if (sk <= 499) { hpMult = 1.20f; atkMult = 1.12f; return; }
            hpMult = 1.25f;
            atkMult = 1.15f;
        }

        public static string SkStateLabel(SkState state) => state switch
        {
            SkState.Exhausted => "Kiệt sức (Không chiến đấu)",
            SkState.Weak => "Yếu ớt (-20% HP | -20% ATK)",
            SkState.Tired => "Mệt mỏi (-10% HP | -10% ATK)",
            SkState.Normal => "Bình thường",
            SkState.Excited => "Hưng phấn (+5% HP | +3% ATK)",
            SkState.Strong => "Sung mãn (+10% HP | +6% ATK)",
            SkState.Frenzied => "Cuồng nộ (+15% HP | +9% ATK)",
            SkState.Fierce => "Bạo phát (+20% HP | +12% ATK)",
            SkState.Awakened => "Thức tỉnh (+25% HP | +15% ATK)",
            _ => ""
        };

        public static void GetSpeciesBaseStats(DragonSpecies sp, out double baseHp, out double baseAtk)
        {
            bool dual = sp != null && sp.IsDualElement;
            baseHp = dual ? 10500.0 : 10000.0;
            baseAtk = dual ? 1050.0 : 1000.0;
        }

        public static double GetStatMultiplier(int level)
        {
            int lv = Mathf.Clamp(level, 1, MaxLevel);
            double growth = 1.0 + (lv - 1) * 0.05;
            return growth * GetBreakthroughMultiplier(lv);
        }

        /// <summary>Base MaxHP after growth and breakthrough, excluding SK buff.</summary>
        public static int GetBaseMaxHp(DragonPlayerData d)
        {
            if (d == null) return 10000;
            DragonSpecies sp = GetSpecies(d.speciesId);
            GetSpeciesBaseStats(sp, out double baseHp, out _);
            return Mathf.Max(1, (int)Math.Round(baseHp * GetStatMultiplier(d.level)));
        }

        /// <summary>Effective MaxHP after SK buff (returns BaseMaxHp when SK == 0 for display).</summary>
        public static int GetMaxHp(DragonPlayerData d)
        {
            if (d == null) return 10000;
            int baseHp = GetBaseMaxHp(d);
            if (d.sk <= 0) return baseHp;
            GetSkMultipliers(d.sk, out float hpMult, out _);
            return Mathf.Max(1, Mathf.RoundToInt(baseHp * hpMult));
        }

        /// <summary>Base ATK after growth and breakthrough, excluding SK buff.</summary>
        public static int GetBaseAtk(DragonPlayerData d)
        {
            if (d == null) return 1000;
            DragonSpecies sp = GetSpecies(d.speciesId);
            GetSpeciesBaseStats(sp, out _, out double baseAtk);
            return Mathf.Max(1, (int)Math.Round(baseAtk * GetStatMultiplier(d.level)));
        }

        /// <summary>Effective ATK after SK buff (0 when SK == 0).</summary>
        public static int GetEffectiveAtk(DragonPlayerData d)
        {
            if (d == null || d.sk <= 0) return 0;
            int baseAtk = GetBaseAtk(d);
            GetSkMultipliers(d.sk, out _, out float atkMult);
            return Mathf.Max(1, Mathf.RoundToInt(baseAtk * atkMult));
        }

        /// <summary>Power = ROUND(SQRT(MaxHP * ATK) * 10), excluding SK/Dan/Element/temp buffs.</summary>
        public static long GetPowerScore(DragonPlayerData d)
        {
            if (d == null) return 0;
            double maxHp = GetBaseMaxHp(d);
            double atk = GetBaseAtk(d);
            return (long)Math.Round(Math.Sqrt(maxHp * atk) * 10.0);
        }

        public static float GetBossNaturalRegenPct(int sk)
        {
            if (sk <= 0) return 0f;
            if (sk <= 49) return 0.005f;
            if (sk <= 100) return 0.01f;
            if (sk <= 199) return 0.015f;
            if (sk <= 299) return 0.02f;
            if (sk <= 399) return 0.025f;
            if (sk <= 499) return 0.03f;
            return 0.04f;
        }

        public const double BossDamageExpMultiplier = 5.0;
        public const double BossLastHitExpRatio = 0.25;

        public static double GetBossExpDecay(int startLevel)
        {
            if (startLevel >= 60) return 0.00;
            if (startLevel >= 55) return 0.05;
            if (startLevel >= 50) return 0.10;
            if (startLevel >= 40) return 0.20;
            if (startLevel >= 30) return 0.40;
            if (startLevel >= 20) return 0.60;
            if (startLevel >= 10) return 0.80;
            return 1.00;
        }

        public static double GetBossRankExpRatio(int rank1Based) => rank1Based switch
        {
            1 => 0.50,
            2 => 0.35,
            3 => 0.25,
            4 => 0.15,
            5 => 0.10,
            _ => 0.00
        };

        private static readonly (int diamonds, int exp, int sk, int dan)[] GiftTable =
        {
            (1, 10, 5, 1),
            (5, 55, 15, 3),
            (10, 120, 25, 5),
            (20, 260, 50, 10),
            (50, 750, 100, 25),
            (100, 1700, 200, 60),
            (200, 4000, 400, 150),
            (500, 11000, 500, 250),
            (1000, 25000, 500, 400),
            (2000, 50000, 500, 400),
            (5000, 125000, 500, 400),
            (10000, 250000, 500, 400),
            (30000, 750000, 500, 400)
        };

        public static void GetGiftRewards(int diamonds, out int exp, out int sk, out int dan)
        {
            int d = Mathf.Max(1, diamonds);
            if (d >= 1000)
            {
                exp = d * 25;
                sk = 500;
                dan = 400;
                return;
            }
            for (int i = 0; i < GiftTable.Length; i++)
            {
                if (GiftTable[i].diamonds == d)
                {
                    exp = GiftTable[i].exp;
                    sk = GiftTable[i].sk;
                    dan = GiftTable[i].dan;
                    return;
                }
            }
            for (int i = 1; i < GiftTable.Length; i++)
            {
                if (d < GiftTable[i].diamonds)
                {
                    var lo = GiftTable[i - 1];
                    var hi = GiftTable[i];
                    float t = (float)(d - lo.diamonds) / (hi.diamonds - lo.diamonds);
                    exp = Mathf.RoundToInt(Mathf.Lerp(lo.exp, hi.exp, t));
                    sk = Mathf.Min(MaxSk, Mathf.RoundToInt(Mathf.Lerp(lo.sk, hi.sk, t)));
                    dan = Mathf.Min(MaxDanStack, Mathf.RoundToInt(Mathf.Lerp(lo.dan, hi.dan, t)));
                    return;
                }
            }
            exp = d * 25;
            sk = 500;
            dan = 400;
        }

        public static string GetSystemGiftName(int diamonds)
        {
            int d = Mathf.Max(1, diamonds);
            if (d >= 1000) return "thịt thần long";
            if (d >= 500) return "thịt rồng cực phẩm";
            if (d >= 100) return "thịt rồng thượng hạng";
            if (d >= 50) return "thịt tinh hoa";
            if (d >= 20) return "thịt cao cấp";
            if (d >= 10) return "thịt ngon";
            if (d >= 5) return "thịt tươi";
            return "thịt";
        }

        public static int GetExpToNextLevel(int level)
        {
            int lv = Mathf.Clamp(level, 1, MaxLevel);
            if (lv >= MaxLevel) return 0;
            return ExpBase * lv * lv;
        }

        public static long GetTotalExpForLevel(int level)
        {
            long lv = Mathf.Clamp(level, 1, MaxLevel);
            return ExpBase * (lv - 1) * lv * (2 * lv - 1) / 6;
        }

        /// <summary>Boss mode skill cooldown: 10 - 0.1 * (Level - 1). Lv.1 = 10s, Lv.60 = 4.1s.</summary>
        public static float GetBossSkillCooldown(int level)
        {
            int lv = Mathf.Clamp(level, 1, MaxLevel);
            return Mathf.Max(4.1f, 10.0f - (lv - 1) * 0.1f);
        }

        public static bool IsBreakthroughFocusLevel(int level)
        {
            if (level <= 0) return false;
            return level <= 20 ? level % 5 == 0 : level % 2 == 0;
        }

        public static bool ApplyExp(DragonPlayerData d, int gainedExp, out bool leveledUp)
        {
            return ApplyExp(d, gainedExp, out leveledUp, out _);
        }

        public static bool ApplyExp(DragonPlayerData d, int gainedExp, out bool leveledUp, out int highestBreakthroughLevel)
        {
            leveledUp = false;
            highestBreakthroughLevel = 0;
            if (d == null || gainedExp <= 0) return false;

            d.totalExpEarned += gainedExp;
            if (d.level >= MaxLevel)
            {
                d.level = MaxLevel;
                d.exp = 0;
                return false;
            }

            d.exp += gainedExp;
            while (d.level < MaxLevel)
            {
                int needed = GetExpToNextLevel(d.level);
                if (needed <= 0 || d.exp < needed) break;
                d.exp -= needed;
                d.level++;
                leveledUp = true;
                if (IsBreakthroughFocusLevel(d.level))
                    highestBreakthroughLevel = d.level;
            }

            if (d.level >= MaxLevel)
            {
                d.level = MaxLevel;
                d.exp = 0;
            }
            d.unlockedCap = MaxLevel;
            return leveledUp;
        }

        public static void RecalculateFromKeptTotalExp(DragonPlayerData d, int keptTotalExp)
        {
            d.level = 1;
            d.exp = Mathf.Max(0, keptTotalExp);
            d.totalExpEarned = d.exp;
            d.unlockedCap = MaxLevel;
            d.breakthroughHp = 0;
            d.breakthroughAtk = 0;

            while (d.level < MaxLevel)
            {
                int needed = GetExpToNextLevel(d.level);
                if (needed <= 0 || d.exp < needed) break;
                d.exp -= needed;
                d.level++;
            }
            if (d.level >= MaxLevel)
            {
                d.level = MaxLevel;
                d.exp = 0;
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

