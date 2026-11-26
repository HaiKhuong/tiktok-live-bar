using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace TikTokLiveGame
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class DragonVoicePlayer : MonoBehaviour
    {
        public static DragonVoicePlayer Instance { get; private set; }

        private const int MaxQueueSize = 30;
        private const int MaxLowQueueSize = 5;
        private const float MaxWaitSeconds = 60f;
        private const int MaxCacheSize = 200;
        private const float VoiceSpeed = 1.2f;

        private readonly Queue<VoiceLine> priorityQueue = new();
        private readonly Queue<VoiceLine> normalQueue = new();
        private readonly Queue<VoiceLine> lowQueue = new();
        private readonly Dictionary<string, AudioClip> clipCache = new();
        private readonly Dictionary<string, AudioClip> pinnedCache = new();
        private readonly Queue<string> cacheOrder = new();
        private string diskCacheDir;

        private AudioSource audioSource;
        private bool isSpeaking;
        private float lastVoiceEndedAt;

        public bool IsBusy => isSpeaking || priorityQueue.Count > 0 || normalQueue.Count > 0 || lowQueue.Count > 0;
        public float IdleSeconds => IsBusy ? 0f : Mathf.Max(0f, Time.unscaledTime - lastVoiceEndedAt);

        private void Awake()
        {
            Instance = this;
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            lastVoiceEndedAt = Time.unscaledTime;
            diskCacheDir = Path.Combine(Application.persistentDataPath, "voice_cache");
        }

        public void Say(string text, bool priority = false, bool persistCache = false, string replaceTag = null)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            string clean = text.Trim();

            Queue<VoiceLine> target = priority ? priorityQueue : normalQueue;
            if (!string.IsNullOrEmpty(replaceTag) && target.Count > 0)
            {
                int count = target.Count;
                for (int i = 0; i < count; i++)
                {
                    VoiceLine existing = target.Dequeue();
                    if (existing.ReplaceTag != replaceTag)
                        target.Enqueue(existing);
                }
            }
            if (target.Count >= MaxQueueSize) target.Dequeue();
            target.Enqueue(new VoiceLine { Text = clean, EnqueuedAt = Time.unscaledTime, PersistCache = persistCache, ReplaceTag = replaceTag });

            if (!isSpeaking)
                StartCoroutine(ProcessQueue());
        }

        public void SayLow(string text, bool persistCache = false)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            string clean = text.Trim();
            if (lowQueue.Count >= MaxLowQueueSize) lowQueue.Dequeue();
            lowQueue.Enqueue(new VoiceLine { Text = clean, EnqueuedAt = Time.unscaledTime, PersistCache = persistCache });

            if (!isSpeaking)
                StartCoroutine(ProcessQueue());
        }

        public void InterruptAndSay(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            StopAllCoroutines();
            priorityQueue.Clear();
            normalQueue.Clear();
            lowQueue.Clear();
            if (audioSource != null)
            {
                audioSource.Stop();
                audioSource.clip = null;
            }
            isSpeaking = false;
            Say(text, true);
        }

        private IEnumerator ProcessQueue()
        {
            isSpeaking = true;
            while (priorityQueue.Count > 0 || normalQueue.Count > 0 || lowQueue.Count > 0)
            {
                VoiceLine line = priorityQueue.Count > 0
                    ? priorityQueue.Dequeue()
                    : normalQueue.Count > 0
                        ? normalQueue.Dequeue()
                        : lowQueue.Dequeue();
                if (Time.unscaledTime - line.EnqueuedAt > MaxWaitSeconds) continue;

                AudioClip clip = null;
                if (pinnedCache.TryGetValue(line.Text, out AudioClip pinned) && pinned != null)
                {
                    clip = pinned;
                }
                else if (clipCache.TryGetValue(line.Text, out AudioClip cached) && cached != null)
                {
                    clip = cached;
                }
                else if (line.PersistCache)
                {
                    string diskPath = GetDiskCachePath(line.Text);
                    if (File.Exists(diskPath))
                    {
                        yield return LoadAudioClipFromFile(diskPath, result => clip = result);
                        if (clip != null) pinnedCache[line.Text] = clip;
                    }
                    if (clip == null)
                    {
                        yield return FetchAndPersistTtsClip(line.Text, diskPath, result => clip = result);
                        if (clip != null) pinnedCache[line.Text] = clip;
                    }
                }
                else
                {
                    yield return FetchTtsClip(line.Text, result => clip = result);
                    if (clip != null) CacheClip(line.Text, clip);
                }

                if (clip != null && audioSource != null)
                {
                    audioSource.clip = clip;
                    audioSource.pitch = VoiceSpeed;
                    audioSource.Play();
                    float endWait = Time.unscaledTime + (clip.length / VoiceSpeed) + 0.35f;
                    while (audioSource.isPlaying && Time.unscaledTime < endWait)
                        yield return null;
                    lastVoiceEndedAt = Time.unscaledTime;
                }
            }
            lastVoiceEndedAt = Time.unscaledTime;
            isSpeaking = false;
        }

        private IEnumerator FetchTtsClip(string text, Action<AudioClip> onDone)
        {
            string url = $"https://translate.google.com/translate_tts?ie=UTF-8&tl=vi&client=tw-ob&q={UnityWebRequest.EscapeURL(text)}";
            using UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.MPEG);
            req.timeout = 12;
            req.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            req.SetRequestHeader("Referer", "https://translate.google.com/");
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                AudioClip clip = DownloadHandlerAudioClip.GetContent(req);
                if (clip != null && clip.length > 0.05f)
                {
                    onDone?.Invoke(clip);
                    yield break;
                }
            }
            else
            {
                Debug.LogWarning($"[DragonVoicePlayer] TTS error: {req.error}");
            }
            onDone?.Invoke(null);
        }

        private IEnumerator FetchAndPersistTtsClip(string text, string diskPath, Action<AudioClip> onDone)
        {
            string url = $"https://translate.google.com/translate_tts?ie=UTF-8&tl=vi&client=tw-ob&q={UnityWebRequest.EscapeURL(text)}";
            using UnityWebRequest req = UnityWebRequest.Get(url);
            req.timeout = 12;
            req.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            req.SetRequestHeader("Referer", "https://translate.google.com/");
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success && req.downloadHandler != null && req.downloadHandler.data != null && req.downloadHandler.data.Length > 128)
            {
                try
                {
                    if (!Directory.Exists(diskCacheDir))
                        Directory.CreateDirectory(diskCacheDir);
                    File.WriteAllBytes(diskPath, req.downloadHandler.data);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[DragonVoicePlayer] Cache write error: {ex.Message}");
                }

                if (File.Exists(diskPath))
                {
                    AudioClip loaded = null;
                    yield return LoadAudioClipFromFile(diskPath, result => loaded = result);
                    if (loaded != null)
                    {
                        onDone?.Invoke(loaded);
                        yield break;
                    }
                }
            }
            else
            {
                Debug.LogWarning($"[DragonVoicePlayer] TTS error: {req.error}");
            }
            onDone?.Invoke(null);
        }

        private IEnumerator LoadAudioClipFromFile(string diskPath, Action<AudioClip> onDone)
        {
            string uri = new Uri(diskPath).AbsoluteUri;
            using UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG);
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                AudioClip clip = DownloadHandlerAudioClip.GetContent(req);
                if (clip != null && clip.length > 0.05f)
                {
                    onDone?.Invoke(clip);
                    yield break;
                }
            }
            onDone?.Invoke(null);
        }

        private string GetDiskCachePath(string text)
        {
            using SHA256 sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            StringBuilder sb = new(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++)
                sb.Append(hash[i].ToString("x2"));
            return Path.Combine(diskCacheDir, sb + ".mp3");
        }

        private void CacheClip(string key, AudioClip clip)
        {
            if (clipCache.ContainsKey(key)) return;
            clipCache[key] = clip;
            cacheOrder.Enqueue(key);
            while (cacheOrder.Count > MaxCacheSize)
            {
                string oldest = cacheOrder.Dequeue();
                clipCache.Remove(oldest);
            }
        }

        private struct VoiceLine
        {
            public string Text;
            public float EnqueuedAt;
            public bool PersistCache;
            public string ReplaceTag;
        }
    }
}

