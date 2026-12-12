using System;
using IdleCityTycoon.Core;
using IdleCityTycoon.Modules;
using IdleCityTycoon.Services;
using UnityEngine;
using UnityEngine.UI;

namespace IdleCityTycoon.Views
{
    public class PrototypeUIView
    {
        private readonly GameStateManager _game;
        private readonly IAuthCloudService _authCloud;
        private readonly Font _font;
        private CityStageView _stageView;
        private Text _cityTitleText, _cashText, _incomeText, _loginBtnText, _toastText;
        private Transform _tabContainer, _contentContainer;
        private GameObject _rewardBannerObj, _popupOverlay;
        private Text _rewardBannerText, _popupTitle, _popupBody, _popupPrimaryBtnText, _popupSecondaryBtnText;
        private Button _popupPrimaryBtn, _popupSecondaryBtn;
        private string _selectedTabId;
        private float _toastTimer;

        public PrototypeUIView(GameStateManager game, IAuthCloudService authCloud, Canvas rootCanvas)
        {
            _game = game; _authCloud = authCloud;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildLayout(rootCanvas.transform);
            SubscribeEvents();
            RefreshAll();
        }

        public void Tick(float deltaTime)
        {
            _stageView?.Tick(deltaTime);
            if (_toastTimer > 0)
            {
                _toastTimer -= deltaTime;
                if (_toastTimer <= 0 && _toastText != null) _toastText.transform.parent.gameObject.SetActive(false);
            }
        }

        private void SubscribeEvents()
        {
            EventBus.OnCashChanged += UpdateHeaderCash;
            EventBus.OnIncomeChanged += UpdateHeaderIncome;
            EventBus.OnUpgradePurchased += (_, __, ___) => RefreshContentAndStage();
            EventBus.OnModuleUnlocked += _ => { RefreshTabs(); RefreshContentAndStage(); };
            EventBus.OnModuleCompleted += _ => { RefreshTabs(); RefreshContentAndStage(); };
            EventBus.OnStateReloaded += RefreshAll;
            EventBus.OnNotification += ShowToast;
            EventBus.OnRewardedOfferAvailable += ShowRewardBanner;
            EventBus.OnOutOfCash += ShowOutOfCashPopup;
        }

        private void RefreshAll()
        {
            var city = _game.GetCurrentCity();
            _cityTitleText.text = $"Thành phố {city.cityId}: {city.cityName}";
            _loginBtnText.text = _game.SaveData.isGoogleLinked ? "Google: Đã kết nối" : "Đăng nhập Google";
            if (string.IsNullOrEmpty(_selectedTabId) && city.modules.Count > 0) _selectedTabId = city.modules[0].moduleId;
            UpdateHeaderCash(_game.SaveData.totalCash);
            UpdateHeaderIncome(_game.GetTotalIncomePerSec());
            RefreshTabs();
            RefreshContentAndStage();
        }

        private void RefreshContentAndStage()
        {
            _stageView?.RenderTab(_selectedTabId);
            RefreshContent();
        }

        private void UpdateHeaderCash(double cash) { if (_cashText != null) _cashText.text = $"Vàng: {BigNumberFormatter.Format(cash)}"; }
        private void UpdateHeaderIncome(double income) { if (_incomeText != null) _incomeText.text = $"Thu nhập: +{BigNumberFormatter.Format(income)}/giây  (x{_game.GetGlobalBonusMultiplier():0.##})"; }

        private void RefreshTabs()
        {
            ClearChildren(_tabContainer);
            foreach (var mod in _game.GetCurrentCity().modules)
            {
                var state = _game.SaveData.GetOrCreateModule(mod.moduleId);
                string tag = state.isCompleted ? " [Xong]" : (state.isUnlocked ? "" : " [Khóa]");
                Color bg = _selectedTabId == mod.moduleId ? new Color(0.18f, 0.55f, 0.85f) : new Color(0.22f, 0.25f, 0.30f);
                string id = mod.moduleId;
                CreateButton(_tabContainer, mod.moduleName + tag, bg, 22, () => { _selectedTabId = id; RefreshTabs(); RefreshContentAndStage(); });
            }
            Color carBg = _selectedTabId == "SHOWROOM" ? new Color(0.85f, 0.45f, 0.15f) : new Color(0.32f, 0.25f, 0.22f);
            CreateButton(_tabContainer, "Showroom Xe", carBg, 22, () => { _selectedTabId = "SHOWROOM"; RefreshTabs(); RefreshContentAndStage(); });
        }

