using System;
using System.Collections.Generic;
using IdleCityTycoon.Core;
using IdleCityTycoon.Modules;
using IdleCityTycoon.Services;
using UnityEngine;
using UnityEngine.UI;

namespace IdleCityTycoon.Views
{
    public class CozyModalsView
    {
        private readonly GameStateManager _game;
        private readonly CityMetaState _meta;
        private readonly CityStageView _stage;
        private readonly IAuthCloudService _auth;
        private readonly Transform _parent;
        private readonly Font _font;
        private readonly PixelFXController _fx;
        private readonly Action _onRefreshAll;
        private readonly Action _onEnterHouse;

        private GameObject _activeSheet, _activeModal, _vipOverlay, _hireOverlay;
        private Text _vipRoleText, _vipRewardText;
        private Button _vipWatchBtn;

        private string _currentZoneId = "";
        private int _worldMapIdx = 0;
        private int _staffTab = 0, _researchTab = 0, _shopTab = 0, _statsTab = 0;

        public CozyModalsView(GameStateManager game, CityMetaState meta, CityStageView stage, IAuthCloudService auth, Transform parent, Font font, PixelFXController fx, Action onRefreshAll, Action onEnterHouse)
        {
            _game = game; _meta = meta; _stage = stage; _auth = auth;
            _parent = parent; _font = font; _fx = fx;
            _onRefreshAll = onRefreshAll; _onEnterHouse = onEnterHouse;
            BuildCelebrityPopup();
        }

        public void CloseAll()
        {
            if (_activeSheet != null) { UnityEngine.Object.Destroy(_activeSheet); _activeSheet = null; }
            if (_activeModal != null) { UnityEngine.Object.Destroy(_activeModal); _activeModal = null; }
            if (_hireOverlay != null) { UnityEngine.Object.Destroy(_hireOverlay); _hireOverlay = null; }
            if (_vipOverlay != null) _vipOverlay.SetActive(false);
        }

        // --- 1. BOTTOM SHEET: BUILD UP / UPGRADE DETAIL (Đợt 1 & 4) ---
        public void OpenZoneSheet(string zoneId)
        {
            CloseAll();
            _currentZoneId = zoneId;
            _stage.FocusOnZone(zoneId);

            _activeSheet = CreateOverlay(0.35f, CloseAll);
            var city = _game.GetCurrentCity();
            bool isShowroom = zoneId == "SHOWROOM";
            ModuleConfig mod = isShowroom ? null : city.modules.Find(m => m.moduleId == zoneId);

            // Cảnh báo thiếu hạng mục giống Đợt 4 (nếu Showroom chưa đủ điều kiện)
            if (isShowroom && !_game.AreAllModulesCompleted())
            {
                var warn = UIThemeFactory.CreateCard(_activeSheet.transform, "WarnBar", UIThemeFactory.BrownDark, 14, false, true);
                UIThemeFactory.SetAnchor(warn, 0.36f, 0.565f, 0.96f, 0.612f);
                UIThemeFactory.ConfigureHorizontal(warn, new RectOffset(14, 10, 6, 6), 8, false, true);
                UIThemeFactory.CreateText(warn.transform, "⚠ Còn khu vực chưa tối đa!", _font, 20, FontStyle.Bold, UIThemeFactory.Gold);
                UIThemeFactory.AddLayout(UIThemeFactory.CreateStyledButton(warn.transform, "➔", UIThemeFactory.MintGreen, _font, 22, () => OpenExpand(), 10).gameObject, minW: 58);
            }

            var sheet = UIThemeFactory.CreateFramedPanel(_activeSheet.transform, "ZoneSheet", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(sheet, 0.03f, 0.025f, 0.97f, 0.555f);
            UIThemeFactory.ConfigureVertical(sheet, new RectOffset(16, 16, 12, 16), 12, false);

            string title = isShowroom ? "Showroom Car" : (mod != null ? mod.moduleName : "Khu vực");
            UIThemeFactory.CreatePinkRibbon(sheet.transform, title, _font, 30, () => CycleZone(-1), () => CycleZone(1), CloseAll);

            if (isShowroom)
            {
                bool ready = _game.AreAllModulesCompleted();
                BuildPreviewBody(sheet.transform, "Mua " + city.transitionCar.carName + " để lái sang thành phố tiếp theo!", "SHOWROOM",
                    ready ? "BUILD UP" : "CHƯA ĐỦ SAO", "$" + BigNumberFormatter.Format(city.transitionCar.unlockCost),
                    ready ? UIThemeFactory.MintGreen : UIThemeFactory.GrayBtn, () => { if (_game.TryBuyTransitionCar()) { CloseAll(); _onRefreshAll?.Invoke(); } });
                return;
            }
            if (mod == null) return;

            var st = _game.SaveData.GetOrCreateModule(mod.moduleId);
            if (!st.isUnlocked)
            {
                string desc = "Khu vực " + mod.moduleName + " giúp tăng mạnh thu nhập cho thành phố của bạn.";
                BuildPreviewBody(sheet.transform, desc, mod.moduleId, "BUILD UP", "$" + BigNumberFormatter.Format(mod.unlockCost), UIThemeFactory.MintGreen,
                    () => { if (_game.TryUnlockModule(mod.moduleId)) { _fx.SpawnBurst(Vector2.zero, UIThemeFactory.Gold, UIThemeFactory.MintGreen, 24); OpenZoneSheet(mod.moduleId); _onRefreshAll?.Invoke(); } });
                return;
            }

            // Thanh thống kê nâu đậm + Thanh Rank 3 sao (Đợt 1 & 4)
            int curLvl = 0, maxLvl = 0; double modIncome = 0;
            foreach (var u in mod.upgrades)
            {
                int l = _game.SaveData.GetUpgradeLevel(mod.moduleId, u.upgradeId);
                curLvl += l; maxLvl += u.maxLevel;
                modIncome += EconomyFormula.GetUpgradeIncomePerSec(u, l);
            }
            var statsBar = UIThemeFactory.CreateCard(sheet.transform, "StatsBar", UIThemeFactory.BrownDark, 12, false, false);
            UIThemeFactory.AddLayout(statsBar, minH: 46, flexH: 0);
            UIThemeFactory.ConfigureHorizontal(statsBar, new RectOffset(16, 16, 4, 4), 10, true, true);
            UIThemeFactory.CreateText(statsBar.transform, "Thu: $" + BigNumberFormatter.Format(modIncome) + "/s", _font, 20, FontStyle.Bold, UIThemeFactory.Cream, TextAnchor.MiddleCenter);
            UIThemeFactory.CreateText(statsBar.transform, "Cấp: " + curLvl + "/" + maxLvl, _font, 20, FontStyle.Bold, UIThemeFactory.Gold, TextAnchor.MiddleCenter);
            UIThemeFactory.CreateText(statsBar.transform, "Hệ số: x" + _meta.GetMetaBonusMultiplier().ToString("0.#"), _font, 20, FontStyle.Bold, UIThemeFactory.MintGreen, TextAnchor.MiddleCenter);

            var rankRow = new GameObject("RankRow", typeof(RectTransform)); rankRow.transform.SetParent(sheet.transform, false);
            UIThemeFactory.AddLayout(rankRow, minH: 72, flexH: 0);
            UIThemeFactory.ConfigureHorizontal(rankRow, new RectOffset(8, 8, 2, 2), 12, false, true);
            var rankBadge = UIThemeFactory.CreateCard(rankRow.transform, "RankBadge", UIThemeFactory.Gold, 14, true, false);
            UIThemeFactory.AddLayout(rankBadge, minW: 96);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(rankBadge.transform, "Rank\n" + (1 + curLvl / 4), _font, 20, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter).rectTransform);

            var barCol = new GameObject("BarCol", typeof(RectTransform)); barCol.transform.SetParent(rankRow.transform, false);
            UIThemeFactory.AddLayout(barCol, flexW: 1); UIThemeFactory.ConfigureVertical(barCol, new RectOffset(0, 0, 4, 4), 4, false);
            var barBg = UIThemeFactory.CreateCard(barCol.transform, "BarBg", UIThemeFactory.BrownDark, 10, false, false);
            UIThemeFactory.AddLayout(barBg, minH: 22, flexH: 0);
            var fill = UIThemeFactory.CreateCard(barBg.transform, "Fill", UIThemeFactory.Gold, 10, false, false);
            UIThemeFactory.SetAnchor(fill, 0f, 0f, maxLvl > 0 ? (float)curLvl / maxLvl : 0f, 1f);
            UIThemeFactory.CreateText(barCol.transform, "Mốc thưởng:  ★ $500    ★ $2.5K    ★ 5 Ý tưởng", _font, 18, FontStyle.Bold, UIThemeFactory.BrownMid, TextAnchor.MiddleLeft);

            // Công tắc Max
            var optRow = new GameObject("OptRow", typeof(RectTransform)); optRow.transform.SetParent(sheet.transform, false);
            UIThemeFactory.AddLayout(optRow, minH: 40, flexH: 0);
            UIThemeFactory.ConfigureHorizontal(optRow, new RectOffset(8, 8, 0, 0), 8, false, true);
            UIThemeFactory.AddLayout(UIThemeFactory.CreateText(optRow.transform, "Danh sách nâng cấp", _font, 20, FontStyle.Bold, UIThemeFactory.BrownMid).gameObject, flexW: 1);
            var maxBtn = UIThemeFactory.CreateStyledButton(optRow.transform, _meta.UpgradeMaxMode ? "Max: BẬT" : "Max: TẮT", _meta.UpgradeMaxMode ? UIThemeFactory.MintDark : UIThemeFactory.BrownMid, _font, 18, () => { _meta.UpgradeMaxMode = !_meta.UpgradeMaxMode; OpenZoneSheet(zoneId); }, 12);
            UIThemeFactory.AddLayout(maxBtn.gameObject, minW: 135);

            // 3 dòng nâng cấp chi tiết
            foreach (var u in mod.upgrades)
            {
                int lvl = _game.SaveData.GetUpgradeLevel(mod.moduleId, u.upgradeId);
                bool max = lvl >= u.maxLevel;
                double cost = EconomyFormula.GetUpgradeCost(u, lvl);
                var rowCard = UIThemeFactory.CreateFramedPanel(sheet.transform, "Row_" + u.upgradeId, UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 16, 3f);
                UIThemeFactory.AddLayout(rowCard, minH: 118, flexH: 0);
                UIThemeFactory.ConfigureHorizontal(rowCard, new RectOffset(14, 14, 10, 10), 12, false, true);

                var lvlBox = UIThemeFactory.CreateCard(rowCard.transform, "Lvl", UIThemeFactory.RibbonPink, 12, false, false);
                UIThemeFactory.AddLayout(lvlBox, minW: 96);
                UIThemeFactory.Stretch(UIThemeFactory.CreateText(lvlBox.transform, "Lvl." + lvl + "\n/" + u.maxLevel, _font, 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter).rectTransform);

                var info = new GameObject("Info", typeof(RectTransform)); info.transform.SetParent(rowCard.transform, false);
                UIThemeFactory.AddLayout(info, flexW: 1); UIThemeFactory.ConfigureVertical(info, new RectOffset(0, 0, 2, 2), 4, false);
                UIThemeFactory.CreateText(info.transform, u.name, _font, 23, FontStyle.Bold, UIThemeFactory.BrownDark);
                UIThemeFactory.CreateText(info.transform, "+$" + BigNumberFormatter.Format(EconomyFormula.GetUpgradeIncomePerSec(u, lvl)) + "/s  •  " + u.category, _font, 19, FontStyle.Normal, UIThemeFactory.BrownMid);

                string uid = u.upgradeId;
                bool canAfford = !max && _game.SaveData.totalCash >= cost;
                string btnLbl = max ? "TỐI ĐA" : "UPGRADE\n$" + BigNumberFormatter.Format(cost);
                var upBtn = UIThemeFactory.CreateStyledButton(rowCard.transform, btnLbl, max ? UIThemeFactory.GrayBtn : (canAfford ? UIThemeFactory.MintGreen : UIThemeFactory.GrayBtn), _font, 20, () =>
                {
                    if (max) return;
                    bool bought = false;
                    if (_meta.UpgradeMaxMode) { while (_game.TryBuyUpgrade(mod.moduleId, uid)) bought = true; }
                    else bought = _game.TryBuyUpgrade(mod.moduleId, uid);
                    if (bought) { _fx.SpawnBurst(new Vector2(220f, -200f), UIThemeFactory.MintGreen, UIThemeFactory.Gold, 16); OpenZoneSheet(zoneId); _onRefreshAll?.Invoke(); }
                }, 16);
                UIThemeFactory.AddLayout(upBtn.gameObject, minW: 210);
            }
        }

