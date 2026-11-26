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

    public enum DragonEvolutionStage
    {
        AuLong = 0,     // Lv.1 - 9
        ThieuLong = 1,  // Lv.10 - 19
        CuLong = 2      // Lv.20+
    }

    public enum SkState
    {
        Exhausted = 0,  // SK == 0 (-50% ATK, cannot initiate PK)
        Normal = 1,     // 1 - 100
        Excited = 2,    // 101 - 149 (+10% ATK - Hung phan)
        Frenzied = 3,   // 150 - 199 (+25% ATK - Cuong no)
        Awakened = 4    // >= 200 (+40% ATK + First Strike - Thuc tinh)
    }

    public sealed class DragonSpecies
    {
        public string Id;
        public string Name;
        public DragonElement Element;
        public DragonElement? SecondaryElement;
        public Color BodyTint;
        public Color AuraColor;

        public bool IsDualElement => SecondaryElement.HasValue;
        public int RarityWeight => IsDualElement ? 1 : 2;

        public DragonSpecies(string id, string name, DragonElement element, Color bodyTint, Color auraColor, DragonElement? secondaryElement = null)
        {
            Id = id;
            Name = name;
            Element = element;
            SecondaryElement = secondaryElement;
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
        public int unlockedCap = 5;
        public int bonusHp = 0;
        public int bonusAtk = 0;
        public int breakthroughHp = 0;
        public int breakthroughAtk = 0;
        public int wins = 0;
        public int losses = 0;
        public long lastActiveUnix = 0;

        [NonSerialized] public float LastPkTime = -999f;
        [NonSerialized] public bool PendingPaidSwap = false;
        [NonSerialized] public float LastLikeRewardAt = -999f;
        [NonSerialized] public float LastFollowRewardAt = -999f;
        [NonSerialized] public float LastShareRewardAt = -999f;
        [NonSerialized] public float LastFindDragonAt = -999f;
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