        private void RefreshContent()
        {
            ClearChildren(_contentContainer);
            var city = _game.GetCurrentCity();
            if (_selectedTabId == "SHOWROOM")
            {
                bool ready = _game.AreAllModulesCompleted();
                string status = ready ? "Tất cả công trình đã hoàn thiện! Mua xe để chạy sang thành phố mới." : "Nâng cấp tối đa Coffee, Sushi và Nhà ở trước khi mua xe.";
                CreateCard($"Xe chuyển màn: {city.transitionCar.carName}", status, $"Mua xe ({BigNumberFormatter.Format(city.transitionCar.unlockCost)})", ready ? new Color(0.9f, 0.5f, 0.1f) : new Color(0.4f, 0.4f, 0.4f), () => _game.TryBuyTransitionCar());
                return;
            }

            ModuleConfig mod = null;
            foreach (var m in city.modules) if (m.moduleId == _selectedTabId) { mod = m; break; }
            if (mod == null) return;
            var state = _game.SaveData.GetOrCreateModule(mod.moduleId);

            if (!state.isUnlocked)
            {
                CreateCard($"Mở khóa {mod.moduleName}", $"Loại: {mod.moduleType} | Cần {BigNumberFormatter.Format(mod.unlockCost)} vàng.", $"Mở ({BigNumberFormatter.Format(mod.unlockCost)})", new Color(0.2f, 0.65f, 0.35f), () => _game.TryUnlockModule(mod.moduleId));
                return;
            }

            foreach (var upg in mod.upgrades)
            {
                int lvl = _game.SaveData.GetUpgradeLevel(mod.moduleId, upg.upgradeId);
                bool isMax = lvl >= upg.maxLevel;
                double cost = EconomyFormula.GetUpgradeCost(upg, lvl);
                string detail = mod.moduleType == "Decoration" ? $"Cấp {lvl}/{upg.maxLevel} | +{upg.globalIncomeBonusPercent}% tổng thu nhập" : $"Cấp {lvl}/{upg.maxLevel} | Hiện tại: +{BigNumberFormatter.Format(EconomyFormula.GetUpgradeIncomePerSec(upg, lvl))}/s";
                string id = upg.upgradeId;
                CreateCard(upg.name, detail, isMax ? "TỐI ĐA" : $"Nâng ({BigNumberFormatter.Format(cost)})", isMax ? new Color(0.4f, 0.4f, 0.4f) : new Color(0.18f, 0.65f, 0.35f), () => { if (!isMax) _game.TryBuyUpgrade(mod.moduleId, id); });
            }
        }

        private void OnLoginButtonClicked()
        {
            if (_game.SaveData.isGoogleLinked) { ShowToast("Tài khoản đã đồng bộ với Google!"); return; }
            _authCloud.LoginWithGoogle(_game.SaveData,
                synced => { _game.ApplyExternalSaveData(synced); ShowToast("Đăng nhập Google thành công & đã lưu Cloud!"); },
                (localData, cloudData) => ShowPopup("Phát hiện dữ liệu Cloud",
                    $"Trên máy: TP {localData.currentCityId} - {BigNumberFormatter.Format(localData.totalCash)} vàng\nTrên Cloud: TP {cloudData.currentCityId} - {BigNumberFormatter.Format(cloudData.totalCash)} vàng\n\nChọn bản lưu muốn giữ?",
                    "Dùng bản Máy", () => _authCloud.ResolveConflict(localData, d => { _game.ApplyExternalSaveData(d); ShowToast("Đã giữ bản trên máy!"); }),
                    "Dùng bản Cloud", () => _authCloud.ResolveConflict(cloudData, d => { _game.ApplyExternalSaveData(d); ShowToast("Đã tải dữ liệu từ Cloud!"); })));
        }

        private void ShowRewardBanner(double amount) { _rewardBannerText.text = $"Nhà đầu tư ghé thăm! Xem QC nhận +{BigNumberFormatter.Format(amount)} vàng"; _rewardBannerObj.SetActive(true); }
        private void ShowOutOfCashPopup(double targetCost, double reward) => ShowPopup("Không đủ vàng!", $"Bạn cần {BigNumberFormatter.Format(targetCost)} vàng.\nXem quảng cáo nhận ngay +{BigNumberFormatter.Format(reward)} vàng?", $"Xem QC (+{BigNumberFormatter.Format(reward)})", () => _game.WatchRewardedAdForCash("Hết tiền", targetCost), "Để sau", null);
        private void ShowToast(string msg) { _toastText.text = msg; _toastText.transform.parent.gameObject.SetActive(true); _toastTimer = 3.5f; }