        private void BuildPreviewBody(Transform parent, string desc, string spriteKey, string btnTop, string btnPrice, Color btnCol, Action onClick)
        {
            UIThemeFactory.CreateText(parent, desc, _font, 24, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
            var prev = UIThemeFactory.CreateFramedPanel(parent, "Preview", UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 20, 4f);
            UIThemeFactory.AddLayout(prev, minH: 260, flexH: 1);
            var imgObj = new GameObject("Img", typeof(RectTransform), typeof(Image)); imgObj.transform.SetParent(prev.transform, false);
            var im = imgObj.GetComponent<Image>();
            im.sprite = ZoneSpriteHelper.GetZoneSprite(spriteKey, UIThemeFactory.CreamWarm, UIThemeFactory.RibbonPink, UIThemeFactory.MintGreen);
            im.preserveAspect = true;
            UIThemeFactory.SetAnchor(imgObj, 0.16f, 0.08f, 0.84f, 0.92f);

            var btn = UIThemeFactory.CreateStyledButton(parent, btnTop + "\n" + btnPrice, btnCol, _font, 24, onClick, 20);
            UIThemeFactory.AddLayout(btn.gameObject, minH: 108, flexH: 0);
        }

        private void CycleZone(int dir)
        {
            var ids = new List<string>();
            foreach (var m in _game.GetCurrentCity().modules) ids.Add(m.moduleId);
            ids.Add("SHOWROOM");
            int idx = ids.IndexOf(_currentZoneId);
            string next = ids[(idx + dir + ids.Count) % ids.Count];
            if (next.Contains("house")) { CloseAll(); _onEnterHouse?.Invoke(); }
            else OpenZoneSheet(next);
        }

        // --- 2. WORLD MAP MODAL (Đợt 4) ---
        public void OpenWorldMap()
        {
            CloseAll();
            _activeModal = CreateOverlay(0.65f, CloseAll);

            var bgSea = UIThemeFactory.CreateCard(_activeModal.transform, "WorldSea", new Color(0.24f, 0.80f, 0.90f), 0, false, false);
            UIThemeFactory.Stretch(bgSea.GetComponent<RectTransform>());

            string[] names = { "Hometown", "Italy", "Windmill Coast", "Golden Sands" };
            string[] rev = { "X1", "X2", "X4", "???" };
            string[] rew = { "No rewards yet", "20 Gems", "50 Gems", "???" };
            string[] items = { "Coffee • Sushi • My House", "Gelato • Pizza • Villa", "Tulip Café • Windmill", "???" };
            Color[] landCols = { new Color(0.56f, 0.84f, 0.34f), new Color(0.68f, 0.86f, 0.38f), new Color(0.52f, 0.82f, 0.44f), new Color(0.95f, 0.78f, 0.38f) };

            // Nửa trên: Đảo minh họa & vị trí thành phố
            var island = UIThemeFactory.CreateCard(bgSea.transform, "Island", landCols[_worldMapIdx], 48, true, true);
            UIThemeFactory.SetAnchor(island, 0.08f, 0.55f, 0.92f, 0.88f);
            UIThemeFactory.ConfigureVertical(island, new RectOffset(28, 28, 36, 28), 16, false);
            UIThemeFactory.CreateText(island.transform, "★  " + names[_worldMapIdx].ToUpper() + "  ★", _font, 42, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            var landmark = UIThemeFactory.CreateCard(island.transform, "Landmark", UIThemeFactory.Cream, 26, false, true);
            UIThemeFactory.AddLayout(landmark, flexH: 1);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(landmark.transform, _worldMapIdx == 0 ? "Tổ hợp Sunrise City\n(Thành phố hiện tại)" : "Khu vực mở khóa mới\n" + items[_worldMapIdx], _font, 28, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter).rectTransform);

            // Nửa dưới: Thẻ thông tin Revenue / Rewards / New
            var card = UIThemeFactory.CreateFramedPanel(bgSea.transform, "MapCard", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(card, 0.04f, 0.04f, 0.96f, 0.51f);
            UIThemeFactory.ConfigureVertical(card, new RectOffset(18, 18, 14, 18), 14, false);
            UIThemeFactory.CreatePinkRibbon(card.transform, "Revenue", _font, 28, null, null, CloseAll);

            var revBox = UIThemeFactory.CreateFramedPanel(card.transform, "RevBox", UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 16, 3f);
            UIThemeFactory.AddLayout(revBox, minH: 105, flexH: 0);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(revBox.transform, "Thu nhập toàn khu:  " + rev[_worldMapIdx], _font, 36, FontStyle.Bold, UIThemeFactory.MintDark, TextAnchor.MiddleCenter).rectTransform);

            var midRow = new GameObject("MidRow", typeof(RectTransform)); midRow.transform.SetParent(card.transform, false);
            UIThemeFactory.AddLayout(midRow, flexH: 1); UIThemeFactory.ConfigureHorizontal(midRow, new RectOffset(0, 0, 0, 0), 12, true, true);

            var rewBox = UIThemeFactory.CreateFramedPanel(midRow.transform, "RewBox", UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 16, 3f);
            UIThemeFactory.ConfigureVertical(rewBox, new RectOffset(10, 10, 8, 8), 8, false);
            UIThemeFactory.AddLayout(UIThemeFactory.CreateCard(rewBox.transform, "H", UIThemeFactory.RibbonPink, 10, false, false), minH: 40);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(rewBox.transform.GetChild(1), "Rewards", _font, 22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter).rectTransform);
            UIThemeFactory.CreateText(rewBox.transform, rew[_worldMapIdx], _font, 24, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);

            var newBox = UIThemeFactory.CreateFramedPanel(midRow.transform, "NewBox", UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 16, 3f);
            UIThemeFactory.ConfigureVertical(newBox, new RectOffset(10, 10, 8, 8), 8, false);
            UIThemeFactory.AddLayout(UIThemeFactory.CreateCard(newBox.transform, "H", UIThemeFactory.RibbonPink, 10, false, false), minH: 40);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(newBox.transform.GetChild(1), "New", _font, 22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter).rectTransform);
            UIThemeFactory.CreateText(newBox.transform, items[_worldMapIdx], _font, 21, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);

