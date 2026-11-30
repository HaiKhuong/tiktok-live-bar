using System;
using UnityEngine;

namespace TikTokLiveGame
{
    public enum DragonElement
    {
        Hoa = 0,
        Phong = 1,
        Dia = 2,
        Thuy = 3,
        Quang = 4,
        Am = 5,
        Loi = 6
    }

    public enum DragonTendency
    {
        Attack = 0,     // Tan cong
        Balanced = 1,   // Can bang
        Defense = 2     // Phong thu
    }

    public enum DragonEvolutionStage
    {
        AuLong = 0,     // Lv.1 - 19
        ThieuLong = 1,  // Lv.20 - 39 (Trung nien)
        CuLong = 2      // Lv.40 - 60 (Truong thanh; Lv.60 + Long Than aura)
    }

    public enum SkState
    {
        Exhausted = 0,  // SK == 0 (Khong chien dau)
        Weak = 1,       // 1 - 19 (-20% HP, -20% ATK)
        Tired = 2,      // 20 - 49 (-10% HP, -10% ATK)
        Normal = 3,     // 50 - 100 (0% HP, 0% ATK)
        Excited = 4,    // 101 - 199 (+5% HP, +3% ATK)
        Strong = 5,     // 200 - 299 (+10% HP, +6% ATK)
        Frenzied = 6,   // 300 - 399 (+15% HP, +9% ATK)
        Fierce = 7,     // 400 - 499 (+20% HP, +12% ATK)
        Awakened = 8    // 500 (+25% HP, +15% ATK)
    }

    public sealed class DragonSpecies
    {
        public string Id;
        public string Name;
        public DragonElement Element;
        public DragonElement? SecondaryElement;
        public DragonTendency Tendency;
        public Color BodyTint;
        public Color AuraColor;

        public bool IsDualElement => SecondaryElement.HasValue;
        public int RarityWeight => IsDualElement ? 1 : 2;

        public DragonSpecies(
            string id,
            string name,
            DragonElement element,
            Color bodyTint,
            Color auraColor,
            DragonElement? secondaryElement = null,
            DragonTendency tendency = DragonTendency.Balanced)
        {
            Id = id;
            Name = name;
            Element = element;
            SecondaryElement = secondaryElement;
            Tendency = tendency;
            BodyTint = bodyTint;
            AuraColor = auraColor;
        }
    }

    [Serializable]
    public sealed class DragonPlayerData
    {
        public string userId;
        public string uniqueId;
        public string nickname;
        public string avatar;
        public string speciesId;
        public int level = 1;
        public int exp = 0;
        public int totalExpEarned = 0;
        public int sk = 100;
        public int freeSwapsUsed = 0;
        public string lastFreeSwapDate = "";
        public int unlockedCap = 60;
        public int bonusHp = 0;
        public int bonusAtk = 0;
        public int breakthroughHp = 0;
        public int breakthroughAtk = 0;
        public int wins = 0;
        public int losses = 0;
        public long lastActiveUnix = 0;

        [NonSerialized] public float LastPkTime = -999f;
        [NonSerialized] public float LastLikeRewardAt = -999f;
        [NonSerialized] public float LastFollowRewardAt = -999f;
        [NonSerialized] public float LastShareRewardAt = -999f;
        [NonSerialized] public float LastFindDragonAt = -999f;
        [NonSerialized] public int PendingLikes = 0;
    }

    public sealed class PkOutcome
    {
        public DragonPlayerData Attacker;
        public DragonPlayerData Defender;
        public bool AttackerWon;
        public int Rounds;
        public int TotalAttackerDamage;
        public int TotalDefenderDamage;
        public int ExpGained;
        public float AttackerElementMult;
        public float DefenderElementMult;
        public string Summary;
    }
}

