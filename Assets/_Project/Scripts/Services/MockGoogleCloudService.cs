using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace IdleCityTycoon.Services
{
    public interface IAuthCloudService
    {
        void LoginWithGoogle(PlayerSaveData localData, Action<PlayerSaveData> onSynced, Action<PlayerSaveData, PlayerSaveData> onConflictDetected);
        void ResolveConflict(PlayerSaveData chosenData, Action<PlayerSaveData> onResolved);
        void SeedMockCloudSaveForTesting(int cityId, double cash);
    }

    public class MockGoogleCloudService : IAuthCloudService
    {
        private readonly string _mockCloudPath;
        public MockGoogleCloudService() => _mockCloudPath = Path.Combine(Application.persistentDataPath, "mock_google_cloud_save.json");

        public void LoginWithGoogle(PlayerSaveData localData, Action<PlayerSaveData> onSynced, Action<PlayerSaveData, PlayerSaveData> onConflictDetected)
        {
            if (File.Exists(_mockCloudPath))
            {
                var cloudData = JsonUtility.FromJson<PlayerSaveData>(File.ReadAllText(_mockCloudPath, Encoding.UTF8));
                if (cloudData != null && !localData.isGoogleLinked) { onConflictDetected?.Invoke(localData, cloudData); return; }
            }
            localData.userId = "google_uid_demo";
            localData.isGoogleLinked = true;
            File.WriteAllText(_mockCloudPath, JsonUtility.ToJson(localData, true), Encoding.UTF8);
            onSynced?.Invoke(localData);
        }

        public void ResolveConflict(PlayerSaveData chosenData, Action<PlayerSaveData> onResolved)
        {
            chosenData.userId = "google_uid_demo";
            chosenData.isGoogleLinked = true;
            File.WriteAllText(_mockCloudPath, JsonUtility.ToJson(chosenData, true), Encoding.UTF8);
            onResolved?.Invoke(chosenData);
        }

        public void SeedMockCloudSaveForTesting(int cityId, double cash)
        {
            var fake = new PlayerSaveData { userId = "google_uid_demo", isGoogleLinked = true, lastUpdatedUnixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 3600, currentCityId = cityId, totalCash = cash };
            File.WriteAllText(_mockCloudPath, JsonUtility.ToJson(fake, true), Encoding.UTF8);
        }
    }
}
