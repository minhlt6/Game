using System;
using System.IO;
using UnityEngine;

namespace GrindAndGlory
{
    [Serializable]
    public class GameSaveData
    {
        public int Version = 1;
        public int TotalGold = 300;
        public int UnlockedStage = 1;
        public int LastHero = 0;
        public int LastStage = 1;

        // Cấp nâng cấp vĩnh viễn tại Thương gia xứ Astral (Merchant Shop)
        public int ShopHpLevel = 0;
        public int ShopAtkLevel = 0;
        public int ShopEndLevel = 0;
        public int ShopSpdLevel = 0;

        // Cài đặt âm thanh
        public float BgmVolume = 0.55f;
        public float SfxVolume = 0.75f;

        // Kỷ lục cá nhân cho 3 màn chơi
        public int[] BestKillsPerStage = new int[3];
        public float[] BestClearTimePerStage = new float[3];
        public int TotalRunsCompleted = 0;
    }

    /// <summary>
    /// Hệ thống lưu trữ tiến độ chuẩn JSON (save_data.json trong Application.persistentDataPath),
    /// tự động di trú dữ liệu từ PlayerPrefs cũ và đồng bộ 2 chiều để tương thích mọi Test Case.
    /// </summary>
    public static class SaveSystem
    {
        private const string FileName = "save_data.json";
        private static GameSaveData _cachedData;

        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, FileName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCacheOnDomainEntry()
        {
            _cachedData = null;
        }

        public static GameSaveData Data
        {
            get
            {
                if (_cachedData == null) Load();
                return _cachedData;
            }
        }

        public static GameSaveData Load()
        {
            try
            {
                string path = SaveFilePath;
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        GameSaveData parsed = JsonUtility.FromJson<GameSaveData>(json);
                        if (parsed != null)
                        {
                            EnsureArrayLengths(parsed);
                            _cachedData = parsed;
                            SyncToPlayerPrefs(_cachedData);
                            return _cachedData;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Không thể đọc save_data.json, sẽ tạo mới từ PlayerPrefs: {ex.Message}");
            }

            // Di trú tự động từ PlayerPrefs cũ (nếu có)
            _cachedData = new GameSaveData
            {
                TotalGold = PlayerPrefs.GetInt("GG_TotalGold", 300),
                UnlockedStage = Mathf.Clamp(PlayerPrefs.GetInt("GG_UnlockedStage", 1), 1, 3),
                LastHero = PlayerPrefs.GetInt("GG_LastHero", 0),
                LastStage = Mathf.Clamp(PlayerPrefs.GetInt("GG_LastStage", 1), 1, 3),
                ShopHpLevel = PlayerPrefs.GetInt("GG_Shop_HP", 0),
                ShopAtkLevel = PlayerPrefs.GetInt("GG_Shop_ATK", 0),
                ShopEndLevel = PlayerPrefs.GetInt("GG_Shop_END", 0),
                ShopSpdLevel = PlayerPrefs.GetInt("GG_Shop_SPD", 0),
                BgmVolume = PlayerPrefs.GetFloat("GG_BgmVol", 0.55f),
                SfxVolume = PlayerPrefs.GetFloat("GG_SfxVol", 0.75f)
            };
            EnsureArrayLengths(_cachedData);
            Save();
            return _cachedData;
        }

        public static void Save()
        {
            if (_cachedData == null) _cachedData = new GameSaveData();
            EnsureArrayLengths(_cachedData);
            SyncToPlayerPrefs(_cachedData);

            try
            {
                string path = SaveFilePath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                string json = JsonUtility.ToJson(_cachedData, true);
                File.WriteAllText(path, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Không thể ghi file JSON tại {SaveFilePath}: {ex.Message}");
            }
        }

        public static void SetShopLevel(string prefKey, int level)
        {
            GameSaveData d = Data;
            int clamped = Mathf.Max(0, level);
            switch (prefKey)
            {
                case "GG_Shop_HP": d.ShopHpLevel = clamped; break;
                case "GG_Shop_ATK": d.ShopAtkLevel = clamped; break;
                case "GG_Shop_END": d.ShopEndLevel = clamped; break;
                case "GG_Shop_SPD": d.ShopSpdLevel = clamped; break;
            }
            PlayerPrefs.SetInt(prefKey, clamped);
            Save();
        }

        public static int GetShopLevel(string prefKey)
        {
            // Ưu tiên PlayerPrefs nếu một Test Case hoặc Editor Tool vừa sửa trực tiếp PlayerPrefs
            int prefVal = PlayerPrefs.GetInt(prefKey, -1);
            if (prefVal >= 0) return prefVal;
            GameSaveData d = Data;
            switch (prefKey)
            {
                case "GG_Shop_HP": return d.ShopHpLevel;
                case "GG_Shop_ATK": return d.ShopAtkLevel;
                case "GG_Shop_END": return d.ShopEndLevel;
                case "GG_Shop_SPD": return d.ShopSpdLevel;
                default: return 0;
            }
        }

        public static void RecordStageClear(int stageNumber, int kills, float elapsedSeconds)
        {
            GameSaveData d = Data;
            int idx = Mathf.Clamp(stageNumber - 1, 0, 2);
            if (kills > d.BestKillsPerStage[idx]) d.BestKillsPerStage[idx] = kills;
            if (elapsedSeconds > 0f && (d.BestClearTimePerStage[idx] <= 0.01f || elapsedSeconds < d.BestClearTimePerStage[idx]))
            {
                d.BestClearTimePerStage[idx] = elapsedSeconds;
            }
            if (stageNumber >= d.UnlockedStage && stageNumber < 3)
            {
                d.UnlockedStage = stageNumber + 1;
            }
            d.TotalRunsCompleted++;
            Save();
        }

        public static void ResetAllProgress()
        {
            float keepBgm = Data.BgmVolume;
            float keepSfx = Data.SfxVolume;
            _cachedData = new GameSaveData
            {
                BgmVolume = keepBgm,
                SfxVolume = keepSfx
            };
            EnsureArrayLengths(_cachedData);
            Save();
        }

        private static void EnsureArrayLengths(GameSaveData d)
        {
            if (d.BestKillsPerStage == null || d.BestKillsPerStage.Length != 3)
                d.BestKillsPerStage = new int[3];
            if (d.BestClearTimePerStage == null || d.BestClearTimePerStage.Length != 3)
                d.BestClearTimePerStage = new float[3];
        }

        private static void SyncToPlayerPrefs(GameSaveData d)
        {
            PlayerPrefs.SetInt("GG_TotalGold", d.TotalGold);
            PlayerPrefs.SetInt("GG_UnlockedStage", Mathf.Clamp(d.UnlockedStage, 1, 3));
            PlayerPrefs.SetInt("GG_LastHero", d.LastHero);
            PlayerPrefs.SetInt("GG_LastStage", Mathf.Clamp(d.LastStage, 1, 3));
            PlayerPrefs.SetInt("GG_Shop_HP", d.ShopHpLevel);
            PlayerPrefs.SetInt("GG_Shop_ATK", d.ShopAtkLevel);
            PlayerPrefs.SetInt("GG_Shop_END", d.ShopEndLevel);
            PlayerPrefs.SetInt("GG_Shop_SPD", d.ShopSpdLevel);
            PlayerPrefs.SetFloat("GG_BgmVol", d.BgmVolume);
            PlayerPrefs.SetFloat("GG_SfxVol", d.SfxVolume);
            PlayerPrefs.Save();
        }
    }
}
