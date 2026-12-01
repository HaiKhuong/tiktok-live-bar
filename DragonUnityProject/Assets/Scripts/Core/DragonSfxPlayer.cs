using UnityEngine;

namespace TikTokLiveGame
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class DragonSfxPlayer : MonoBehaviour
    {
        public static DragonSfxPlayer Instance { get; private set; }

        private AudioSource source;
        private AudioSource clashLoopSource;
        private AudioClip roarClip;
        private AudioClip breakthroughClip;
        private AudioClip pkClashClip;
        private AudioClip pkIconClip;
        private AudioClip levelUpClip;
        private float lastLevelUpAt = -10f;
        private AudioClip vipGiftClip;
        private float lastVipGiftAt = -10f;
        private AudioClip[] pkPunchClips;
        private AudioClip skillHoaClip;
        private AudioClip skillThuyClip;
        private AudioClip skillDiaClip;
        private AudioClip skillLoiClip;
        private AudioClip skillQuangClip;
        private AudioClip skillAmClip;
        private AudioClip skillPhongClip;
        private float lastRoarAt = -10f;
        private float lastMoveSfxAt = -10f;
        private int lastPkPunchIndex = -1;
        private readonly System.Collections.Generic.Dictionary<string, AudioClip> moveClips = new();

        private void Awake()
        {
            Instance = this;
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            GameObject clashObj = new("PkClashLoop");
            clashObj.transform.SetParent(transform, false);
            clashLoopSource = clashObj.AddComponent<AudioSource>();
            clashLoopSource.playOnAwake = false;
            clashLoopSource.spatialBlend = 0f;
            clashLoopSource.loop = true;

            roarClip = Resources.Load<AudioClip>("Audio/dragon_roar");
            breakthroughClip = Resources.Load<AudioClip>("Audio/sfx_breakthrough");
            pkClashClip = Resources.Load<AudioClip>("Audio/sfx_pk_clash");
            pkIconClip = Resources.Load<AudioClip>("Audio/sfx_pk_icon");
            levelUpClip = Resources.Load<AudioClip>("Audio/sfx_level_up");
            vipGiftClip = Resources.Load<AudioClip>("Audio/sfx_vip_gift");
            pkPunchClips = new[]
            {
                Resources.Load<AudioClip>("Audio/sfx_pk_punch_1"),
                Resources.Load<AudioClip>("Audio/sfx_pk_punch_2"),
                Resources.Load<AudioClip>("Audio/sfx_pk_punch_3")
            };
            skillHoaClip = Resources.Load<AudioClip>("Audio/sfx_skill_hoa");
            skillThuyClip = Resources.Load<AudioClip>("Audio/sfx_skill_thuy");
            skillDiaClip = Resources.Load<AudioClip>("Audio/sfx_skill_dia");
            skillLoiClip = Resources.Load<AudioClip>("Audio/sfx_skill_loi");
            skillQuangClip = Resources.Load<AudioClip>("Audio/sfx_skill_quang");
            skillAmClip = Resources.Load<AudioClip>("Audio/sfx_skill_am");
            skillPhongClip = Resources.Load<AudioClip>("Audio/sfx_skill_phong");
        }

        public void PlayPkIcon(float volume = 0.5f)
        {
            if (pkIconClip == null || source == null) return;
            source.pitch = 1f;
            source.PlayOneShot(pkIconClip, Mathf.Clamp01(volume));
        }

        public void StartPkClashLoop(float volume = 0.38f)
        {
            if (pkClashClip == null || clashLoopSource == null) return;
            clashLoopSource.clip = pkClashClip;
            clashLoopSource.volume = Mathf.Clamp01(volume);
            clashLoopSource.pitch = 1f;
            if (!clashLoopSource.isPlaying)
                clashLoopSource.Play();
        }

        public void StopPkClashLoop()
        {
            if (clashLoopSource != null && clashLoopSource.isPlaying)
                clashLoopSource.Stop();
        }

        public void PlayBreakthrough(float volume = 0.55f)
        {
            if (breakthroughClip == null || source == null) return;
            source.pitch = 1f;
            source.PlayOneShot(breakthroughClip, Mathf.Clamp01(volume));
        }

        public void PlayRoar(float volume = 0.5f)
        {
            if (roarClip == null || source == null) return;
            if (Time.unscaledTime - lastRoarAt < 0.35f) return;
            lastRoarAt = Time.unscaledTime;
            source.pitch = Random.Range(0.92f, 1.08f);
            source.PlayOneShot(roarClip, Mathf.Clamp01(volume));
        }

        public void PlayVipGift(float volume = 0.48f)
        {
            if (vipGiftClip == null || source == null) return;
            // Gift combos can arrive in rapid bursts; avoid stacking the same jingle.
            if (Time.unscaledTime - lastVipGiftAt < 0.6f) return;
            lastVipGiftAt = Time.unscaledTime;
            source.pitch = 1f;
            source.PlayOneShot(vipGiftClip, Mathf.Clamp01(volume));
        }

        public void PlayLevelUp(float volume = 0.2f)
        {
            if (levelUpClip == null || source == null) return;
            // Avoid stacking multiple level-up jingles in the same frame (e.g., EXP rain / Boss end).
            if (Time.unscaledTime - lastLevelUpAt < 0.6f) return;
            lastLevelUpAt = Time.unscaledTime;
            source.pitch = 1f;
            source.PlayOneShot(levelUpClip, Mathf.Clamp01(volume));
        }

        public void PlayPkPunchRandom(float volume = 0.2f)
        {
            if (source == null || pkPunchClips == null || pkPunchClips.Length == 0) return;

            int validCount = 0;
            for (int i = 0; i < pkPunchClips.Length; i++)
            {
                if (pkPunchClips[i] != null) validCount++;
            }
            if (validCount == 0) return;

            int picked = Random.Range(0, pkPunchClips.Length);
            int guard = 0;
            while (guard < 8 && (pkPunchClips[picked] == null || (validCount > 1 && picked == lastPkPunchIndex)))
            {
                picked = Random.Range(0, pkPunchClips.Length);
                guard++;
            }
            if (pkPunchClips[picked] == null) return;

            lastPkPunchIndex = picked;
            source.pitch = Random.Range(0.96f, 1.04f);
            source.PlayOneShot(pkPunchClips[picked], Mathf.Clamp01(volume));
        }

        public bool PlayElementSkill(DragonElement element, float volume = 0.25f)
        {
            AudioClip clip = element switch
            {
                DragonElement.Hoa => skillHoaClip,
                DragonElement.Thuy => skillThuyClip,
                DragonElement.Dia => skillDiaClip,
                DragonElement.Loi => skillLoiClip,
                DragonElement.Quang => skillQuangClip,
                DragonElement.Am => skillAmClip,
                DragonElement.Phong => skillPhongClip,
                _ => null
            };
            if (clip == null || source == null) return false;
            float gain = element == DragonElement.Dia ? 0.78f : 1f;
            source.pitch = Random.Range(0.97f, 1.03f);
            source.PlayOneShot(clip, Mathf.Clamp01(volume * gain));
            return true;
        }

        public bool PlayDragonMove(string speciesId, int tier = 1, float volume = 0.36f)
        {
            if (source == null || string.IsNullOrEmpty(speciesId)) return false;
            if (Time.unscaledTime - lastMoveSfxAt < 1.6f) return false;

            string key = $"{speciesId}_tier{tier}";
            if (!moveClips.TryGetValue(key, out AudioClip clip))
            {
                clip = Resources.Load<AudioClip>($"Audio/sfx_move_{speciesId}_tier{tier}")
                       ?? Resources.Load<AudioClip>($"Audio/sfx_move_{speciesId}");
                moveClips[key] = clip;
            }
            if (clip == null) return false;

            lastMoveSfxAt = Time.unscaledTime;
            source.pitch = Random.Range(0.97f, 1.03f);
            source.PlayOneShot(clip, Mathf.Clamp01(volume));
            return true;
        }
    }
}

