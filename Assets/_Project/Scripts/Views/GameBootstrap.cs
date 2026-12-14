using System.Collections.Generic;
using System.IO;
using IdleCityTycoon.Core;
using IdleCityTycoon.Modules;
using IdleCityTycoon.Services;
using UnityEngine;

namespace IdleCityTycoon.Views
{
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Cấu hình dữ liệu")]
        [SerializeField] private TextAsset citiesConfigAsset;
        [SerializeField] private bool simulateExistingCloudData = false;

        [Header("Nhân vật 3D từ Asset Store")]
        [SerializeField] private GameObject staffPrefab;
        [SerializeField] private GameObject guestPrefab;
        [SerializeField] private GameObject vipPrefab;
        [SerializeField] private GameObject residentPrefab;

        [Header("Animation Walk / Idle từ gói Asset Store")]
        [SerializeField] private AnimationClip walkAnimationClip;
        [SerializeField] private AnimationClip idleAnimationClip;
        [SerializeField] private bool forceUnlitFor2DRenderer = true;

        private GameStateManager _gameState;
        private PrototypeUIView _uiView;
        private Character3DStudio _charStudio;
        private RestaurantFoodBinder _foodBinder;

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
            _charStudio = new Character3DStudio(staffPrefab, guestPrefab, vipPrefab, residentPrefab, walkAnimationClip, idleAnimationClip, forceUnlitFor2DRenderer);
            _charStudio.AttachToCanvas(canvas);
            _foodBinder = new RestaurantFoodBinder(canvas);
        }

        private void Update()
        {
            _gameState?.Tick(Time.deltaTime);
            _uiView?.Tick(Time.deltaTime);
            _charStudio?.Tick(Time.deltaTime);
            _foodBinder?.Tick(Time.deltaTime);
        }

        private void OnApplicationPause(bool pauseStatus) { if (pauseStatus) _gameState?.SaveNow(); }
        private void OnApplicationQuit() => _gameState?.SaveNow();
        private void OnDestroy() => _charStudio?.Dispose();

        private string LoadConfigJson()
        {
            if (citiesConfigAsset != null) return citiesConfigAsset.text;
#if UNITY_EDITOR
            string p = Path.Combine(Application.dataPath, "_Project/Configs/cities_config.json");
            if (File.Exists(p)) return File.ReadAllText(p);
#endif
            return null;
        }

#if UNITY_EDITOR
        [ContextMenu("Xóa Save & Chơi lại từ đầu (Clear Cache)")]
        private void ClearLocalAndMockCloudSave()
        {
            string localPath = Path.Combine(Application.persistentDataPath, "idle_city_save.dat");
            string cloudPath = Path.Combine(Application.persistentDataPath, "mock_google_cloud_save.json");
            if (File.Exists(localPath)) File.Delete(localPath);
            if (File.Exists(cloudPath)) File.Delete(cloudPath);
            PlayerPrefs.DeleteAll(); PlayerPrefs.Save();
            Debug.Log("[GameBootstrap] Đã xóa Save tại: " + Application.persistentDataPath);
        }

        [ContextMenu("Tự động tìm 3D Prefabs & Walk/Idle Animations")]
        private void AutoFindAssets()
        {
            var models = new List<GameObject>();
            foreach (string filter in new[] { "t:Prefab", "t:Model" })
            {
                foreach (var g in UnityEditor.AssetDatabase.FindAssets(filter, new[] { "Assets" }))
                {
                    string path = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
                    if (path.StartsWith("Assets/_Project") || path.StartsWith("Assets/ThirdParty")) continue;
                    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (go == null || models.Contains(go)) continue;
                    if (go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null || go.GetComponentInChildren<Animator>(true) != null)
                        models.Add(go);
                }
                if (models.Count >= 4) break;
            }

            if (models.Count > 0)
            {
                staffPrefab = models[0];
                guestPrefab = models[1 % models.Count];
                vipPrefab = models[2 % models.Count];
                residentPrefab = models[3 % models.Count];
            }

            walkAnimationClip = null; idleAnimationClip = null;
            AnimationClip firstFound = null;
            foreach (var g in UnityEditor.AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets" }))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
                if (path.StartsWith("Assets/_Project") || path.StartsWith("Assets/ThirdParty")) continue;
                foreach (var obj in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(obj is AnimationClip clip) || clip.name.StartsWith("__preview__")) continue;
                    if (firstFound == null) firstFound = clip;
                    string n = clip.name.ToLowerInvariant();
                    if (walkAnimationClip == null && (n.Contains("walk") || n.Contains("run") || n.Contains("move"))) walkAnimationClip = clip;
                    if (idleAnimationClip == null && (n.Contains("idle") || n.Contains("stand") || n.Contains("breath"))) idleAnimationClip = clip;
                }
            }
            if (walkAnimationClip == null) walkAnimationClip = firstFound;
            if (idleAnimationClip == null) idleAnimationClip = firstFound;

            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log("[GameBootstrap] Tìm thấy " + models.Count + " nhân vật. Staff=" + (staffPrefab ? staffPrefab.name : "NONE") +
                " | Walk=" + (walkAnimationClip ? walkAnimationClip.name : "NONE") + " | Idle=" + (idleAnimationClip ? idleAnimationClip.name : "NONE"));
        }
#endif
    }
}
