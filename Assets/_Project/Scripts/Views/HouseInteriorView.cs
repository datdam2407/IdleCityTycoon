using System;
using System.Collections.Generic;
using IdleCityTycoon.Core;
using IdleCityTycoon.Modules;
using UnityEngine;
using UnityEngine.UI;

namespace IdleCityTycoon.Views
{
    public class HouseInteriorView
    {
        private readonly GameStateManager _game;
        private readonly Font _font;
        private readonly PixelFXController _fx;
        private readonly Action _onBackToMap;

        private readonly GameObject _rootObj;
        private readonly Image _bgWallImg, _roomFloorImg, _roomTrimImg, _rugImg;
        private readonly Text _cashText, _bonusText, _progressText;
        private readonly Transform _slotLayer, _catalogContent;
        private readonly RectTransform _residentRt;

        private readonly List<RectTransform> _pulsingSlots = new List<RectTransform>();
        private float _pulseT, _residentPhase;
        private int _residentDir = 1;

        public bool IsOpen => _rootObj != null && _rootObj.activeSelf;

        public HouseInteriorView(GameStateManager game, Transform parent, Font font, PixelFXController fx, Action onBackToMap)
        {
            _game = game; _font = font; _fx = fx; _onBackToMap = onBackToMap;

            _rootObj = new GameObject("MyHouseInteriorView", typeof(RectTransform), typeof(Image));
            _rootObj.transform.SetParent(parent, false);
            UIThemeFactory.Stretch(_rootObj.GetComponent<RectTransform>());
            _rootObj.GetComponent<Image>().color = new Color(0.56f, 0.80f, 0.42f);

            var roomFrame = UIThemeFactory.CreateCard(_rootObj.transform, "RoomCutaway", UIThemeFactory.RibbonPink, 26, false, true);
            UIThemeFactory.SetAnchor(roomFrame, 0.04f, 0.30f, 0.96f, 0.825f);
            _roomTrimImg = roomFrame.GetComponent<Image>();

            var wallObj = UIThemeFactory.CreateCard(roomFrame.transform, "WallTop", UIThemeFactory.Cream, 18, false, false);
            UIThemeFactory.SetAnchor(wallObj, 0.025f, 0.72f, 0.975f, 0.975f);
            _bgWallImg = wallObj.GetComponent<Image>();

            var win1 = UIThemeFactory.CreateCard(wallObj.transform, "WinL", new Color(0.72f, 0.90f, 0.98f), 10, false, false);
            UIThemeFactory.SetAnchor(win1, 0.12f, 0.22f, 0.34f, 0.82f);
            var win2 = UIThemeFactory.CreateCard(wallObj.transform, "WinR", new Color(0.72f, 0.90f, 0.98f), 10, false, false);
            UIThemeFactory.SetAnchor(win2, 0.66f, 0.22f, 0.88f, 0.82f);

            var floorObj = UIThemeFactory.CreateCard(roomFrame.transform, "WoodFloor", new Color(0.95f, 0.80f, 0.60f), 18, false, false);
            UIThemeFactory.SetAnchor(floorObj, 0.025f, 0.025f, 0.975f, 0.715f);
            _roomFloorImg = floorObj.GetComponent<Image>();

            var rugObj = UIThemeFactory.CreateCard(floorObj.transform, "CenterRug", new Color(0.93f, 0.48f, 0.64f, 0.65f), 22, false, false);
            UIThemeFactory.SetAnchor(rugObj, 0.18f, 0.26f, 0.82f, 0.74f);
            _rugImg = rugObj.GetComponent<Image>();

            var slotObj = new GameObject("FurnitureSlots", typeof(RectTransform));
            slotObj.transform.SetParent(roomFrame.transform, false);
            UIThemeFactory.Stretch(slotObj.GetComponent<RectTransform>());
            _slotLayer = slotObj.transform;

            var resObj = UIThemeFactory.CreateCard(roomFrame.transform, "Resident", UIThemeFactory.Gold, 20, true, true);
            _residentRt = resObj.GetComponent<RectTransform>();
            _residentRt.anchorMin = new Vector2(0.5f, 0.5f); _residentRt.anchorMax = new Vector2(0.5f, 0.5f);
            _residentRt.anchoredPosition = new Vector2(0f, -40f); _residentRt.sizeDelta = new Vector2(96f, 64f);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(resObj.transform, "Chủ nhà", _font, 18, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter).rectTransform);

