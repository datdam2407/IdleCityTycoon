using System;
using System.Collections.Generic;
using IdleCityTycoon.Core;
using IdleCityTycoon.Modules;
using UnityEngine;
using UnityEngine.UI;

namespace IdleCityTycoon.Views
{
    public class OfficeInteriorView
    {
        private readonly GameStateManager _game;
        private readonly CityMetaState _meta;
        private readonly Font _font;
        private readonly PixelFXController _fx;
        private readonly Action _onBackToMap;

        private readonly GameObject _rootObj;
        private readonly Image _buildingShellImg, _upperFloorImg, _lowerFloorImg, _skyBgImg;
        private readonly Text _cashText, _rentIncomeText, _tenantText;
        private readonly Transform _slotLayer, _catalogContent;
        private readonly RectTransform _workerRt;

        private readonly List<RectTransform> _pulsingSlots = new List<RectTransform>();
        private float _pulseT, _workerPhase;
        private int _workerDir = 1;

        public bool IsOpen => _rootObj != null && _rootObj.activeSelf;

        public OfficeInteriorView(GameStateManager game, CityMetaState meta, Transform parent, Font font, PixelFXController fx, Action onBackToMap)
        {
            _game = game; _meta = meta; _font = font; _fx = fx; _onBackToMap = onBackToMap;

            _rootObj = new GameObject("OfficeInteriorView", typeof(RectTransform), typeof(Image));
            _rootObj.transform.SetParent(parent, false);
            UIThemeFactory.Stretch(_rootObj.GetComponent<RectTransform>());
            _skyBgImg = _rootObj.GetComponent<Image>();
            _skyBgImg.color = new Color(0.76f, 0.89f, 0.96f);

            // 1. Mặt cắt Tòa nhà Office 2 tầng (Tầng trên: Họp & Giám đốc | Tầng trệt: Mặt tiền, Lễ tân, Bàn làm việc, Pantry)
            var shell = UIThemeFactory.CreateCard(_rootObj.transform, "OfficeTowerCutaway", UIThemeFactory.CaramelBorder, 26, false, true);
            UIThemeFactory.SetAnchor(shell, 0.04f, 0.30f, 0.96f, 0.825f);
            _buildingShellImg = shell.GetComponent<Image>();

            var roof = UIThemeFactory.CreateCard(shell.transform, "RoofSign", UIThemeFactory.BrownDark, 14, false, false);
            UIThemeFactory.SetAnchor(roof, 0.22f, 0.93f, 0.78f, 1.02f);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(roof.transform, "OFFICE TOWER FOR RENT", _font, 22, FontStyle.Bold, UIThemeFactory.Gold, TextAnchor.MiddleCenter).rectTransform);

            var upper = UIThemeFactory.CreateCard(shell.transform, "UpperFloor", UIThemeFactory.Cream, 16, false, false);
            UIThemeFactory.SetAnchor(upper, 0.025f, 0.50f, 0.975f, 0.915f);
            _upperFloorImg = upper.GetComponent<Image>();

            var divider = UIThemeFactory.CreateCard(shell.transform, "FloorDivider", UIThemeFactory.CaramelBorder, 6, false, false);
            UIThemeFactory.SetAnchor(divider, 0.02f, 0.475f, 0.98f, 0.505f);

            var lower = UIThemeFactory.CreateCard(shell.transform, "LowerFloor", UIThemeFactory.CreamWarm, 16, false, false);
            UIThemeFactory.SetAnchor(lower, 0.025f, 0.025f, 0.975f, 0.475f);
            _lowerFloorImg = lower.GetComponent<Image>();

            var slotObj = new GameObject("OfficeSlots", typeof(RectTransform));
            slotObj.transform.SetParent(shell.transform, false);
            UIThemeFactory.Stretch(slotObj.GetComponent<RectTransform>());
            _slotLayer = slotObj.transform;

            var worker = UIThemeFactory.CreateCard(shell.transform, "OfficeWorker", UIThemeFactory.SkyBlue, 18, true, true);
            _workerRt = worker.GetComponent<RectTransform>();
            _workerRt.anchorMin = new Vector2(0.5f, 0.5f); _workerRt.anchorMax = new Vector2(0.5f, 0.5f);
            _workerRt.anchoredPosition = new Vector2(0f, -150f); _workerRt.sizeDelta = new Vector2(106f, 54f);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(worker.transform, "Khách thuê", _font, 17, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter).rectTransform);

