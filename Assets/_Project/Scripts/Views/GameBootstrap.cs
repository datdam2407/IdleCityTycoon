using System.IO;
using IdleCityTycoon.Core;
using IdleCityTycoon.Modules;
using IdleCityTycoon.Services;
using UnityEngine;

namespace IdleCityTycoon.Views
{
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private TextAsset citiesConfigAsset;
        [SerializeField] private bool simulateExistingCloudData = false;
        private GameStateManager _gameState;
        private PrototypeUIView _uiView;

        private void Awake()
        {
            EventBus.ClearAll();
            string jsonText = LoadConfigJson();
            if (string.IsNullOrEmpty(jsonText)) { Debug.LogError("[GameBootstrap] Thiếu cities_config.json!"); return; }

            var config = JsonUtility.FromJson<GameConfigRoot>(jsonText);
            var authCloud = new MockGoogleCloudService();
            if (simulateExistingCloudData) authCloud.SeedMockCloudSaveForTesting(5, 250000);

            _gameState = new GameStateManager(config, new LocalSaveManager(), new MockAdService(config.adsConfig));
            _gameState.Initialize();

            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) { Debug.LogError("[GameBootstrap] Scene chưa có Canvas!"); return; }
            _uiView = new PrototypeUIView(_gameState, authCloud, canvas);
        }

        private void Update() { _gameState?.Tick(Time.deltaTime); _uiView?.Tick(Time.deltaTime); }
        private void OnApplicationPause(bool pauseStatus) { if (pauseStatus) _gameState?.SaveNow(); }
        private void OnApplicationQuit() => _gameState?.SaveNow();

        private string LoadConfigJson()
        {
            if (citiesConfigAsset != null) return citiesConfigAsset.text;
#if UNITY_EDITOR
            string p = Path.Combine(Application.dataPath, "_Project/Configs/cities_config.json");
            if (File.Exists(p)) return File.ReadAllText(p);
#endif
            return null;
        }
    }
}
