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
        private readonly CityMetaState _meta;
        private readonly Font _font;
        private readonly PixelFXController _fx;
        private readonly CityStageView _stageView;
        private readonly HouseInteriorView _houseView;
        private readonly OfficeInteriorView _officeView;
        private readonly CozyModalsView _modals;

        private GameObject _mainHudRoot, _loginOverlay, _loginBtnRow, _questClaimBadge, _toastObj;
        private RectTransform _loadingBarFill, _globalProgFill, _questProgFill;
        private Image _questCardBg;
        private Text _loadingText, _cashTxt, _gemTxt, _coinTxt, _bulbTxt, _globalProgTxt;
        private Text _questTitleTxt, _questProgTxt, _questRewTxt, _x2TimerTxt, _expandTimerTxt, _deliveryTxt, _toastTxt;

        private float _toastTimer, _loadingProgress;
        private bool _isLoginLoading = true;

        public PrototypeUIView(GameStateManager game, IAuthCloudService authCloud, Canvas rootCanvas)
        {
            _game = game;
            _meta = new CityMetaState(_game);
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _stageView = new CityStageView(_game, _meta, rootCanvas.transform, _font, OnMapZoneClicked, OpenVipFromStage);
            BuildCozyMainHud(rootCanvas.transform);

            var fxLayer = new GameObject("PixelFXOverlay", typeof(RectTransform));
            fxLayer.transform.SetParent(rootCanvas.transform, false);
            UIThemeFactory.Stretch(fxLayer.GetComponent<RectTransform>());
            _fx = new PixelFXController(fxLayer.transform);

            _houseView = new HouseInteriorView(_game, rootCanvas.transform, _font, _fx, ExitInteriorView);
            _officeView = new OfficeInteriorView(_game, _meta, rootCanvas.transform, _font, _fx, ExitInteriorView);
            _modals = new CozyModalsView(_game, _meta, _stageView, authCloud, rootCanvas.transform, _font, _fx, RefreshAll, EnterHouseInterior);

            BuildCozyLoginScreen(rootCanvas.transform);
            BuildToast(rootCanvas.transform);
            fxLayer.transform.SetAsLastSibling();

            SubscribeEvents();
            RefreshAll();
        }

        public void Tick(float dt)
        {
            _meta.Tick(dt);
            _stageView.Tick(dt);
            _houseView.Tick(dt);
            _officeView.Tick(dt);
            _fx.Tick(dt);

            if (_isLoginLoading && _loginOverlay != null && _loginOverlay.activeSelf)
            {
                _loadingProgress = Mathf.Clamp01(_loadingProgress + dt * 0.9f);
                _loadingBarFill.anchorMax = new Vector2(_loadingProgress, 1f);
                if (_loadingProgress >= 1f)
                {
                    _isLoginLoading = false;
                    _loadingText.text = "Kéo bản đồ 4 hướng để khám phá thành phố của bạn!";
                    _loginBtnRow.SetActive(true);
                }
            }

            if (_x2TimerTxt != null) _x2TimerTxt.text = _meta.X2CashSeconds > 0f ? CityMetaState.FormatTimer(_meta.X2CashSeconds) : "x2 Cash";
            if (_expandTimerTxt != null) _expandTimerTxt.text = _meta.ExpandSecondsRemaining > 0f ? CityMetaState.FormatTimer(_meta.ExpandSecondsRemaining) : "Expand";
            if (_deliveryTxt != null) _deliveryTxt.text = "Next delivery " + CityMetaState.FormatTimer(_meta.DeliverySeconds).Substring(3);

            if (_toastTimer > 0f) { _toastTimer -= dt; if (_toastTimer <= 0f && _toastObj != null) _toastObj.SetActive(false); }
        }

        private void SubscribeEvents()
        {
            EventBus.OnCashChanged += UpdateTopCurrencies;
            EventBus.OnIncomeChanged += _ => UpdateTopCurrencies(_game.SaveData.totalCash);
            EventBus.OnUpgradePurchased += (_, __, ___) => RefreshAll();
            EventBus.OnModuleUnlocked += _ => RefreshAll();
            EventBus.OnModuleCompleted += _ => RefreshAll();
            EventBus.OnStateReloaded += RefreshAll;
            EventBus.OnNotification += ShowToast;
            EventBus.OnRewardedOfferAvailable += _ => { _stageView.SpawnCelebrity(); ShowToast("★ Người nổi tiếng SVIP đã tới bản đồ! Chạm để đón!"); };
            EventBus.OnOutOfCash += (cost, rew) => _modals.ShowOutOfCash(cost, rew);
        }

        private void OnMapZoneClicked(string zoneId)
        {
            if (zoneId != null && zoneId.Contains("house")) EnterHouseInterior();
            else if (zoneId != null && zoneId.Contains("office")) EnterOfficeInterior();
            else _modals.OpenZoneSheet(zoneId);
        }

        private void OpenVipFromStage() => _modals.OpenCelebrityPopup();

        private void EnterHouseInterior() { _modals.CloseAll(); _officeView.Close(); _stageView.SetVisible(false); _mainHudRoot.SetActive(false); _houseView.Open(); }
        private void EnterOfficeInterior() { _modals.CloseAll(); _houseView.Close(); _stageView.SetVisible(false); _mainHudRoot.SetActive(false); _officeView.Open(); }
        private void ExitInteriorView() { _houseView.Close(); _officeView.Close(); _stageView.SetVisible(true); _mainHudRoot.SetActive(true); RefreshAll(); }

        private void RefreshAll()
        {
            if (_houseView.IsOpen) _houseView.Refresh();
            if (_officeView.IsOpen) _officeView.Refresh();
            _stageView.RenderMap();
            UpdateTopCurrencies(_game.SaveData.totalCash);
            UpdateQuestHud();
        }

        private void UpdateTopCurrencies(double cash)
        {
            if (_cashTxt != null) _cashTxt.text = BigNumberFormatter.Format(cash);
            if (_gemTxt != null) _gemTxt.text = _meta.Data.gems.ToString();
            if (_coinTxt != null) _coinTxt.text = _meta.Data.coins.ToString();
            if (_bulbTxt != null) _bulbTxt.text = _meta.Data.ideas.ToString();
            if (_houseView.IsOpen) _houseView.UpdateCash(cash);
            if (_officeView.IsOpen) _officeView.UpdateCash(cash);
        }

        private void UpdateQuestHud()
        {
            float cityRatio = (float)_meta.Data.completedQuests / _meta.TotalCityQuests;
            _globalProgFill.anchorMax = new Vector2(cityRatio, 1f);
            _globalProgTxt.text = _meta.Data.completedQuests + "/" + _meta.TotalCityQuests;

            bool ready = _meta.IsQuestReady;
            _questTitleTxt.text = _meta.GetActiveQuestDescription();
            _questRewTxt.text = BigNumberFormatter.Format(_meta.GetActiveQuestReward());
            float qRatio = Mathf.Clamp01((float)_meta.Data.questActionCount / Mathf.Max(1, _meta.Data.questGoalCount));
            _questProgFill.anchorMax = new Vector2(qRatio, 1f);
            _questProgTxt.text = ready ? "Reward" : (_meta.Data.questActionCount + "/" + _meta.Data.questGoalCount);
            _questCardBg.color = ready ? UIThemeFactory.MintGreen : UIThemeFactory.Cream;
            _questClaimBadge.SetActive(ready);
        }

        private void ShowToast(string msg) { if (_toastTxt == null) return; _toastTxt.text = msg; _toastObj.SetActive(true); _toastTimer = 3.2f; }

        private void BuildCozyMainHud(Transform parent)
        {
            _mainHudRoot = new GameObject("MainHudRoot", typeof(RectTransform));
            _mainHudRoot.transform.SetParent(parent, false);
            UIThemeFactory.Stretch(_mainHudRoot.GetComponent<RectTransform>());

            var topBar = UIThemeFactory.CreateFramedPanel(_mainHudRoot.transform, "CurrencyBar", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 3f);
            UIThemeFactory.SetAnchor(topBar, 0.03f, 0.922f, 0.855f, 0.966f);
            UIThemeFactory.ConfigureHorizontal(topBar, new RectOffset(14, 14, 4, 4), 10, true, true);
            _cashTxt = CreateCurrencyItem(topBar.transform, "cash", "0");
            _gemTxt = CreateCurrencyItem(topBar.transform, "gem", "0");
            _coinTxt = CreateCurrencyItem(topBar.transform, "coin", "0");
            _bulbTxt = CreateCurrencyItem(topBar.transform, "bulb", "0");

            var gearBtn = UIThemeFactory.CreateStyledButton(_mainHudRoot.transform, "⚙", UIThemeFactory.CreamWarm, _font, 36, () => _modals.OpenSettings(), 20, UIThemeFactory.BrownDark);
            UIThemeFactory.SetAnchor(gearBtn.gameObject, 0.87f, 0.920f, 0.972f, 0.968f);

            var progBg = UIThemeFactory.CreateCard(_mainHudRoot.transform, "GlobalProg", UIThemeFactory.BrownDark, 12, false, false);
            UIThemeFactory.SetAnchor(progBg, 0.03f, 0.896f, 0.855f, 0.916f);
            var progFill = UIThemeFactory.CreateCard(progBg.transform, "Fill", UIThemeFactory.Gold, 10, false, false);
            _globalProgFill = progFill.GetComponent<RectTransform>();
            _globalProgFill.anchorMin = Vector2.zero; _globalProgFill.anchorMax = new Vector2(0f, 1f); _globalProgFill.offsetMin = Vector2.zero; _globalProgFill.offsetMax = Vector2.zero;
            _globalProgTxt = UIThemeFactory.CreateText(progBg.transform, "0/40", _font, 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            UIThemeFactory.Stretch(_globalProgTxt.rectTransform);

            var questCard = UIThemeFactory.CreateFramedPanel(_mainHudRoot.transform, "QuestCard", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 18, 3f);
            UIThemeFactory.SetAnchor(questCard, 0.30f, 0.808f, 0.70f, 0.888f);
            _questCardBg = questCard.transform.Find("InnerBg").GetComponent<Image>();
            questCard.AddComponent<Button>().onClick.AddListener(() =>
            {
                if (_meta.ClaimActiveQuest()) { _fx.SpawnBurst(new Vector2(0f, 620f), UIThemeFactory.Gold, UIThemeFactory.MintGreen, 24); RefreshAll(); }
                else { _stageView.FocusOnCenter(); ShowToast("Hãy hoàn thành: " + _meta.GetActiveQuestDescription()); }
            });
            UIThemeFactory.ConfigureVertical(questCard, new RectOffset(10, 10, 8, 8), 6, false);

            var qTop = new GameObject("QTop", typeof(RectTransform)); qTop.transform.SetParent(questCard.transform, false);
            UIThemeFactory.AddLayout(qTop, flexH: 1); UIThemeFactory.ConfigureHorizontal(qTop, new RectOffset(0, 0, 0, 0), 8, false, true);
            var qRewBox = UIThemeFactory.CreateCard(qTop.transform, "QRew", UIThemeFactory.MintDark, 10, false, false);
            UIThemeFactory.AddLayout(qRewBox, minW: 86);
            _questRewTxt = UIThemeFactory.CreateText(qRewBox.transform, "1K", _font, 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            UIThemeFactory.Stretch(_questRewTxt.rectTransform);
            _questTitleTxt = UIThemeFactory.CreateText(qTop.transform, "Nâng cấp Quầy", _font, 20, FontStyle.Bold, UIThemeFactory.BrownDark);
            UIThemeFactory.AddLayout(_questTitleTxt.gameObject, flexW: 1);

            var qBarBg = UIThemeFactory.CreateCard(questCard.transform, "QBar", UIThemeFactory.BrownDark, 8, false, false);
            UIThemeFactory.AddLayout(qBarBg, minH: 26, flexH: 0);
            var qBarFill = UIThemeFactory.CreateCard(qBarBg.transform, "Fill", UIThemeFactory.MintDark, 8, false, false);
            _questProgFill = qBarFill.GetComponent<RectTransform>();
            _questProgFill.anchorMin = Vector2.zero; _questProgFill.anchorMax = new Vector2(0f, 1f); _questProgFill.offsetMin = Vector2.zero; _questProgFill.offsetMax = Vector2.zero;
            _questProgTxt = UIThemeFactory.CreateText(qBarBg.transform, "0/2", _font, 19, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            UIThemeFactory.Stretch(_questProgTxt.rectTransform);

            _questClaimBadge = UIThemeFactory.CreateCard(_mainHudRoot.transform, "ClaimHint", UIThemeFactory.MintDark, 12, false, true);
            UIThemeFactory.SetAnchor(_questClaimBadge, 0.34f, 0.774f, 0.66f, 0.804f);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(_questClaimBadge.transform, "⬆ Claim rewards!", _font, 21, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter).rectTransform);
            _questClaimBadge.SetActive(false);

            var deliv = UIThemeFactory.CreateFramedPanel(_mainHudRoot.transform, "DelivPill", UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 16, 2f);
            UIThemeFactory.SetAnchor(deliv, 0.03f, 0.848f, 0.28f, 0.888f);
            _deliveryTxt = UIThemeFactory.CreateText(deliv.transform, "Next delivery 01:30", _font, 17, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
            UIThemeFactory.Stretch(_deliveryTxt.rectTransform);

            var passBtn = UIThemeFactory.CreateStyledButton(_mainHudRoot.transform, "CITY\nPASS ★", UIThemeFactory.Cream, _font, 20, () => _modals.OpenWorldMap(), 18, UIThemeFactory.BrownDark);
            UIThemeFactory.SetAnchor(passBtn.gameObject, 0.74f, 0.838f, 0.97f, 0.888f);

            var rightCol = new GameObject("RightCol", typeof(RectTransform)); rightCol.transform.SetParent(_mainHudRoot.transform, false);
            UIThemeFactory.SetAnchor(rightCol, 0.855f, 0.655f, 0.972f, 0.828f);
            UIThemeFactory.ConfigureVertical(rightCol, new RectOffset(0, 0, 0, 0), 10, true);
            UIThemeFactory.CreateStyledButton(rightCol.transform, "Map", UIThemeFactory.SkyBlue, _font, 20, () => _modals.OpenWorldMap(), 18);
            UIThemeFactory.CreateStyledButton(rightCol.transform, "Stats", UIThemeFactory.RibbonPink, _font, 20, () => _modals.OpenStatistics(), 18);
            UIThemeFactory.CreateStyledButton(rightCol.transform, "Daily", UIThemeFactory.Coral, _font, 20, () => _modals.OpenDailyLogin(), 18);

            var sponsorBtn = UIThemeFactory.CreateStyledButton(_mainHudRoot.transform, "💵\n+10K", UIThemeFactory.RibbonPink, _font, 22, () => _modals.OpenSponsorPopup(), 22);
            UIThemeFactory.SetAnchor(sponsorBtn.gameObject, 0.825f, 0.515f, 0.972f, 0.598f);

            var x2Btn = UIThemeFactory.CreateStyledButton(_mainHudRoot.transform, "x2 Cash", UIThemeFactory.RibbonPink, _font, 20, () => _modals.OpenX2Cash(), 18);
            UIThemeFactory.SetAnchor(x2Btn.gameObject, 0.03f, 0.118f, 0.195f, 0.198f);
            _x2TimerTxt = x2Btn.GetComponentInChildren<Text>();

            var blRow = new GameObject("BottomLeft", typeof(RectTransform)); blRow.transform.SetParent(_mainHudRoot.transform, false);
            UIThemeFactory.SetAnchor(blRow, 0.03f, 0.025f, 0.35f, 0.105f);
            UIThemeFactory.ConfigureHorizontal(blRow, new RectOffset(0, 0, 0, 0), 8, true, true);
            UIThemeFactory.CreateStyledButton(blRow.transform, "Skills\nx3", UIThemeFactory.Gold, _font, 19, () => _modals.OpenSpeedBoost(), 18, UIThemeFactory.BrownDark);
            UIThemeFactory.CreateStyledButton(blRow.transform, "Research", UIThemeFactory.MintGreen, _font, 18, () => _modals.OpenResearch(0), 18);

            var midDock = new GameObject("MidDock", typeof(RectTransform)); midDock.transform.SetParent(_mainHudRoot.transform, false);
            UIThemeFactory.SetAnchor(midDock, 0.365f, 0.028f, 0.635f, 0.096f);
            UIThemeFactory.ConfigureHorizontal(midDock, new RectOffset(0, 0, 0, 0), 6, true, true);
            UIThemeFactory.CreateStyledButton(midDock.transform, "House", UIThemeFactory.RibbonPinkDark, _font, 18, EnterHouseInterior, 16);
            UIThemeFactory.CreateStyledButton(midDock.transform, "Office", UIThemeFactory.SkyBlue, _font, 18, EnterOfficeInterior, 16);

            var expBtn = UIThemeFactory.CreateStyledButton(_mainHudRoot.transform, "Expand", UIThemeFactory.MintGreen, _font, 20, () => _modals.OpenExpand(), 18);
            UIThemeFactory.SetAnchor(expBtn.gameObject, 0.805f, 0.118f, 0.97f, 0.198f);
            _expandTimerTxt = expBtn.GetComponentInChildren<Text>();

            var brRow = new GameObject("BottomRight", typeof(RectTransform)); brRow.transform.SetParent(_mainHudRoot.transform, false);
            UIThemeFactory.SetAnchor(brRow, 0.65f, 0.025f, 0.97f, 0.105f);
            UIThemeFactory.ConfigureHorizontal(brRow, new RectOffset(0, 0, 0, 0), 8, true, true);
            UIThemeFactory.CreateStyledButton(brRow.transform, "Staff", new Color(0.62f, 0.56f, 0.86f), _font, 19, () => _modals.OpenStaff(0), 18);
            UIThemeFactory.CreateStyledButton(brRow.transform, "Shop", UIThemeFactory.Gold, _font, 20, () => _modals.OpenShop(1), 18, UIThemeFactory.BrownDark);
        }

        private Text CreateCurrencyItem(Transform parent, string iconKey, string initial)
        {
            var row = new GameObject("Cur_" + iconKey, typeof(RectTransform)); row.transform.SetParent(parent, false);
            UIThemeFactory.ConfigureHorizontal(row, new RectOffset(2, 2, 2, 2), 6, false, true);
            var ico = new GameObject("Ico", typeof(RectTransform), typeof(Image)); ico.transform.SetParent(row.transform, false);
            ico.GetComponent<Image>().sprite = UIThemeFactory.GetIconSprite(iconKey); ico.GetComponent<Image>().preserveAspect = true;
            UIThemeFactory.AddLayout(ico, minW: 36, minH: 36);
            var t = UIThemeFactory.CreateText(row.transform, initial, _font, 23, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleLeft);
            UIThemeFactory.AddLayout(t.gameObject, flexW: 1);
            return t;
        }

        private void BuildCozyLoginScreen(Transform parent)
        {
            _loginOverlay = UIThemeFactory.CreateCard(parent, "CitySimulatorLogin", new Color(0.97f, 0.86f, 0.72f), 0, false, false);
            UIThemeFactory.Stretch(_loginOverlay.GetComponent<RectTransform>());
            var frame = UIThemeFactory.CreateFramedPanel(_loginOverlay.transform, "CozyFrame", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 28, 6f);
            UIThemeFactory.SetAnchor(frame, 0.05f, 0.04f, 0.95f, 0.96f);

            var badge = UIThemeFactory.CreateFramedPanel(frame.transform, "LogoBadge", UIThemeFactory.RibbonPink, UIThemeFactory.Gold, 28, 6f);
            UIThemeFactory.SetAnchor(badge, 0.08f, 0.56f, 0.92f, 0.76f);
            UIThemeFactory.ConfigureVertical(badge, new RectOffset(20, 20, 24, 24), 8, false);
            UIThemeFactory.CreateText(badge.transform, "CITY", _font, 74, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            UIThemeFactory.CreateText(badge.transform, "SIMULATOR", _font, 44, FontStyle.Bold, UIThemeFactory.Cream, TextAnchor.MiddleCenter);
            UIThemeFactory.CreateText(badge.transform, "★ ★ ★ ★ ★", _font, 36, FontStyle.Bold, UIThemeFactory.Gold, TextAnchor.MiddleCenter);

            var bottom = new GameObject("Bottom", typeof(RectTransform)); bottom.transform.SetParent(frame.transform, false);
            UIThemeFactory.SetAnchor(bottom, 0.08f, 0.09f, 0.92f, 0.36f);
            UIThemeFactory.ConfigureVertical(bottom, new RectOffset(10, 10, 10, 10), 20, false);
            _loadingText = UIThemeFactory.CreateText(bottom.transform, "Đang dựng thị trấn của bạn...", _font, 26, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);

            var barBg = UIThemeFactory.CreateCard(bottom.transform, "BarBg", UIThemeFactory.BrownDark, 14, false, false);
            UIThemeFactory.AddLayout(barBg, minH: 36, flexH: 0);
            var fill = UIThemeFactory.CreateCard(barBg.transform, "Fill", UIThemeFactory.MintGreen, 12, false, false);
            _loadingBarFill = fill.GetComponent<RectTransform>();
            _loadingBarFill.anchorMin = Vector2.zero; _loadingBarFill.anchorMax = new Vector2(0.05f, 1f); _loadingBarFill.offsetMin = Vector2.zero; _loadingBarFill.offsetMax = Vector2.zero;

            _loginBtnRow = new GameObject("LoginBtns", typeof(RectTransform)); _loginBtnRow.transform.SetParent(bottom.transform, false);
            UIThemeFactory.ConfigureHorizontal(_loginBtnRow, new RectOffset(0, 0, 0, 0), 16, true, true);
            UIThemeFactory.AddLayout(_loginBtnRow, minH: 94, flexH: 0);
            UIThemeFactory.CreateStyledButton(_loginBtnRow.transform, "CHƠI NGAY", UIThemeFactory.MintGreen, _font, 28, () => _loginOverlay.SetActive(false), 22);
            UIThemeFactory.CreateStyledButton(_loginBtnRow.transform, "ĐĂNG NHẬP GOOGLE", UIThemeFactory.SkyBlue, _font, 23, () => _modals.TriggerGoogleLogin(() => _loginOverlay.SetActive(false)), 22);
            _loginBtnRow.SetActive(false);
        }

        private void BuildToast(Transform parent)
        {
            _toastObj = UIThemeFactory.CreateFramedPanel(parent, "ToastPanel", UIThemeFactory.BrownDark, UIThemeFactory.Gold, 18, 3f);
            UIThemeFactory.SetAnchor(_toastObj, 0.06f, 0.72f, 0.94f, 0.772f);
            _toastTxt = UIThemeFactory.CreateText(_toastObj.transform, "", _font, 22, FontStyle.Bold, UIThemeFactory.Cream, TextAnchor.MiddleCenter);
            UIThemeFactory.Stretch(_toastTxt.rectTransform, 8f);
            _toastObj.SetActive(false);
        }
    }
}
