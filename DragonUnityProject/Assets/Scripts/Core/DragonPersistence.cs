using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TikTokLiveGame
{
    [Serializable]
    internal sealed class DragonSaveWrapper
    {
        public List<DragonPlayerData> dragons = new();
    }

    public static class DragonPersistence
    {
        private static string SavePath => Path.Combine(Application.persistentDataPath, "dragons_save.json");

        public static List<DragonPlayerData> LoadAll()
        {
            try
            {
                if (!File.Exists(SavePath)) return new List<DragonPlayerData>();
                string json = File.ReadAllText(SavePath);
                if (string.IsNullOrWhiteSpace(json)) return new List<DragonPlayerData>();
                DragonSaveWrapper wrapper = JsonUtility.FromJson<DragonSaveWrapper>(json);
                return wrapper?.dragons ?? new List<DragonPlayerData>();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[DragonPersistence] Load failed: {ex.Message}");
                return new List<DragonPlayerData>();
            }
        }

        public static void SaveAll(IEnumerable<DragonPlayerData> dragons)
        {
            try
            {
                DragonSaveWrapper wrapper = new();
                foreach (DragonPlayerData d in dragons)
                {
                    if (d != null && !d.userId.StartsWith("npc-"))
                        wrapper.dragons.Add(d);
                }
                string json = JsonUtility.ToJson(wrapper, false);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[DragonPersistence] Save failed: {ex.Message}");
            }
        }

        public static void ClearAll()
        {
            try
            {
                if (File.Exists(SavePath))
                    File.Delete(SavePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[DragonPersistence] Clear failed: {ex.Message}");
            }
        }
    }
}