            var topBar = UIThemeFactory.CreateFramedPanel(_rootObj.transform, "HouseTopBar", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 22, 4f);
            UIThemeFactory.SetAnchor(topBar, 0.03f, 0.905f, 0.97f, 0.972f);
            UIThemeFactory.ConfigureHorizontal(topBar, new RectOffset(14, 14, 10, 10), 12, false, true);

            var backBtn = UIThemeFactory.CreateStyledButton(topBar.transform, "← Thành phố", UIThemeFactory.RibbonPink, _font, 22, () => { Close(); _onBackToMap?.Invoke(); }, 18);
            UIThemeFactory.AddLayout(backBtn.gameObject, minW: 210);

            var titleCol = new GameObject("TitleCol", typeof(RectTransform)); titleCol.transform.SetParent(topBar.transform, false);
            UIThemeFactory.AddLayout(titleCol, flexW: 1); UIThemeFactory.ConfigureVertical(titleCol, new RectOffset(0, 0, 0, 0), 2, false);
            UIThemeFactory.CreateText(titleCol.transform, "MY HOUSE • NỘI THẤT", _font, 24, FontStyle.Bold, UIThemeFactory.BrownDark);
            _bonusText = UIThemeFactory.CreateText(titleCol.transform, "Thưởng: +0%", _font, 19, FontStyle.Bold, UIThemeFactory.MintDark);

            var cashPill = UIThemeFactory.CreateCard(topBar.transform, "CashPill", UIThemeFactory.CreamWarm, 18, false, false);
            UIThemeFactory.AddLayout(cashPill, minW: 220);
            _cashText = UIThemeFactory.CreateText(cashPill.transform, "$ 0", _font, 25, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
            UIThemeFactory.Stretch(_cashText.rectTransform);

            var themeBar = new GameObject("ThemeBar", typeof(RectTransform)); themeBar.transform.SetParent(_rootObj.transform, false);
            UIThemeFactory.SetAnchor(themeBar, 0.04f, 0.838f, 0.96f, 0.892f);
            UIThemeFactory.ConfigureHorizontal(themeBar, new RectOffset(0, 0, 0, 0), 10, true, true);
            _progressText = UIThemeFactory.CreateText(themeBar.transform, "Nội thất: 0/6", _font, 22, FontStyle.Bold, UIThemeFactory.BrownDark);
            UIThemeFactory.CreateStyledButton(themeBar.transform, "Pastel", UIThemeFactory.RibbonPink, _font, 20, () => ApplyTheme(0), 16);
            UIThemeFactory.CreateStyledButton(themeBar.transform, "Xanh Mint", UIThemeFactory.MintGreen, _font, 20, () => ApplyTheme(1), 16);
            UIThemeFactory.CreateStyledButton(themeBar.transform, "Caramel", UIThemeFactory.CaramelBorder, _font, 20, () => ApplyTheme(2), 16);

            var catPanel = UIThemeFactory.CreateFramedPanel(_rootObj.transform, "CatalogPanel", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(catPanel, 0.03f, 0.022f, 0.97f, 0.285f);

            var scrollObj = new GameObject("CatScroll", typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect));
            scrollObj.transform.SetParent(catPanel.transform, false);
            UIThemeFactory.SetAnchor(scrollObj, 0.02f, 0.06f, 0.98f, 0.94f);

            var contentObj = new GameObject("Content", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            contentObj.transform.SetParent(scrollObj.transform, false);
            var cRt = contentObj.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 0f); cRt.anchorMax = new Vector2(0f, 1f); cRt.pivot = new Vector2(0f, 0.5f);
            cRt.offsetMin = Vector2.zero; cRt.offsetMax = Vector2.zero;
            var cLay = contentObj.GetComponent<HorizontalLayoutGroup>();
            cLay.padding = new RectOffset(10, 10, 6, 6); cLay.spacing = 14;
            cLay.childControlWidth = false; cLay.childControlHeight = true; cLay.childForceExpandWidth = false; cLay.childForceExpandHeight = true;
            contentObj.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollObj.GetComponent<ScrollRect>(); sr.viewport = scrollObj.GetComponent<RectTransform>(); sr.content = cRt; sr.horizontal = true; sr.vertical = false;
            _catalogContent = contentObj.transform;
            ApplyTheme(0);
            _rootObj.SetActive(false);
        }