            // 2. Top Bar
            var topBar = UIThemeFactory.CreateFramedPanel(_rootObj.transform, "OfficeTopBar", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 22, 4f);
            UIThemeFactory.SetAnchor(topBar, 0.03f, 0.905f, 0.97f, 0.972f);
            UIThemeFactory.ConfigureHorizontal(topBar, new RectOffset(14, 14, 10, 10), 12, false, true);

            var backBtn = UIThemeFactory.CreateStyledButton(topBar.transform, "← Thành phố", UIThemeFactory.RibbonPink, _font, 22, () => { Close(); _onBackToMap?.Invoke(); }, 18);
            UIThemeFactory.AddLayout(backBtn.gameObject, minW: 210);

            var titleCol = new GameObject("TitleCol", typeof(RectTransform)); titleCol.transform.SetParent(topBar.transform, false);
            UIThemeFactory.AddLayout(titleCol, flexW: 1); UIThemeFactory.ConfigureVertical(titleCol, new RectOffset(0, 0, 0, 0), 2, false);
            UIThemeFactory.CreateText(titleCol.transform, "OFFICE FOR RENT", _font, 24, FontStyle.Bold, UIThemeFactory.BrownDark);
            _rentIncomeText = UIThemeFactory.CreateText(titleCol.transform, "Tiền thuê: +$0/s", _font, 19, FontStyle.Bold, UIThemeFactory.MintDark);