            var navRow = new GameObject("NavRow", typeof(RectTransform)); navRow.transform.SetParent(card.transform, false);
            UIThemeFactory.AddLayout(navRow, minH: 88, flexH: 0); UIThemeFactory.ConfigureHorizontal(navRow, new RectOffset(0, 0, 0, 0), 12, false, true);
            if (_worldMapIdx > 0) UIThemeFactory.AddLayout(UIThemeFactory.CreateStyledButton(navRow.transform, "◀", UIThemeFactory.Gold, _font, 30, () => { _worldMapIdx--; OpenWorldMap(); }, 16).gameObject, minW: 84);
            string status = _worldMapIdx == 0 ? "📍 Current location" : _meta.Data.completedQuests + "/" + _meta.TotalCityQuests + " Nhiệm vụ";
            var stBtn = UIThemeFactory.CreateStyledButton(navRow.transform, status, _worldMapIdx == 0 ? UIThemeFactory.MintGreen : UIThemeFactory.GrayBtn, _font, 24, () => { if (_worldMapIdx == 0) CloseAll(); else EventBus.RaiseNotification("Hoàn thành đủ nhiệm vụ & mua xe để mở vùng mới!"); }, 18);
            UIThemeFactory.AddLayout(stBtn.gameObject, flexW: 1);
            if (_worldMapIdx < names.Length - 1) UIThemeFactory.AddLayout(UIThemeFactory.CreateStyledButton(navRow.transform, "▶", UIThemeFactory.Gold, _font, 30, () => { _worldMapIdx++; OpenWorldMap(); }, 16).gameObject, minW: 84);
        }