        public void Open() { _rootObj.SetActive(true); Refresh(); }
        public void Close() { _rootObj.SetActive(false); }
        public void UpdateCash(double cash) { if (_cashText != null) _cashText.text = "$ " + BigNumberFormatter.Format(cash); }

        public void Tick(float dt)
        {
            if (!IsOpen) return;
            _pulseT += dt * 3.8f;
            float s = 1f + Mathf.Sin(_pulseT) * 0.05f;
            foreach (var rt in _pulsingSlots) if (rt != null) rt.localScale = new Vector3(s, s, 1f);
            if (_residentRt != null)
            {
                _residentPhase += dt * 5f;
                var p = _residentRt.anchoredPosition; p.x += _residentDir * 68f * dt;
                if (p.x > 160f) { p.x = 160f; _residentDir = -1; } else if (p.x < -160f) { p.x = -160f; _residentDir = 1; }
                p.y = -45f + Mathf.Abs(Mathf.Sin(_residentPhase)) * 8f;
                _residentRt.anchoredPosition = p;
            }
        }

        private void ApplyTheme(int idx)
        {
            if (idx == 0) { _bgWallImg.color = UIThemeFactory.Cream; _roomFloorImg.color = new Color(0.96f, 0.80f, 0.62f); _rugImg.color = new Color(0.93f, 0.48f, 0.64f, 0.65f); _roomTrimImg.color = UIThemeFactory.RibbonPink; }
            else if (idx == 1) { _bgWallImg.color = new Color(0.84f, 0.95f, 0.88f); _roomFloorImg.color = new Color(0.92f, 0.86f, 0.74f); _rugImg.color = new Color(0.32f, 0.72f, 0.62f, 0.70f); _roomTrimImg.color = UIThemeFactory.MintDark; }
            else { _bgWallImg.color = UIThemeFactory.CreamWarm; _roomFloorImg.color = new Color(0.84f, 0.68f, 0.48f); _rugImg.color = new Color(0.68f, 0.36f, 0.24f, 0.72f); _roomTrimImg.color = UIThemeFactory.CaramelBorder; }
        }

        public void Refresh()
        {
            UIThemeFactory.ClearChildren(_slotLayer); UIThemeFactory.ClearChildren(_catalogContent); _pulsingSlots.Clear();
            var houseMod = FindHouseModule(); if (houseMod == null) return;
            UpdateCash(_game.SaveData.totalCash);
            _bonusText.text = "Thưởng: +" + Math.Round((_game.GetGlobalBonusMultiplier() - 1.0) * 100.0) + "% thu nhập";

            var st = _game.SaveData.GetOrCreateModule(houseMod.moduleId);
            if (!st.isUnlocked)
            {
                var lockBtn = UIThemeFactory.CreateStyledButton(_slotLayer, "MỞ MY HOUSE ($" + BigNumberFormatter.Format(houseMod.unlockCost) + ")", UIThemeFactory.MintGreen, _font, 26, () => { _game.TryUnlockModule(houseMod.moduleId); Refresh(); }, 22);
                UIThemeFactory.SetAnchor(lockBtn.gameObject, 0.15f, 0.38f, 0.85f, 0.52f);
                return;
            }

            int ownedCount = 0;
            Vector2[] anchors = { new Vector2(-235f, -75f), new Vector2(-235f, 145f), new Vector2(15f, 160f), new Vector2(-235f, -255f), new Vector2(235f, -215f), new Vector2(235f, 105f) };
            for (int i = 0; i < houseMod.upgrades.Count; i++)
            {
                var u = houseMod.upgrades[i];
                bool owned = _game.SaveData.GetUpgradeLevel(houseMod.moduleId, u.upgradeId) > 0;
                if (owned) ownedCount++;
                Vector2 pos = anchors[i % anchors.Length];
                BuildRoomSlot(houseMod, u, owned, pos);
                BuildCatalogCard(houseMod, u, owned, pos);
            }
            _progressText.text = "Nội thất: " + ownedCount + "/" + houseMod.upgrades.Count;
        }