            var cashPill = UIThemeFactory.CreateCard(topBar.transform, "CashPill", UIThemeFactory.CreamWarm, 18, false, false);
            UIThemeFactory.AddLayout(cashPill, minW: 220);
            _cashText = UIThemeFactory.CreateText(cashPill.transform, "$ 0", _font, 25, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
            UIThemeFactory.Stretch(_cashText.rectTransform);

            // 3. Thanh chọn phong cách tòa nhà & số công ty thuê
            var themeBar = new GameObject("OfficeThemeBar", typeof(RectTransform)); themeBar.transform.SetParent(_rootObj.transform, false);
            UIThemeFactory.SetAnchor(themeBar, 0.04f, 0.838f, 0.96f, 0.892f);
            UIThemeFactory.ConfigureHorizontal(themeBar, new RectOffset(0, 0, 0, 0), 10, true, true);
            _tenantText = UIThemeFactory.CreateText(themeBar.transform, "Công ty thuê: 0/6", _font, 21, FontStyle.Bold, UIThemeFactory.BrownDark);
            UIThemeFactory.CreateStyledButton(themeBar.transform, "Hiện đại", UIThemeFactory.SkyBlue, _font, 20, () => ApplyStyle(0), 16);
            UIThemeFactory.CreateStyledButton(themeBar.transform, "Sáng tạo", UIThemeFactory.MintGreen, _font, 20, () => ApplyStyle(1), 16);
            UIThemeFactory.CreateStyledButton(themeBar.transform, "Doanh nhân", UIThemeFactory.CaramelBorder, _font, 20, () => ApplyStyle(2), 16);

            // 4. Thanh nâng cấp 6 hạng mục trượt ngang bên dưới
            var catPanel = UIThemeFactory.CreateFramedPanel(_rootObj.transform, "OfficeCatalog", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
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

            ApplyStyle(0);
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

            if (_workerRt != null)
            {
                _workerPhase += dt * 5f;
                var p = _workerRt.anchoredPosition; p.x += _workerDir * 72f * dt;
                if (p.x > 260f) { p.x = 260f; _workerDir = -1; } else if (p.x < -260f) { p.x = -260f; _workerDir = 1; }
                p.y = -155f + Mathf.Abs(Mathf.Sin(_workerPhase)) * 7f;
                _workerRt.anchoredPosition = p;
            }
        }

        private void ApplyStyle(int idx)
        {
            if (idx == 0) { _skyBgImg.color = new Color(0.76f, 0.89f, 0.96f); _buildingShellImg.color = UIThemeFactory.SkyBlue; _upperFloorImg.color = UIThemeFactory.Cream; _lowerFloorImg.color = UIThemeFactory.CreamWarm; }
            else if (idx == 1) { _skyBgImg.color = new Color(0.82f, 0.94f, 0.84f); _buildingShellImg.color = UIThemeFactory.MintDark; _upperFloorImg.color = new Color(0.95f, 0.99f, 0.96f); _lowerFloorImg.color = UIThemeFactory.Cream; }
            else { _skyBgImg.color = new Color(0.94f, 0.88f, 0.78f); _buildingShellImg.color = UIThemeFactory.CaramelBorder; _upperFloorImg.color = UIThemeFactory.CreamWarm; _lowerFloorImg.color = UIThemeFactory.CreamDark; }
        }

        public void Refresh()
        {
            UIThemeFactory.ClearChildren(_slotLayer); UIThemeFactory.ClearChildren(_catalogContent); _pulsingSlots.Clear();
            var officeMod = FindOfficeModule(); if (officeMod == null) return;
            UpdateCash(_game.SaveData.totalCash);

            var st = _game.SaveData.GetOrCreateModule(officeMod.moduleId);
            if (!st.isUnlocked)
            {
                _rentIncomeText.text = "Chưa khai trương tòa nhà";
                _tenantText.text = "Công ty thuê: 0/6";

                var prev = UIThemeFactory.CreateCard(_slotLayer, "BldgPrev", Color.white, 20, false, true);
                UIThemeFactory.SetAnchor(prev, 0.24f, 0.38f, 0.76f, 0.84f);
                var sp = Resources.Load<Sprite>("Sprites/bld_office_tower") ?? Resources.Load<Sprite>("Sprites/off_facade");
                if (sp != null) { var im = prev.GetComponent<Image>(); im.sprite = sp; im.type = Image.Type.Simple; im.preserveAspect = true; }
                else UIThemeFactory.Stretch(UIThemeFactory.CreateText(prev.transform, "TÒA NHÀ VĂN PHÒNG\n6 TẦNG CHO THUÊ", _font, 28, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter).rectTransform);

                var btn = UIThemeFactory.CreateStyledButton(_slotLayer, "XÂY TÒA NHÀ VĂN PHÒNG ($" + BigNumberFormatter.Format(officeMod.unlockCost) + ")", UIThemeFactory.MintGreen, _font, 25, () =>
                {
                    if (_game.TryUnlockModule(officeMod.moduleId)) { _fx.SpawnBurst(Vector2.zero, UIThemeFactory.Gold, UIThemeFactory.MintGreen, 28); Refresh(); }
                }, 22);
                UIThemeFactory.SetAnchor(btn.gameObject, 0.12f, 0.16f, 0.88f, 0.30f);
                return;
            }

            double officeIncome = 0; int activeRooms = 0;
            // 3 ô tầng trên (Phòng họp, Pantry, Giám đốc) + 3 ô tầng trệt (Mặt tiền, Lễ tân, Bàn làm việc)
            Vector2[] anchors = {
                new Vector2(-280f, -155f), new Vector2(0f, -155f), new Vector2(280f, -155f),
                new Vector2(-280f, 165f), new Vector2(0f, 165f), new Vector2(280f, 165f)
            };

            for (int i = 0; i < officeMod.upgrades.Count; i++)
            {
                var u = officeMod.upgrades[i];
                int lvl = _game.SaveData.GetUpgradeLevel(officeMod.moduleId, u.upgradeId);
                if (lvl > 0) { activeRooms++; officeIncome += EconomyFormula.GetUpgradeIncomePerSec(u, lvl); }
                Vector2 pos = anchors[i % anchors.Length];
                BuildOfficeSlot(officeMod, u, lvl, pos);
                BuildCatalogCard(officeMod, u, lvl, pos);
            }

            _rentIncomeText.text = "Tiền thuê: +$" + BigNumberFormatter.Format(officeIncome * _meta.GetMetaBonusMultiplier()) + "/s";
            _tenantText.text = "Công ty thuê: " + activeRooms + "/" + officeMod.upgrades.Count;
        }

        private void BuildOfficeSlot(ModuleConfig mod, UpgradeConfig u, int lvl, Vector2 pos)
        {
            var go = new GameObject("OffSlot_" + u.upgradeId, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_slotLayer, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(230f, 185f);

            var img = go.GetComponent<Image>();
            string uid = u.upgradeId;
            bool built = lvl > 0;
            bool max = lvl >= u.maxLevel;
            double nextCost = EconomyFormula.GetUpgradeCost(u, lvl);

            if (built)
            {
                img.sprite = UIThemeFactory.GetFurnitureSprite(uid);
                img.type = Image.Type.Simple; img.preserveAspect = true; img.color = Color.white;

                var tag = UIThemeFactory.CreateCard(rt, "Tag", UIThemeFactory.BrownDark, 12, false, false);
                UIThemeFactory.SetAnchor(tag, 0.02f, -0.18f, 0.98f, 0.08f);
                UIThemeFactory.Stretch(UIThemeFactory.CreateText(tag.transform, u.name + " (Lv." + lvl + ")", _font, 16, FontStyle.Bold, UIThemeFactory.Cream, TextAnchor.MiddleCenter).rectTransform);

                go.GetComponent<Button>().onClick.AddListener(() =>
                {
                    if (!max && _game.TryBuyUpgrade(mod.moduleId, uid))
                    {
                        _fx.PopTransform(rt);
                        _fx.SpawnBurst(pos + new Vector2(0f, 80f), UIThemeFactory.Gold, UIThemeFactory.SkyBlue, 18);
                        Refresh();
                    }
                    else
                    {
                        _fx.PopTransform(rt);
                        EventBus.RaiseNotification(u.name + " Lv." + lvl + "/" + u.maxLevel + " (+$" + BigNumberFormatter.Format(EconomyFormula.GetUpgradeIncomePerSec(u, lvl)) + "/s)");
                    }
                });
            }
            else
            {
                img.sprite = UIThemeFactory.GetDashedSlotSprite(); img.type = Image.Type.Sliced; img.color = Color.white;
                _pulsingSlots.Add(rt);
                UIThemeFactory.Stretch(UIThemeFactory.CreateText(rt, "+ " + u.name + "\n$" + BigNumberFormatter.Format(nextCost), _font, 18, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter).rectTransform);
                go.GetComponent<Button>().onClick.AddListener(() => TryUpgradeOfficeItem(mod.moduleId, uid, pos));
            }
        }

        private void BuildCatalogCard(ModuleConfig mod, UpgradeConfig u, int lvl, Vector2 pos)
        {
            bool max = lvl >= u.maxLevel;
            double cost = EconomyFormula.GetUpgradeCost(u, lvl);
            var card = UIThemeFactory.CreateFramedPanel(_catalogContent, "OCat_" + u.upgradeId, UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 20, 3f);
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(275f, 0f);
            UIThemeFactory.ConfigureVertical(card, new RectOffset(14, 14, 10, 10), 6, false);

            var iconWrap = UIThemeFactory.CreateCard(card.transform, "IconBg", UIThemeFactory.Cream, 14, false, false);
            UIThemeFactory.AddLayout(iconWrap, minH: 96);
            var ic = new GameObject("Img", typeof(RectTransform), typeof(Image)); ic.transform.SetParent(iconWrap.transform, false);
            var icImg = ic.GetComponent<Image>(); icImg.sprite = UIThemeFactory.GetFurnitureSprite(u.upgradeId); icImg.preserveAspect = true;
            UIThemeFactory.SetAnchor(ic, 0.12f, 0.06f, 0.88f, 0.94f);

            UIThemeFactory.CreateText(card.transform, u.name, _font, 19, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
            string stat = "Lv." + lvl + "/" + u.maxLevel + " • +$" + BigNumberFormatter.Format(EconomyFormula.GetUpgradeIncomePerSec(u, Math.Max(1, lvl))) + "/s";
            UIThemeFactory.CreateText(card.transform, stat, _font, 17, FontStyle.Bold, UIThemeFactory.MintDark, TextAnchor.MiddleCenter);

            string uid = u.upgradeId;
            string lbl = max ? "TỐI ĐA ✓" : (lvl == 0 ? "Xây $" + BigNumberFormatter.Format(cost) : "Nâng $" + BigNumberFormatter.Format(cost));
            var btn = UIThemeFactory.CreateStyledButton(card.transform, lbl, max ? UIThemeFactory.GrayBtn : UIThemeFactory.MintGreen, _font, 20, () => { if (!max) TryUpgradeOfficeItem(mod.moduleId, uid, pos); }, 16);
            UIThemeFactory.AddLayout(btn.gameObject, minH: 58);
        }

        private void TryUpgradeOfficeItem(string modId, string upgId, Vector2 pos)
        {
            if (_game.TryBuyUpgrade(modId, upgId))
            {
                _fx.SpawnBurst(pos + new Vector2(0f, 80f), UIThemeFactory.Gold, UIThemeFactory.MintGreen, 22);
                Refresh();
            }
        }

        private ModuleConfig FindOfficeModule()
        {
            foreach (var m in _game.GetCurrentCity().modules) if (m.moduleId.Contains("office")) return m;
            return null;
        }
    }
}