        private void ShowPopup(string title, string body, string primaryLabel, Action onPrimary, string secondaryLabel, Action onSecondary)
        {
            _popupTitle.text = title; _popupBody.text = body;
            _popupPrimaryBtnText.text = primaryLabel; _popupSecondaryBtnText.text = secondaryLabel;
            _popupPrimaryBtn.onClick.RemoveAllListeners(); _popupPrimaryBtn.onClick.AddListener(() => { _popupOverlay.SetActive(false); onPrimary?.Invoke(); });
            _popupSecondaryBtn.onClick.RemoveAllListeners(); _popupSecondaryBtn.onClick.AddListener(() => { _popupOverlay.SetActive(false); onSecondary?.Invoke(); });
            _popupOverlay.SetActive(true);
        }

        private void BuildLayout(Transform parent)
        {
            var root = CreatePanel(parent, "PrototypeRoot", new Color(0.10f, 0.12f, 0.16f));
            StretchFull(root.GetComponent<RectTransform>());
            ConfigureVertical(root, new RectOffset(24, 24, 46, 28), 16, false);

            var header = CreatePanel(root.transform, "Header", new Color(0.16f, 0.19f, 0.25f));
            AddLayoutElement(header, minHeight: 225, flexibleHeight: 0);
            ConfigureVertical(header, new RectOffset(20, 20, 14, 14), 8, false);
            _cityTitleText = CreateText(header.transform, "Thành phố 1", 32, FontStyle.Bold, Color.white);
            _cashText = CreateText(header.transform, "Vàng: 0", 40, FontStyle.Bold, new Color(1f, 0.85f, 0.25f));
            _incomeText = CreateText(header.transform, "Thu nhập: +0/s", 24, FontStyle.Normal, new Color(0.6f, 0.95f, 0.65f));

            var topBtnRow = new GameObject("TopButtons", typeof(RectTransform));
            topBtnRow.transform.SetParent(header.transform, false);
            ConfigureHorizontal(topBtnRow, new RectOffset(0, 0, 0, 0), 12, true, true);
            AddLayoutElement(topBtnRow, minHeight: 58, flexibleHeight: 0);
            _loginBtnText = CreateButton(topBtnRow.transform, "Đăng nhập Google", new Color(0.25f, 0.45f, 0.85f), 22, OnLoginButtonClicked).GetComponentInChildren<Text>();
            CreateButton(topBtnRow.transform, "Test QC (+Vàng)", new Color(0.65f, 0.35f, 0.75f), 22, () => _game.WatchRewardedAdForCash("Test Rewarded"));

            _stageView = new CityStageView(_game, root.transform, _font);

            var tabBar = CreatePanel(root.transform, "TabBar", Color.clear);
            AddLayoutElement(tabBar, minHeight: 84, flexibleHeight: 0);
            ConfigureHorizontal(tabBar, new RectOffset(0, 0, 0, 0), 10, true, true);
            _tabContainer = tabBar.transform;

            var contentPanel = CreatePanel(root.transform, "ContentPanel", new Color(0.14f, 0.16f, 0.21f));
            AddLayoutElement(contentPanel, flexibleHeight: 1);
            ConfigureVertical(contentPanel, new RectOffset(18, 18, 18, 18), 16, false);
            _contentContainer = contentPanel.transform;

            _rewardBannerObj = CreatePanel(parent, "RewardBanner", new Color(0.88f, 0.52f, 0.08f));
            var rRt = _rewardBannerObj.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.06f, 0.78f); rRt.anchorMax = new Vector2(0.94f, 0.83f);
            rRt.offsetMin = Vector2.zero; rRt.offsetMax = Vector2.zero;
            _rewardBannerObj.AddComponent<Button>().onClick.AddListener(() => { _rewardBannerObj.SetActive(false); _game.WatchRewardedAdForCash("Đề xuất 5 phút"); });
            _rewardBannerText = CreateText(_rewardBannerObj.transform, "", 24, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            StretchFull(_rewardBannerText.GetComponent<RectTransform>());
            _rewardBannerObj.SetActive(false);

            var toastPanel = CreatePanel(parent, "ToastPanel", new Color(0f, 0f, 0f, 0.88f));
            var toastRt = toastPanel.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(0.05f, 0.03f); toastRt.anchorMax = new Vector2(0.95f, 0.09f);
            toastRt.offsetMin = Vector2.zero; toastRt.offsetMax = Vector2.zero;
            _toastText = CreateText(toastPanel.transform, "", 25, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            StretchFull(_toastText.GetComponent<RectTransform>());
            toastPanel.SetActive(false);

            _popupOverlay = CreatePanel(parent, "PopupOverlay", new Color(0f, 0f, 0f, 0.78f));
            StretchFull(_popupOverlay.GetComponent<RectTransform>());
            var box = CreatePanel(_popupOverlay.transform, "PopupBox", new Color(0.18f, 0.21f, 0.28f));
            var rt = box.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.08f, 0.30f); rt.anchorMax = new Vector2(0.92f, 0.70f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            ConfigureVertical(box, new RectOffset(32, 32, 32, 32), 24, false);
            _popupTitle = CreateText(box.transform, "Thông báo", 36, FontStyle.Bold, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleCenter);
            _popupBody = CreateText(box.transform, "", 28, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
            AddLayoutElement(_popupBody.gameObject, flexibleHeight: 1);
            var btnRow = new GameObject("PopupButtons", typeof(RectTransform));
            btnRow.transform.SetParent(box.transform, false);
            ConfigureHorizontal(btnRow, new RectOffset(0, 0, 0, 0), 18, true, true);
            AddLayoutElement(btnRow, minHeight: 85, flexibleHeight: 0);
            _popupSecondaryBtn = CreateButton(btnRow.transform, "Đóng", new Color(0.4f, 0.42f, 0.48f), 26, null);
            _popupSecondaryBtnText = _popupSecondaryBtn.GetComponentInChildren<Text>();
            _popupPrimaryBtn = CreateButton(btnRow.transform, "Đồng ý", new Color(0.18f, 0.65f, 0.35f), 26, null);
            _popupPrimaryBtnText = _popupPrimaryBtn.GetComponentInChildren<Text>();
            _popupOverlay.SetActive(false);
        }

        private void CreateCard(string title, string subtitle, string btnLabel, Color btnColor, Action onClick)
        {
            var card = CreatePanel(_contentContainer, "Card", new Color(0.20f, 0.23f, 0.30f));
            AddLayoutElement(card, minHeight: 150, flexibleHeight: 0);
            ConfigureHorizontal(card, new RectOffset(20, 20, 16, 16), 14, false, true).childAlignment = TextAnchor.MiddleLeft;
            var infoCol = new GameObject("Info", typeof(RectTransform));
            infoCol.transform.SetParent(card.transform, false);
            AddLayoutElement(infoCol, flexibleWidth: 1);
            ConfigureVertical(infoCol, new RectOffset(0, 0, 0, 0), 6, false);
            CreateText(infoCol.transform, title, 32, FontStyle.Bold, Color.white);
            CreateText(infoCol.transform, subtitle, 24, FontStyle.Normal, new Color(0.82f, 0.85f, 0.90f));
            AddLayoutElement(CreateButton(card.transform, btnLabel, btnColor, 24, onClick).gameObject, minWidth: 250, minHeight: 88);
        }

        private GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        private Text CreateText(Transform parent, string content, int size, FontStyle style, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font; t.text = content; t.fontSize = size; t.fontStyle = style; t.color = color; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private Button CreateButton(Transform parent, string label, Color bgColor, int fontSize, Action onClick)
        {
            var go = CreatePanel(parent, "Btn_" + label, bgColor);
            var btn = go.AddComponent<Button>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            StretchFull(CreateText(go.transform, label, fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter).GetComponent<RectTransform>());
            return btn;
        }

        private static VerticalLayoutGroup ConfigureVertical(GameObject go, RectOffset pad, float spacing, bool expandH)
        {
            var l = go.AddComponent<VerticalLayoutGroup>();
            l.padding = pad; l.spacing = spacing; l.childControlWidth = true; l.childControlHeight = true; l.childForceExpandWidth = true; l.childForceExpandHeight = expandH;
            return l;
        }

        private static HorizontalLayoutGroup ConfigureHorizontal(GameObject go, RectOffset pad, float spacing, bool expandW, bool expandH)
        {
            var l = go.AddComponent<HorizontalLayoutGroup>();
            l.padding = pad; l.spacing = spacing; l.childControlWidth = true; l.childControlHeight = true; l.childForceExpandWidth = expandW; l.childForceExpandHeight = expandH;
            return l;
        }

        private static void AddLayoutElement(GameObject go, float minWidth = -1, float minHeight = -1, float flexibleWidth = -1, float flexibleHeight = -1)
        {
            var le = go.AddComponent<LayoutElement>();
            if (minWidth >= 0) { le.minWidth = minWidth; le.preferredWidth = minWidth; }
            if (minHeight >= 0) { le.minHeight = minHeight; le.preferredHeight = minHeight; }
            if (flexibleWidth >= 0) le.flexibleWidth = flexibleWidth;
            if (flexibleHeight >= 0) le.flexibleHeight = flexibleHeight;
        }

        private static void StretchFull(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }
        private static void ClearChildren(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject); }
    }
}
