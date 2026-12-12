using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace IdleCityTycoon.Services
{
    [Serializable]
    public class PlayerSaveData
    {
        public string userId;
        public bool isGoogleLinked;
        public long lastUpdatedUnixTime;
        public int currentCityId = 1;
        public double totalCash;
        public List<string> unlockedCars = new List<string>();
        public List<ModuleProgressState> moduleStates = new List<ModuleProgressState>();

        public ModuleProgressState GetOrCreateModule(string moduleId)
        {
            foreach (var m in moduleStates) if (m.moduleId == moduleId) return m;
            var created = new ModuleProgressState { moduleId = moduleId };
            moduleStates.Add(created);
            return created;
        }

        public int GetUpgradeLevel(string moduleId, string upgradeId)
        {
            foreach (var u in GetOrCreateModule(moduleId).upgrades)
                if (u.upgradeId == upgradeId) return u.level;
            return 0;
        }

        public void SetUpgradeLevel(string moduleId, string upgradeId, int level)
        {
            var mod = GetOrCreateModule(moduleId);
            foreach (var u in mod.upgrades) if (u.upgradeId == upgradeId) { u.level = level; return; }
            mod.upgrades.Add(new UpgradeProgressState { upgradeId = upgradeId, level = level });
        }
    }

    [Serializable] public class ModuleProgressState { public string moduleId; public bool isUnlocked; public bool isCompleted; public List<UpgradeProgressState> upgrades = new List<UpgradeProgressState>(); }
    [Serializable] public class UpgradeProgressState { public string upgradeId; public int level; }

    public class LocalSaveManager
    {
        private readonly string _savePath;
        public LocalSaveManager(string fileName = "idle_city_save.dat") => _savePath = Path.Combine(Application.persistentDataPath, fileName);

        public PlayerSaveData LoadOrCreate(int defaultCityId, double startingCash)
        {
            if (File.Exists(_savePath))
            {
                try
                {
                    string json = Encoding.UTF8.GetString(Convert.FromBase64String(File.ReadAllText(_savePath, Encoding.UTF8)));
                    var data = JsonUtility.FromJson<PlayerSaveData>(json);
                    if (data != null && !string.IsNullOrEmpty(data.userId)) return data;
                }
                catch (Exception e) { Debug.LogWarning($"[LocalSave] Tạo save mới: {e.Message}"); }
            }
            return new PlayerSaveData
            {
                userId = "guest_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                isGoogleLinked = false,
                lastUpdatedUnixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                currentCityId = defaultCityId,
                totalCash = startingCash
            };
        }

        public void Save(PlayerSaveData data)
        {
            if (data == null) return;
            data.lastUpdatedUnixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonUtility.ToJson(data)));
            File.WriteAllText(_savePath, encoded, Encoding.UTF8);
        }
    }
}