        private void BuildRoomSlot(ModuleConfig mod, UpgradeConfig u, bool owned, Vector2 pos)
        {
            var go = new GameObject("Slot_" + u.upgradeId, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_slotLayer, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(205f, 160f);
            var img = go.GetComponent<Image>(); string uid = u.upgradeId;
            if (owned)
            {
                img.sprite = UIThemeFactory.GetFurnitureSprite(uid); img.preserveAspect = true; img.color = Color.white;
                var tag = UIThemeFactory.CreateCard(rt, "Tag", UIThemeFactory.BrownDark, 12, false, false);
                UIThemeFactory.SetAnchor(tag, 0.04f, -0.18f, 0.96f, 0.06f);
                UIThemeFactory.Stretch(UIThemeFactory.CreateText(tag.transform, u.name, _font, 17, FontStyle.Bold, UIThemeFactory.Cream, TextAnchor.MiddleCenter).rectTransform);
                go.GetComponent<Button>().onClick.AddListener(() => { _fx.PopTransform(rt); _fx.SpawnBurst(pos + new Vector2(0f, 90f), UIThemeFactory.Gold, UIThemeFactory.RibbonPink, 12); EventBus.RaiseNotification(u.name + " (+" + u.globalIncomeBonusPercent + "% thu nhập)"); });
            }
            else
            {
                img.sprite = UIThemeFactory.GetDashedSlotSprite(); img.type = Image.Type.Sliced; img.color = Color.white;
                _pulsingSlots.Add(rt);
                UIThemeFactory.Stretch(UIThemeFactory.CreateText(rt, "+ " + u.name + "\n$" + BigNumberFormatter.Format(u.baseCost), _font, 19, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter).rectTransform);
                go.GetComponent<Button>().onClick.AddListener(() => TryPlaceFurniture(mod.moduleId, uid, pos));
            }
        }

        private void BuildCatalogCard(ModuleConfig mod, UpgradeConfig u, bool owned, Vector2 pos)
        {
            var card = UIThemeFactory.CreateFramedPanel(_catalogContent, "Cat_" + u.upgradeId, UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 20, 3f);
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(255f, 0f);
            UIThemeFactory.ConfigureVertical(card, new RectOffset(14, 14, 10, 10), 6, false);
            var iconWrap = UIThemeFactory.CreateCard(card.transform, "IconBg", UIThemeFactory.Cream, 14, false, false);
            UIThemeFactory.AddLayout(iconWrap, minH: 105);
            var ic = new GameObject("Img", typeof(RectTransform), typeof(Image)); ic.transform.SetParent(iconWrap.transform, false);
            var icImg = ic.GetComponent<Image>(); icImg.sprite = UIThemeFactory.GetFurnitureSprite(u.upgradeId); icImg.preserveAspect = true;
            UIThemeFactory.SetAnchor(ic, 0.12f, 0.08f, 0.88f, 0.92f);
            UIThemeFactory.CreateText(card.transform, u.name, _font, 20, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
            UIThemeFactory.CreateText(card.transform, "+" + u.globalIncomeBonusPercent + "% Thu nhập", _font, 18, FontStyle.Bold, UIThemeFactory.MintDark, TextAnchor.MiddleCenter);
            string uid = u.upgradeId;
            var btn = UIThemeFactory.CreateStyledButton(card.transform, owned ? "ĐÃ ĐẶT ✓" : "Mua $" + BigNumberFormatter.Format(u.baseCost), owned ? UIThemeFactory.GrayBtn : UIThemeFactory.MintGreen, _font, 20, () => { if (!owned) TryPlaceFurniture(mod.moduleId, uid, pos); }, 16);
            UIThemeFactory.AddLayout(btn.gameObject, minH: 60);
        }

        private void TryPlaceFurniture(string modId, string upgId, Vector2 pos) { if (_game.TryBuyUpgrade(modId, upgId)) { _fx.SpawnBurst(pos + new Vector2(0f, 90f), UIThemeFactory.Gold, UIThemeFactory.MintGreen, 24); Refresh(); } }
        private ModuleConfig FindHouseModule() { foreach (var m in _game.GetCurrentCity().modules) if (m.moduleId.Contains("house") || string.Equals(m.moduleType, "Decoration", StringComparison.OrdinalIgnoreCase)) return m; return null; }
    }
}