        // --- 3. STATISTICS MODAL (Đợt 4) ---
        public void OpenStatistics()
        {
            CloseAll();
            _activeModal = CreateOverlay(0.60f, CloseAll);
            var box = UIThemeFactory.CreateFramedPanel(_activeModal.transform, "StatsBox", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(box, 0.05f, 0.14f, 0.95f, 0.84f);
            UIThemeFactory.ConfigureVertical(box, new RectOffset(20, 20, 14, 18), 12, false);
            UIThemeFactory.CreatePinkRibbon(box.transform, "STATISTICS", _font, 32, null, null, CloseAll);
            UIThemeFactory.CreateText(box.transform, "DAY " + _meta.Data.day, _font, 30, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);

            AddStatRow(box.transform, "Employees", _meta.GetTotalEmployees().ToString());
            AddStatRow(box.transform, "Total Income", "$" + BigNumberFormatter.Format(_meta.Data.totalIncomeRecorded));
            AddStatRow(box.transform, "Last day Income", "$" + BigNumberFormatter.Format(_meta.Data.lastDayIncome));
            AddStatRow(box.transform, "Income / sec", "+$" + BigNumberFormatter.Format(_meta.GetDisplayedIncomePerSec()));

            var tabRow = new GameObject("Tabs", typeof(RectTransform)); tabRow.transform.SetParent(box.transform, false);
            UIThemeFactory.AddLayout(tabRow, minH: 60, flexH: 0); UIThemeFactory.ConfigureHorizontal(tabRow, new RectOffset(40, 40, 0, 0), 12, true, true);
            UIThemeFactory.CreateStyledButton(tabRow.transform, "Product", _statsTab == 0 ? UIThemeFactory.RibbonPink : UIThemeFactory.CreamDark, _font, 22, () => { _statsTab = 0; OpenStatistics(); }, 14, _statsTab == 0 ? Color.white : UIThemeFactory.BrownDark);
            UIThemeFactory.CreateStyledButton(tabRow.transform, "Upgrade", _statsTab == 1 ? UIThemeFactory.RibbonPink : UIThemeFactory.CreamDark, _font, 22, () => { _statsTab = 1; OpenStatistics(); }, 14, _statsTab == 1 ? Color.white : UIThemeFactory.BrownDark);

            foreach (var mod in _game.GetCurrentCity().modules)
            {
                if (mod.moduleType != "Service") continue;
                var st = _game.SaveData.GetOrCreateModule(mod.moduleId);
                var c = UIThemeFactory.CreateFramedPanel(box.transform, "Stat_" + mod.moduleId, UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 16, 3f);
                UIThemeFactory.AddLayout(c, minH: 108, flexH: 0); UIThemeFactory.ConfigureHorizontal(c, new RectOffset(14, 14, 10, 10), 12, false, true);
                var col = new GameObject("Col", typeof(RectTransform)); col.transform.SetParent(c.transform, false);
                UIThemeFactory.AddLayout(col, flexW: 1); UIThemeFactory.ConfigureVertical(col, new RectOffset(0, 0, 0, 0), 4, false);
                UIThemeFactory.CreateText(col.transform, mod.moduleName, _font, 24, FontStyle.Bold, UIThemeFactory.RibbonPinkDark);
                if (st.isUnlocked)
                {
                    double inc = 0; foreach (var u in mod.upgrades) inc += EconomyFormula.GetUpgradeIncomePerSec(u, _game.SaveData.GetUpgradeLevel(mod.moduleId, u.upgradeId));
                    UIThemeFactory.CreateText(col.transform, "Doanh thu hiện tại: +$" + BigNumberFormatter.Format(inc) + "/s", _font, 20, FontStyle.Bold, UIThemeFactory.BrownDark);
                }
                else
                {
                    UIThemeFactory.CreateText(col.transform, "Cần mở rộng khu vực này", _font, 20, FontStyle.Bold, UIThemeFactory.Coral);
                    UIThemeFactory.AddLayout(UIThemeFactory.CreateStyledButton(c.transform, "➔", UIThemeFactory.MintGreen, _font, 24, () => OpenExpand(), 14).gameObject, minW: 72);
                }
            }
        }

        private void AddStatRow(Transform p, string k, string v)
        {
            var row = new GameObject("SR", typeof(RectTransform)); row.transform.SetParent(p, false);
            UIThemeFactory.AddLayout(row, minH: 38, flexH: 0); UIThemeFactory.ConfigureHorizontal(row, new RectOffset(16, 16, 0, 0), 8, false, true);
            UIThemeFactory.AddLayout(UIThemeFactory.CreateText(row.transform, k, _font, 23, FontStyle.Bold, UIThemeFactory.BrownDark).gameObject, flexW: 1);
            UIThemeFactory.CreateText(row.transform, v, _font, 23, FontStyle.Bold, UIThemeFactory.MintDark, TextAnchor.MiddleRight);
        }

        // --- 4. EXPAND MODAL (Đợt 3) ---
        public void OpenExpand()
        {
            CloseAll();
            _activeModal = CreateOverlay(0.55f, CloseAll);
            var box = UIThemeFactory.CreateFramedPanel(_activeModal.transform, "ExpandBox", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(box, 0.04f, 0.14f, 0.96f, 0.78f);
            UIThemeFactory.ConfigureVertical(box, new RectOffset(18, 18, 14, 18), 14, false);
            UIThemeFactory.CreatePinkRibbon(box.transform, "EXPAND", _font, 32, null, null, CloseAll);

            int shown = 0;
            foreach (var mod in _game.GetCurrentCity().modules)
            {
                var st = _game.SaveData.GetOrCreateModule(mod.moduleId);
                if (st.isUnlocked) continue;
                shown++;
                bool building = _meta.ExpandingModuleId == mod.moduleId;
                var card = UIThemeFactory.CreateFramedPanel(box.transform, "Exp_" + mod.moduleId, UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 18, 3f);
                UIThemeFactory.AddLayout(card, minH: 185, flexH: 0);
                UIThemeFactory.ConfigureVertical(card, new RectOffset(14, 14, 10, 10), 8, false);

                var top = new GameObject("Top", typeof(RectTransform)); top.transform.SetParent(card.transform, false);
                UIThemeFactory.AddLayout(top, flexH: 1); UIThemeFactory.ConfigureHorizontal(top, new RectOffset(0, 0, 0, 0), 12, false, true);
                var info = new GameObject("Info", typeof(RectTransform)); info.transform.SetParent(top.transform, false);
                UIThemeFactory.AddLayout(info, flexW: 1); UIThemeFactory.ConfigureVertical(info, new RectOffset(0, 0, 0, 0), 4, false);
                UIThemeFactory.CreateText(info.transform, mod.moduleName, _font, 26, FontStyle.Bold, UIThemeFactory.RibbonPinkDark);
                UIThemeFactory.CreateText(info.transform, "Unlocks: " + mod.upgrades.Count + " hạng mục nâng cấp", _font, 20, FontStyle.Bold, UIThemeFactory.BrownDark);

                string mid = mod.moduleId;
                if (building)
                {
                    var btns = new GameObject("Btns", typeof(RectTransform)); btns.transform.SetParent(top.transform, false);
                    UIThemeFactory.AddLayout(btns, minW: 220); UIThemeFactory.ConfigureVertical(btns, new RectOffset(0, 0, 0, 0), 8, true);
                    UIThemeFactory.CreateStyledButton(btns.transform, "Skip Wait (5 💡)", UIThemeFactory.Gold, _font, 19, () => { if (_meta.SkipExpandWithIdeas()) { OpenExpand(); _onRefreshAll?.Invoke(); } }, 14, UIThemeFactory.BrownDark);
                    UIThemeFactory.CreateStyledButton(btns.transform, "Skip 15m ▶", UIThemeFactory.MintGreen, _font, 19, () => { _meta.SkipExpandWithAd(); OpenExpand(); _onRefreshAll?.Invoke(); }, 14);
                    var prog = UIThemeFactory.CreateCard(card.transform, "Prog", UIThemeFactory.BrownDark, 10, false, false);
                    UIThemeFactory.AddLayout(prog, minH: 38, flexH: 0);
                    UIThemeFactory.Stretch(UIThemeFactory.CreateText(prog.transform, "Đang thi công: " + CityMetaState.FormatTimer(_meta.ExpandSecondsRemaining), _font, 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter).rectTransform);
                }
                else
                {
                    bool can = _game.SaveData.totalCash >= mod.unlockCost;
                    var b = UIThemeFactory.CreateStyledButton(top.transform, "BUILD\n$" + BigNumberFormatter.Format(mod.unlockCost), can ? UIThemeFactory.MintGreen : UIThemeFactory.GrayBtn, _font, 22, () => { if (_meta.StartExpandModule(mid, 300f)) { OpenExpand(); _onRefreshAll?.Invoke(); } }, 16);
                    UIThemeFactory.AddLayout(b.gameObject, minW: 200);
                    UIThemeFactory.CreateText(card.transform, "Required: 5 minutes + 1 Builder", _font, 18, FontStyle.Bold, UIThemeFactory.BrownMid, TextAnchor.MiddleCenter);
                }
            }
            if (shown == 0) UIThemeFactory.CreateText(box.transform, "🎉 Tất cả khu vực trong thành phố đã được mở rộng!", _font, 26, FontStyle.Bold, UIThemeFactory.MintDark, TextAnchor.MiddleCenter);
        }

        // --- 5. RESEARCH MODAL (Đợt 3) ---
        public void OpenResearch(int tab = -1)
        {
            if (tab >= 0) _researchTab = tab;
            CloseAll();
            _activeModal = CreateOverlay(0.60f, CloseAll);
            var box = UIThemeFactory.CreateFramedPanel(_activeModal.transform, "ResearchBox", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(box, 0.04f, 0.10f, 0.96f, 0.86f);
            UIThemeFactory.ConfigureVertical(box, new RectOffset(16, 16, 14, 16), 12, false);
            UIThemeFactory.CreatePinkRibbon(box.transform, "RESEARCH", _font, 32, null, null, CloseAll);

            var tabs = new GameObject("Tabs", typeof(RectTransform)); tabs.transform.SetParent(box.transform, false);
            UIThemeFactory.AddLayout(tabs, minH: 58, flexH: 0); UIThemeFactory.ConfigureHorizontal(tabs, new RectOffset(0, 0, 0, 0), 8, true, true);
            string[] tNames = { "Services", "Bonus", "💎 Premium" };
            for (int i = 0; i < 3; i++)
            {
                int ci = i;
                UIThemeFactory.CreateStyledButton(tabs.transform, tNames[i], _researchTab == i ? UIThemeFactory.RibbonPink : UIThemeFactory.CreamDark, _font, 21, () => OpenResearch(ci), 14, _researchTab == i ? Color.white : UIThemeFactory.BrownDark);
            }

            var togRow = new GameObject("Tog", typeof(RectTransform)); togRow.transform.SetParent(box.transform, false);
            UIThemeFactory.AddLayout(togRow, minH: 42, flexH: 0); UIThemeFactory.ConfigureHorizontal(togRow, new RectOffset(6, 6, 0, 0), 10, false, true);
            UIThemeFactory.CreateText(togRow.transform, "Show researched", _font, 20, FontStyle.Bold, UIThemeFactory.BrownDark);
            UIThemeFactory.AddLayout(UIThemeFactory.CreateStyledButton(togRow.transform, _meta.ShowResearched ? "ON" : "OFF", _meta.ShowResearched ? UIThemeFactory.MintDark : UIThemeFactory.BrownMid, _font, 18, () => { _meta.ShowResearched = !_meta.ShowResearched; OpenResearch(); }, 12).gameObject, minW: 86);

            string[][] ids = {
                new[] { "res_latte", "res_omakase", "res_steak", "res_vipsuite" },
                new[] { "res_news", "res_tv", "res_cashier", "res_waiter" },
                new[] { "res_money", "res_robot", "res_ai", "res_relax" }
            };
            string[][] titles = {
                new[] { "Menu Latte Đặc Biệt", "Combo Sushi Omakase", "Tiệc Bít Tết 5 Sao", "Dịch Vụ Quản Gia" },
                new[] { "Newspapers Ad", "Television Ad", "Extra Cashier", "Extra Waiter" },
                new[] { "More Money!!!", "Autonomous Robot", "Machine Learning", "Relax Passive" }
            };
            double[] costs = { 500, 3, 25 };

            for (int i = 0; i < ids[_researchTab].Length; i++)
            {
                string rid = ids[_researchTab][i];
                bool done = _meta.Data.researchedIds.Contains(rid);
                if (done && !_meta.ShowResearched) continue;
                int cType = _researchTab;
                double cost = costs[cType] * (i + 1);
                string unit = cType == 0 ? "$" + BigNumberFormatter.Format(cost) : (cType == 1 ? cost + " 💡" : cost + " 💎");
                var card = UIThemeFactory.CreateFramedPanel(box.transform, "R_" + rid, _researchTab == 2 ? new Color(0.99f, 0.88f, 0.93f) : UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 16, 3f);
                UIThemeFactory.AddLayout(card, minH: 112, flexH: 0); UIThemeFactory.ConfigureHorizontal(card, new RectOffset(14, 14, 10, 10), 12, false, true);
                var col = new GameObject("Col", typeof(RectTransform)); col.transform.SetParent(card.transform, false);
                UIThemeFactory.AddLayout(col, flexW: 1); UIThemeFactory.ConfigureVertical(col, new RectOffset(0, 0, 0, 0), 4, false);
                UIThemeFactory.CreateText(col.transform, titles[_researchTab][i], _font, 23, FontStyle.Bold, UIThemeFactory.BrownDark);
                UIThemeFactory.CreateText(col.transform, done ? "✓ Đã hoàn thành (+15% thu nhập)" : "Tăng +15% tổng doanh thu toàn thành phố", _font, 19, FontStyle.Normal, UIThemeFactory.BrownMid);
                var btn = UIThemeFactory.CreateStyledButton(card.transform, done ? "XONG ✓" : unit, done ? UIThemeFactory.GrayBtn : UIThemeFactory.MintGreen, _font, 21, () => { if (!done && _meta.BuyResearch(rid, cType, cost)) { _fx.SpawnBurst(Vector2.zero, UIThemeFactory.Gold, UIThemeFactory.RibbonPink, 20); OpenResearch(); _onRefreshAll?.Invoke(); } }, 14);
                UIThemeFactory.AddLayout(btn.gameObject, minW: 175);
            }
        }

        // --- 6. STAFF & VIP COLLECTION + HIRE REVEAL (Đợt 2 & 3) ---
        public void OpenStaff(int tab = -1)
        {
            if (tab >= 0) _staffTab = tab;
            CloseAll();
            _activeModal = CreateOverlay(0.60f, CloseAll);
            var box = UIThemeFactory.CreateFramedPanel(_activeModal.transform, "StaffBox", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(box, 0.04f, 0.12f, 0.96f, 0.84f);
            UIThemeFactory.ConfigureVertical(box, new RectOffset(16, 16, 14, 16), 12, false);
            UIThemeFactory.CreatePinkRibbon(box.transform, "CITY STAFF", _font, 32, null, null, CloseAll);

            var tabs = new GameObject("Tabs", typeof(RectTransform)); tabs.transform.SetParent(box.transform, false);
            UIThemeFactory.AddLayout(tabs, minH: 56, flexH: 0); UIThemeFactory.ConfigureHorizontal(tabs, new RectOffset(0, 0, 0, 0), 8, true, true);
            string[] tNames = { "MANAGER", "CUSTOMER", "EXCHANGE" };
            for (int i = 0; i < 3; i++)
            {
                int ci = i;
                UIThemeFactory.CreateStyledButton(tabs.transform, tNames[i], _staffTab == i ? UIThemeFactory.RibbonPink : UIThemeFactory.CreamDark, _font, 20, () => OpenStaff(ci), 14, _staffTab == i ? Color.white : UIThemeFactory.BrownDark);
            }

            if (_staffTab == 0)
            {
                UIThemeFactory.CreateText(box.transform, "Quản lý sở hữu: " + _meta.Data.ownedManagers.Count + " (+10% thu nhập mỗi quản lý)", _font, 21, FontStyle.Bold, UIThemeFactory.MintDark, TextAnchor.MiddleCenter);
                string[] roles = { "COFFEE", "SUSHI", "RESTAURANT", "OFFICE" };
                for (int r = 0; r < roles.Length; r++)
                {
                    var row = new GameObject("R", typeof(RectTransform)); row.transform.SetParent(box.transform, false);
                    UIThemeFactory.AddLayout(row, minH: 130, flexH: 0); UIThemeFactory.ConfigureHorizontal(row, new RectOffset(4, 4, 4, 4), 10, false, true);
                    var lbl = UIThemeFactory.CreateCard(row.transform, "Pos", UIThemeFactory.Gold, 14, false, false);
                    UIThemeFactory.AddLayout(lbl, minW: 160);
                    UIThemeFactory.Stretch(UIThemeFactory.CreateText(lbl.transform, roles[r], _font, 19, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter).rectTransform);
                    for (int k = 0; k < 3; k++)
                    {
                        bool has = (r * 3 + k) < _meta.Data.ownedManagers.Count;
                        string mName = has ? _meta.Data.ownedManagers[r * 3 + k] : "Chưa tuyển";
                        var slot = UIThemeFactory.CreateFramedPanel(row.transform, "M", has ? new Color(0.62f, 0.88f, 0.78f) : UIThemeFactory.CreamDark, UIThemeFactory.CaramelBorder, 14, 3f);
                        UIThemeFactory.AddLayout(slot, flexW: 1);
                        UIThemeFactory.Stretch(UIThemeFactory.CreateText(slot.transform, (has ? "★\n" : "?\n") + mName, _font, 18, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter).rectTransform);
                    }
                }
                var hireBtn = UIThemeFactory.CreateStyledButton(box.transform, "Tuyển thêm Quản lý ở SHOP ➔", UIThemeFactory.MintGreen, _font, 23, () => OpenShop(1), 18);
                UIThemeFactory.AddLayout(hireBtn.gameObject, minH: 74, flexH: 0);
            }
            else if (_staffTab == 1)
            {
                UIThemeFactory.CreateText(box.transform, "MYSTERY & SVIP CUSTOMERS (Ghé thăm mỗi 5 phút)", _font, 21, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
                string[] vips = { "Food Blogger", "Ca Sĩ Hạng A", "Tỷ Phú Tech", "Hoa Hậu", "Streamer", "Đạo Diễn" };
                for (int r = 0; r < 2; r++)
                {
                    var row = new GameObject("VRow", typeof(RectTransform)); row.transform.SetParent(box.transform, false);
                    UIThemeFactory.AddLayout(row, minH: 185, flexH: 0); UIThemeFactory.ConfigureHorizontal(row, new RectOffset(4, 4, 4, 4), 10, true, true);
                    for (int c = 0; c < 3; c++)
                    {
                        var card = UIThemeFactory.CreateFramedPanel(row.transform, "Vip", UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 16, 3f);
                        UIThemeFactory.Stretch(UIThemeFactory.CreateText(card.transform, "★ SVIP ★\n" + vips[r * 3 + c] + "\n(Xem QC đón)", _font, 19, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter).rectTransform);
                    }
                }
            }
            else
            {
                UIThemeFactory.CreateText(box.transform, "Đổi Xu vàng lấy Vé tuyển Quản lý (10 Xu = 1 Vé Free Hire)", _font, 23, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
                var exBtn = UIThemeFactory.CreateStyledButton(box.transform, "Đổi 10 Xu ➔ +1 Vé Free Hire", UIThemeFactory.Gold, _font, 24, () =>
                {
                    if (_meta.Data.coins < 10) { EventBus.RaiseNotification("Cần 10 Xu vàng (nhận qua Nhiệm vụ)!"); return; }
                    _meta.Data.coins -= 10; _meta.Data.freeHireTickets++; _meta.Save(); _onRefreshAll?.Invoke(); OpenStaff(2);
                }, 18, UIThemeFactory.BrownDark);
                UIThemeFactory.AddLayout(exBtn.gameObject, minH: 90, flexH: 0);
            }
        }

        public void OpenHireReveal(bool isSenior)
        {
            CloseAll();
            _hireOverlay = UIThemeFactory.CreateCard(_parent, "HireReveal", new Color(0.45f, 0.25f, 0.14f), 0, false, false);
            UIThemeFactory.Stretch(_hireOverlay.GetComponent<RectTransform>());
            UIThemeFactory.ConfigureVertical(_hireOverlay, new RectOffset(40, 40, 180, 140), 32, false);
            UIThemeFactory.CreateText(_hireOverlay.transform, isSenior ? "Senior Hire" : "Free Hire", _font, 52, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            var cardBtn = UIThemeFactory.CreateStyledButton(_hireOverlay.transform, "★\nNHẤN ĐỂ MỞ THẺ", isSenior ? UIThemeFactory.RibbonPink : UIThemeFactory.MintGreen, _font, 34, () =>
            {
                var pulled = _meta.PerformHire(isSenior);
                ShowHireResults(isSenior, pulled);
            }, 26);
            UIThemeFactory.AddLayout(cardBtn.gameObject, minH: 480, flexH: 0);
            UIThemeFactory.CreateText(_hireOverlay.transform, "1  Tap to reveal!", _font, 36, FontStyle.Bold, UIThemeFactory.Cream, TextAnchor.MiddleCenter);
            var skip = UIThemeFactory.CreateStyledButton(_hireOverlay.transform, "Skip >>", UIThemeFactory.BrownDark, _font, 26, () => ShowHireResults(isSenior, _meta.PerformHire(isSenior)), 16);
            UIThemeFactory.AddLayout(skip.gameObject, minH: 72, flexH: 0);
        }

        private void ShowHireResults(bool isSenior, List<string> pulled)
        {
            if (_hireOverlay != null) UnityEngine.Object.Destroy(_hireOverlay);
            _hireOverlay = UIThemeFactory.CreateCard(_parent, "HireResult", new Color(0.45f, 0.25f, 0.14f), 0, false, false);
            UIThemeFactory.Stretch(_hireOverlay.GetComponent<RectTransform>());
            UIThemeFactory.ConfigureVertical(_hireOverlay, new RectOffset(40, 40, 160, 140), 26, false);
            UIThemeFactory.CreateText(_hireOverlay.transform, isSenior ? "Senior Hire" : "Free Hire", _font, 48, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            UIThemeFactory.CreateText(_hireOverlay.transform, "You got following", _font, 34, FontStyle.Bold, UIThemeFactory.Cream, TextAnchor.MiddleCenter);
            foreach (var name in pulled)
            {
                var c = UIThemeFactory.CreateFramedPanel(_hireOverlay.transform, "Pulled", UIThemeFactory.MintGreen, UIThemeFactory.Gold, 20, 5f);
                UIThemeFactory.AddLayout(c, minH: 180, flexH: 0);
                UIThemeFactory.Stretch(UIThemeFactory.CreateText(c.transform, "★ " + name + " (x1) ★\n+10% Thu nhập toàn thành phố", _font, 26, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter).rectTransform);
            }
            var ok = UIThemeFactory.CreateStyledButton(_hireOverlay.transform, "Confirm", UIThemeFactory.MintGreen, _font, 32, () => { UnityEngine.Object.Destroy(_hireOverlay); _hireOverlay = null; _onRefreshAll?.Invoke(); }, 22);
            UIThemeFactory.AddLayout(ok.gameObject, minH: 96, flexH: 0);
            _fx.SpawnBurst(Vector2.zero, UIThemeFactory.Gold, UIThemeFactory.MintGreen, 28);
        }

        // --- 7. SHOP MODAL (Đợt 2) ---
        public void OpenShop(int tab = -1)
        {
            if (tab >= 0) _shopTab = tab;
            CloseAll();
            _activeModal = CreateOverlay(0.60f, CloseAll);
            var box = UIThemeFactory.CreateFramedPanel(_activeModal.transform, "ShopBox", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(box, 0.04f, 0.12f, 0.96f, 0.85f);
            UIThemeFactory.ConfigureVertical(box, new RectOffset(16, 16, 14, 16), 14, false);
            UIThemeFactory.CreatePinkRibbon(box.transform, "SHOP", _font, 32, null, null, CloseAll);

            var tabs = new GameObject("Tabs", typeof(RectTransform)); tabs.transform.SetParent(box.transform, false);
            UIThemeFactory.AddLayout(tabs, minH: 56, flexH: 0); UIThemeFactory.ConfigureHorizontal(tabs, new RectOffset(0, 0, 0, 0), 8, true, true);
            string[] tNames = { "Offers", "Managers", "Boosts", "Gems" };
            for (int i = 0; i < 4; i++)
            {
                int ci = i;
                UIThemeFactory.CreateStyledButton(tabs.transform, tNames[i], _shopTab == i ? UIThemeFactory.MintGreen : UIThemeFactory.CreamDark, _font, 20, () => OpenShop(ci), 14, _shopTab == i ? Color.white : UIThemeFactory.BrownDark);
            }

            // Hàng MANAGER
            UIThemeFactory.CreateText(box.transform, "MANAGER", _font, 24, FontStyle.Bold, UIThemeFactory.MintDark, TextAnchor.MiddleCenter);
            var mgrRow = new GameObject("MgrRow", typeof(RectTransform)); mgrRow.transform.SetParent(box.transform, false);
            UIThemeFactory.AddLayout(mgrRow, minH: 230, flexH: 0); UIThemeFactory.ConfigureHorizontal(mgrRow, new RectOffset(0, 0, 0, 0), 10, true, true);
            UIThemeFactory.CreateStyledButton(mgrRow.transform, "Free Hire\n(Vé: " + _meta.Data.freeHireTickets + ")\nMỞ NGAY", UIThemeFactory.SkyBlue, _font, 21, () =>
            {
                if (_meta.Data.freeHireTickets > 0) { _meta.Data.freeHireTickets--; _meta.Save(); OpenHireReveal(false); }
                else { _game.WatchRewardedAdForCash("Free Hire QC"); OpenHireReveal(false); }
            }, 18);
            UIThemeFactory.CreateStyledButton(mgrRow.transform, "Senior Hire\n(Vé: " + _meta.Data.seniorHireTickets + ")\nMỞ X2", UIThemeFactory.RibbonPink, _font, 21, () =>
            {
                if (_meta.Data.seniorHireTickets > 0) { _meta.Data.seniorHireTickets--; _meta.Save(); OpenHireReveal(true); }
                else EventBus.RaiseNotification("Nhận thêm Vé Senior qua Điểm danh 10 ngày!");
            }, 18);
            UIThemeFactory.CreateStyledButton(mgrRow.transform, "Expert Hire\n💎 50\nTUYỂN VIP", UIThemeFactory.Gold, _font, 21, () =>
            {
                if (_meta.Data.gems >= 50) { _meta.Data.gems -= 50; _meta.Save(); OpenHireReveal(true); }
                else EventBus.RaiseNotification("Cần 50 Kim cương (xem QC X2 hoặc điểm danh)!");
            }, 18, UIThemeFactory.BrownDark);

            // Hàng TIME / BULBS & QUẢNG CÁO THƯỞNG
            UIThemeFactory.CreateText(box.transform, "Ý TƯỞNG & GÓI XEM QUẢNG CÁO", _font, 23, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
            var botRow = new GameObject("BotRow", typeof(RectTransform)); botRow.transform.SetParent(box.transform, false);
            UIThemeFactory.AddLayout(botRow, minH: 170, flexH: 0); UIThemeFactory.ConfigureHorizontal(botRow, new RectOffset(0, 0, 0, 0), 10, true, true);
            UIThemeFactory.CreateStyledButton(botRow.transform, "+15 Bulbs\n▶ Xem QC", UIThemeFactory.MintGreen, _font, 22, () => { _meta.Data.ideas += 15; _meta.Save(); EventBus.RaiseNotification("+15 Bóng đèn ý tưởng!"); _onRefreshAll?.Invoke(); }, 18);
            UIThemeFactory.CreateStyledButton(botRow.transform, "+20 Gems\n▶ Xem QC", UIThemeFactory.RibbonPink, _font, 22, () => { _meta.Data.gems += 20; _meta.Save(); EventBus.RaiseNotification("+20 Kim cương!"); _onRefreshAll?.Invoke(); }, 18);
        }

        // --- 8. DAILY LOGIN 10 NGÀY (Đợt 2) ---
        public void OpenDailyLogin()
        {
            CloseAll();
            _activeModal = CreateOverlay(0.60f, CloseAll);
            var box = UIThemeFactory.CreateFramedPanel(_activeModal.transform, "DailyBox", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(box, 0.04f, 0.16f, 0.96f, 0.82f);
            UIThemeFactory.ConfigureVertical(box, new RectOffset(16, 16, 14, 18), 12, false);
            UIThemeFactory.CreatePinkRibbon(box.transform, "DAILY LOGIN", _font, 32, null, null, CloseAll);

            string[] rewards = { "Vé x1", "Vé x2", "Vé x3", "💎x50", "VIP x1", "VIP x2", "VIP x3", "💎x100", "VIP x4", "VIP x5" };
            for (int row = 0; row < 2; row++)
            {
                var rObj = new GameObject("DR", typeof(RectTransform)); rObj.transform.SetParent(box.transform, false);
                UIThemeFactory.AddLayout(rObj, minH: 165, flexH: 0); UIThemeFactory.ConfigureHorizontal(rObj, new RectOffset(0, 0, 0, 0), 8, true, true);
                for (int col = 0; col < 5; col++)
                {
                    int day = row * 5 + col + 1;
                    bool current = day == _meta.Data.dailyStreak;
                    var cell = UIThemeFactory.CreateFramedPanel(rObj.transform, "D" + day, current ? UIThemeFactory.Gold : UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 14, 3f);
                    UIThemeFactory.Stretch(UIThemeFactory.CreateText(cell.transform, "Day " + day + "\n\n" + rewards[day - 1], _font, 18, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter).rectTransform);
                }
            }

            var note = UIThemeFactory.CreateFramedPanel(box.transform, "Note", UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 14, 2f);
            UIThemeFactory.AddLayout(note, minH: 120, flexH: 0);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(note.transform, "• Đăng nhập mỗi ngày để nhận quà lớn hơn!\n• Sau Ngày 10 chuỗi quà sẽ lặp lại từ Ngày 1.", _font, 20, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleLeft).rectTransform, 14f);

            var claim = UIThemeFactory.CreateStyledButton(box.transform, _meta.Data.dailyClaimedToday ? "ĐÃ NHẬN HÔM NAY" : "Claim", _meta.Data.dailyClaimedToday ? UIThemeFactory.GrayBtn : UIThemeFactory.MintGreen, _font, 30, () =>
            {
                if (_meta.ClaimDailyLogin()) { _fx.SpawnBurst(Vector2.zero, UIThemeFactory.Gold, UIThemeFactory.MintGreen, 24); CloseAll(); _onRefreshAll?.Invoke(); }
            }, 20);
            UIThemeFactory.AddLayout(claim.gameObject, minH: 92, flexH: 0);
        }

        // --- 9. X2 CASH, SPEED X3, SPONSOR +10K, VIP CELEBRITY & SETTINGS ---
        public void OpenX2Cash()
        {
            CloseAll();
            _activeModal = CreateOverlay(0.60f, CloseAll);
            var box = UIThemeFactory.CreateFramedPanel(_activeModal.transform, "X2Box", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(box, 0.06f, 0.28f, 0.94f, 0.72f);
            UIThemeFactory.ConfigureVertical(box, new RectOffset(22, 22, 16, 22), 18, false);
            UIThemeFactory.CreatePinkRibbon(box.transform, "X2 CASH", _font, 32, null, null, CloseAll);
            UIThemeFactory.CreateText(box.transform, "Nhân đôi toàn bộ doanh thu từ khách hàng:", _font, 24, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);

            var timerBar = UIThemeFactory.CreateCard(box.transform, "TimerBar", UIThemeFactory.BrownDark, 14, false, false);
            UIThemeFactory.AddLayout(timerBar, minH: 64, flexH: 0);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(timerBar.transform, CityMetaState.FormatTimer(_meta.X2CashSeconds) + "   (X2)", _font, 32, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter).rectTransform);

            var btn = UIThemeFactory.CreateStyledButton(box.transform, "+ 30 minutes   ▶", UIThemeFactory.MintGreen, _font, 28, () => { _meta.ActivateX2CashAd(); _fx.SpawnBurst(Vector2.zero, UIThemeFactory.MintGreen, UIThemeFactory.Gold, 22); OpenX2Cash(); _onRefreshAll?.Invoke(); }, 20);
            UIThemeFactory.AddLayout(btn.gameObject, minH: 96, flexH: 0);

            string circles = "";
            for (int i = 0; i < 3; i++) circles += (i < _meta.Data.adsForGemCount ? "●  " : "○  ");
            UIThemeFactory.CreateText(box.transform, "Watch 3 ads to get 💎 x15\n" + circles, _font, 24, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
        }

        public void OpenSpeedBoost()
        {
            CloseAll();
            _activeModal = CreateOverlay(0.60f, CloseAll);
            var box = UIThemeFactory.CreateFramedPanel(_activeModal.transform, "SpeedBox", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(box, 0.08f, 0.30f, 0.92f, 0.68f);
            UIThemeFactory.ConfigureVertical(box, new RectOffset(24, 24, 16, 24), 18, false);
            UIThemeFactory.CreatePinkRibbon(box.transform, "SPEED BOOST", _font, 30, null, null, CloseAll);
            UIThemeFactory.CreateText(box.transform, "Tăng tốc độ phục vụ & doanh thu thêm 200%", _font, 26, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
            var mid = UIThemeFactory.CreateFramedPanel(box.transform, "Mid", UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 18, 3f);
            UIThemeFactory.AddLayout(mid, minH: 130, flexH: 0);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(mid.transform, "⚡ x 3\n10 minutes  (" + CityMetaState.FormatTimer(_meta.SpeedX3Seconds) + ")", _font, 32, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter).rectTransform);
            var btn = UIThemeFactory.CreateStyledButton(box.transform, "BOOST   ▶", UIThemeFactory.MintGreen, _font, 28, () => { _meta.ActivateSpeedX3Ad(); CloseAll(); _onRefreshAll?.Invoke(); }, 20);
            UIThemeFactory.AddLayout(btn.gameObject, minH: 92, flexH: 0);
        }

        public void OpenSponsorPopup()
        {
            CloseAll();
            _activeModal = CreateOverlay(0.60f, CloseAll);
            double reward = Math.Max(10000, _game.GetCurrentRewardedAdAmount() * 2);
            var box = UIThemeFactory.CreateFramedPanel(_activeModal.transform, "SponsorBox", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(box, 0.06f, 0.30f, 0.94f, 0.66f);
            UIThemeFactory.ConfigureVertical(box, new RectOffset(26, 26, 26, 26), 18, false);
            UIThemeFactory.CreateText(box.transform, "Boss! Một công ty quảng cáo lớn muốn tài trợ cho thành phố của bạn. Xem video để nhận quỹ ngay!", _font, 25, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
            var rew = UIThemeFactory.CreateFramedPanel(box.transform, "Rew", Color.white, UIThemeFactory.CaramelBorder, 18, 3f);
            UIThemeFactory.AddLayout(rew, minH: 88, flexH: 0);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(rew.transform, "+$" + BigNumberFormatter.Format(reward), _font, 42, FontStyle.Bold, UIThemeFactory.MintDark, TextAnchor.MiddleCenter).rectTransform);

            var row = new GameObject("Btns", typeof(RectTransform)); row.transform.SetParent(box.transform, false);
            UIThemeFactory.AddLayout(row, minH: 92, flexH: 0); UIThemeFactory.ConfigureHorizontal(row, new RectOffset(0, 0, 0, 0), 18, true, true);
            UIThemeFactory.CreateStyledButton(row.transform, "NO", UIThemeFactory.Coral, _font, 28, CloseAll, 20);
            UIThemeFactory.CreateStyledButton(row.transform, "Ok   ▶", UIThemeFactory.MintGreen, _font, 28, () =>
            {
                _game.SaveData.totalCash += reward; _game.SaveNow();
                EventBus.RaiseCashChanged(_game.SaveData.totalCash);
                EventBus.RaiseNotification("Nhận tài trợ +$" + BigNumberFormatter.Format(reward) + "!");
                _fx.SpawnBurst(Vector2.zero, UIThemeFactory.MintGreen, UIThemeFactory.Gold, 28);
                CloseAll(); _onRefreshAll?.Invoke();
            }, 20);
        }

        private void BuildCelebrityPopup()
        {
            _vipOverlay = CreateOverlay(0.68f, () => _vipOverlay.SetActive(false));
            _vipOverlay.name = "CelebrityPopup";
            var card = UIThemeFactory.CreateFramedPanel(_vipOverlay.transform, "VipCard", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 26, 5f);
            UIThemeFactory.SetAnchor(card, 0.06f, 0.25f, 0.94f, 0.72f);
            UIThemeFactory.ConfigureVertical(card, new RectOffset(20, 20, 14, 22), 18, false);
            UIThemeFactory.CreatePinkRibbon(card.transform, "★ SVIP GHÉ THĂM ★", _font, 30, null, null, () => _vipOverlay.SetActive(false));

            var bodyRow = new GameObject("BodyRow", typeof(RectTransform)); bodyRow.transform.SetParent(card.transform, false);
            UIThemeFactory.AddLayout(bodyRow, flexH: 1); UIThemeFactory.ConfigureHorizontal(bodyRow, new RectOffset(10, 10, 8, 8), 18, false, true);
            var avatar = UIThemeFactory.CreateFramedPanel(bodyRow.transform, "VipAvatar", UIThemeFactory.CreamWarm, UIThemeFactory.Gold, 20, 4f);
            UIThemeFactory.AddLayout(avatar, minW: 165, minH: 165);
            UIThemeFactory.Stretch(UIThemeFactory.CreateText(avatar.transform, "★\nSVIP", _font, 36, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter).rectTransform);

            _vipRoleText = UIThemeFactory.CreateText(bodyRow.transform, "", _font, 24, FontStyle.Bold, UIThemeFactory.BrownDark);
            UIThemeFactory.AddLayout(_vipRoleText.gameObject, flexW: 1);

            var pill = UIThemeFactory.CreateFramedPanel(card.transform, "RewPill", Color.white, UIThemeFactory.MintDark, 18, 3f);
            UIThemeFactory.AddLayout(pill, minH: 82, flexH: 0);
            _vipRewardText = UIThemeFactory.CreateText(pill.transform, "$ +1,000", _font, 38, FontStyle.Bold, UIThemeFactory.MintDark, TextAnchor.MiddleCenter);
            UIThemeFactory.Stretch(_vipRewardText.rectTransform);

            var btnRow = new GameObject("VipBtns", typeof(RectTransform)); btnRow.transform.SetParent(card.transform, false);
            UIThemeFactory.AddLayout(btnRow, minH: 90, flexH: 0); UIThemeFactory.ConfigureHorizontal(btnRow, new RectOffset(0, 0, 0, 0), 18, true, true);
            UIThemeFactory.CreateStyledButton(btnRow.transform, "Từ chối", UIThemeFactory.Coral, _font, 26, () => { _vipOverlay.SetActive(false); _stage.DismissCelebrity(false); _onRefreshAll?.Invoke(); }, 20);
            _vipWatchBtn = UIThemeFactory.CreateStyledButton(btnRow.transform, "▶ Xem Video", UIThemeFactory.MintGreen, _font, 26, null, 20);
            _vipOverlay.SetActive(false);
        }

        public void OpenCelebrityPopup()
        {
            if (!_stage.HasActiveCelebrity) { _stage.SpawnCelebrity(); _stage.FocusOnVip(); return; }
            _stage.FocusOnVip();
            double reward = _game.GetCurrentRewardedAdAmount();
            _vipRoleText.text = "Người nổi tiếng muốn ăn uống & nghỉ dưỡng VIP!\nXem 1 video ngắn để đón khách nhận thưởng lớn!";
            _vipRewardText.text = "$ +" + BigNumberFormatter.Format(reward);
            _vipWatchBtn.onClick.RemoveAllListeners();
            _vipWatchBtn.onClick.AddListener(() =>
            {
                _vipOverlay.SetActive(false);
                _game.WatchRewardedAdForCash("Đón SVIP 5 phút");
                _stage.DismissCelebrity(true);
                _fx.SpawnBurst(Vector2.zero, UIThemeFactory.Gold, UIThemeFactory.MintGreen, 26);
                _onRefreshAll?.Invoke();
            });
            _vipOverlay.SetActive(true);
        }

        public void OpenSettings()
        {
            CloseAll();
            _activeModal = CreateOverlay(0.60f, CloseAll);
            var box = UIThemeFactory.CreateFramedPanel(_activeModal.transform, "SettingsBox", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(box, 0.08f, 0.28f, 0.92f, 0.72f);
            UIThemeFactory.ConfigureVertical(box, new RectOffset(24, 24, 16, 24), 18, false);
            UIThemeFactory.CreatePinkRibbon(box.transform, "SETTINGS", _font, 32, null, null, CloseAll);
            UIThemeFactory.CreateText(box.transform, "Trạng thái Google: " + (_game.SaveData.isGoogleLinked ? "Đã đồng bộ ✓" : "Chơi Khách (Guest)"), _font, 24, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
            UIThemeFactory.AddLayout(UIThemeFactory.CreateStyledButton(box.transform, "ĐĂNG NHẬP / ĐỒNG BỘ GOOGLE", UIThemeFactory.SkyBlue, _font, 24, () => TriggerGoogleLogin(CloseAll), 18).gameObject, minH: 84, flexH: 0);
            UIThemeFactory.AddLayout(UIThemeFactory.CreateStyledButton(box.transform, "GỌI NGƯỜI NỔI TIẾNG (TEST VIP)", UIThemeFactory.Gold, _font, 23, () => { CloseAll(); OpenCelebrityPopup(); }, 18, UIThemeFactory.BrownDark).gameObject, minH: 84, flexH: 0);
            UIThemeFactory.AddLayout(UIThemeFactory.CreateStyledButton(box.transform, "XÓA SAVE CHƠI LẠI TỪ ĐẦU", UIThemeFactory.Coral, _font, 22, () => { _meta.ResetAll(); _game.SaveData.currentCityId = 1; _game.SaveData.totalCash = 250; _game.SaveData.moduleStates.Clear(); _game.ApplyExternalSaveData(_game.SaveData); CloseAll(); _onRefreshAll?.Invoke(); EventBus.RaiseNotification("Đã đặt lại Thành phố 1 từ đầu!"); }, 18).gameObject, minH: 80, flexH: 0);
        }

        public void ShowOutOfCash(double cost, double reward)
        {
            CloseAll();
            _activeModal = CreateOverlay(0.65f, CloseAll);
            var box = UIThemeFactory.CreateFramedPanel(_activeModal.transform, "OutCash", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
            UIThemeFactory.SetAnchor(box, 0.08f, 0.32f, 0.92f, 0.66f);
            UIThemeFactory.ConfigureVertical(box, new RectOffset(24, 24, 16, 24), 18, false);
            UIThemeFactory.CreatePinkRibbon(box.transform, "KHÔNG ĐỦ TIỀN!", _font, 30, null, null, CloseAll);
            UIThemeFactory.CreateText(box.transform, "Cần $" + BigNumberFormatter.Format(cost) + ".\nXem video QC để nhận ngay +$" + BigNumberFormatter.Format(reward) + "?", _font, 25, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
            var row = new GameObject("R", typeof(RectTransform)); row.transform.SetParent(box.transform, false);
            UIThemeFactory.AddLayout(row, minH: 86, flexH: 0); UIThemeFactory.ConfigureHorizontal(row, new RectOffset(0, 0, 0, 0), 16, true, true);
            UIThemeFactory.CreateStyledButton(row.transform, "Để sau", UIThemeFactory.Coral, _font, 24, CloseAll, 18);
            UIThemeFactory.CreateStyledButton(row.transform, "▶ Xem QC", UIThemeFactory.MintGreen, _font, 24, () => { CloseAll(); _game.WatchRewardedAdForCash("Hết tiền", cost); _onRefreshAll?.Invoke(); }, 18);
        }

        public void TriggerGoogleLogin(Action onDone)
        {
            if (_game.SaveData.isGoogleLinked) { EventBus.RaiseNotification("Tài khoản đã đồng bộ Google!"); onDone?.Invoke(); return; }
            _auth.LoginWithGoogle(_game.SaveData,
                synced => { _game.ApplyExternalSaveData(synced); EventBus.RaiseNotification("Đăng nhập Google thành công!"); onDone?.Invoke(); _onRefreshAll?.Invoke(); },
                (localData, cloudData) =>
                {
                    CloseAll();
                    _activeModal = CreateOverlay(0.70f, CloseAll);
                    var box = UIThemeFactory.CreateFramedPanel(_activeModal.transform, "Conflict", UIThemeFactory.Cream, UIThemeFactory.CaramelBorder, 24, 5f);
                    UIThemeFactory.SetAnchor(box, 0.06f, 0.30f, 0.94f, 0.68f);
                    UIThemeFactory.ConfigureVertical(box, new RectOffset(22, 22, 16, 22), 18, false);
                    UIThemeFactory.CreatePinkRibbon(box.transform, "ĐỒNG BỘ CLOUD", _font, 30, null, null, CloseAll);
                    UIThemeFactory.CreateText(box.transform, "Máy: TP " + localData.currentCityId + " ($" + BigNumberFormatter.Format(localData.totalCash) + ")\nCloud: TP " + cloudData.currentCityId + " ($" + BigNumberFormatter.Format(cloudData.totalCash) + ")", _font, 25, FontStyle.Bold, UIThemeFactory.BrownDark, TextAnchor.MiddleCenter);
                    var r = new GameObject("R", typeof(RectTransform)); r.transform.SetParent(box.transform, false);
                    UIThemeFactory.AddLayout(r, minH: 86, flexH: 0); UIThemeFactory.ConfigureHorizontal(r, new RectOffset(0, 0, 0, 0), 14, true, true);
                    UIThemeFactory.CreateStyledButton(r.transform, "Dùng bản Máy", UIThemeFactory.SkyBlue, _font, 23, () => _auth.ResolveConflict(localData, d => { _game.ApplyExternalSaveData(d); CloseAll(); onDone?.Invoke(); _onRefreshAll?.Invoke(); }), 18);
                    UIThemeFactory.CreateStyledButton(r.transform, "Dùng bản Cloud", UIThemeFactory.MintGreen, _font, 23, () => _auth.ResolveConflict(cloudData, d => { _game.ApplyExternalSaveData(d); CloseAll(); onDone?.Invoke(); _onRefreshAll?.Invoke(); }), 18);
                });
        }

        private GameObject CreateOverlay(float alpha, Action onBgClick)
        {
            var ov = new GameObject("Overlay", typeof(RectTransform), typeof(Image), typeof(Button));
            ov.transform.SetParent(_parent, false);
            UIThemeFactory.Stretch(ov.GetComponent<RectTransform>());
            ov.GetComponent<Image>().color = new Color(0.14f, 0.09f, 0.05f, alpha);
            if (onBgClick != null) ov.GetComponent<Button>().onClick.AddListener(() => onBgClick());
            return ov;
        }
    }
}
