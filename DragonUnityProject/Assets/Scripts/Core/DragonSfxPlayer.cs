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
        private float lastRoarAt = -10f;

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
        }

        public void PlayPkIcon(float volume = 0.9f)
        {
            if (pkIconClip == null || source == null) return;
            source.pitch = 1f;
            source.PlayOneShot(pkIconClip, Mathf.Clamp01(volume));
        }

        public void StartPkClashLoop(float volume = 0.65f)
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

        public void PlayBreakthrough(float volume = 0.9f)
        {
            if (breakthroughClip == null || source == null) return;
            source.pitch = 1f;
            source.PlayOneShot(breakthroughClip, Mathf.Clamp01(volume));
        }

        public void PlayRoar(float volume = 0.85f)
        {
            if (roarClip == null || source == null) return;
            if (Time.unscaledTime - lastRoarAt < 0.35f) return;
            lastRoarAt = Time.unscaledTime;
            source.pitch = Random.Range(0.92f, 1.08f);
            source.PlayOneShot(roarClip, Mathf.Clamp01(volume));
        }
    }
}

