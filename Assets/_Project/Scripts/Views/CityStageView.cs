using System;
using System.Collections.Generic;
using IdleCityTycoon.Core;
using IdleCityTycoon.Modules;
using UnityEngine;
using UnityEngine.UI;

namespace IdleCityTycoon.Views
{
    public class CityStageView
    {
        private class MovingAgent { public RectTransform Rt; public float MinX, MaxX, BaseY, Speed, Phase; public int Dir; }
        private class StreetVehicle { public RectTransform Rt; public float Speed; public int Dir; }
        private class FloatingIncome { public RectTransform Rt; public Text Txt; public float Life; }
        private struct ZonePlacement { public string Id; public Vector2 Pos, Size; public Color Floor, Wall, Accent; }

        private readonly GameStateManager _game;
        private readonly CityMetaState _meta;
        private readonly Font _font;
        private readonly Action<string> _onZoneClicked;
        private readonly Action _onCelebrityClicked;

        private readonly GameObject _viewportObj;
        private readonly RectTransform _mapContent, _envLayer, _zoneLayer, _agentLayer, _vipLayer, _fxLayer, _cutsceneLayer;

        private readonly List<MovingAgent> _agents = new List<MovingAgent>();
        private readonly List<StreetVehicle> _vehicles = new List<StreetVehicle>();
        private readonly List<FloatingIncome> _fxList = new List<FloatingIncome>();
        private readonly Dictionary<string, Vector2> _zonePositions = new Dictionary<string, Vector2>();

        private Text _expandingBubbleText;
        private float _incomeFxTimer, _vipPulseTimer, _cutsceneTimer;
        private bool _isPlayingCutscene;
        private RectTransform _vipAuraRt, _cutsceneCar;
        private Vector2 _vipPos = new Vector2(-40f, -50f);

        public bool HasActiveCelebrity { get; private set; }

        public CityStageView(GameStateManager game, CityMetaState meta, Transform parent, Font font, Action<string> onZoneClicked, Action onCelebrityClicked)
        {
            _game = game; _meta = meta; _font = font;
            _onZoneClicked = onZoneClicked; _onCelebrityClicked = onCelebrityClicked;

            _viewportObj = CreateRect(parent, "DraggableMapViewport", new Color(0.54f, 0.78f, 0.36f));
            _viewportObj.AddComponent<RectMask2D>();
            var vpRt = _viewportObj.GetComponent<RectTransform>();
            UIThemeFactory.Stretch(vpRt);

            var contentObj = CreateRect(vpRt, "MapWorldContent", new Color(0.56f, 0.80f, 0.38f));
            _mapContent = contentObj.GetComponent<RectTransform>();
            _mapContent.anchorMin = new Vector2(0.5f, 0.5f); _mapContent.anchorMax = new Vector2(0.5f, 0.5f);
            _mapContent.pivot = new Vector2(0.5f, 0.5f);
            _mapContent.sizeDelta = new Vector2(2800f, 2800f);
            _mapContent.anchoredPosition = new Vector2(40f, 60f);

            var sr = _viewportObj.AddComponent<ScrollRect>();
            sr.viewport = vpRt; sr.content = _mapContent;
            sr.horizontal = true; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.inertia = true; sr.decelerationRate = 0.135f;

            _envLayer = CreateFullLayer(_mapContent, "EnvLayer");
            _zoneLayer = CreateFullLayer(_mapContent, "ZoneLayer");
            _agentLayer = CreateFullLayer(_mapContent, "AgentLayer");
            _vipLayer = CreateFullLayer(_mapContent, "VipLayer");
            _fxLayer = CreateFullLayer(_mapContent, "FxLayer");

            _cutsceneLayer = CreateFullLayer(vpRt, "CutsceneLayer");
            _cutsceneLayer.gameObject.AddComponent<Image>().color = new Color(0.24f, 0.16f, 0.10f, 0.94f);
            _cutsceneLayer.gameObject.SetActive(false);

            BuildCozyTownEnvironment();
            EventBus.OnCityCompleted += PlayCarTransitionCutscene;
        }

        public void SetVisible(bool visible) { if (_viewportObj != null) _viewportObj.SetActive(visible); }
        public void FocusOnCenter() => _mapContent.anchoredPosition = new Vector2(40f, 60f);
        public void FocusOnVip() => _mapContent.anchoredPosition = -_vipPos;
        public void FocusOnZone(string zoneId) { if (_zonePositions.TryGetValue(zoneId, out var pos)) _mapContent.anchoredPosition = new Vector2(-pos.x, -pos.y + 150f); }
        public void SpawnCelebrity() { HasActiveCelebrity = true; _vipPos = new Vector2(-40f, -50f); RenderCelebrityVisual(); }
        public void DismissCelebrity(bool accepted) { HasActiveCelebrity = false; UIThemeFactory.ClearChildren(_vipLayer); _vipAuraRt = null; if (accepted) SpawnFloatingCash(_vipPos, "★ VIP ĐÃ CHECK-IN! ★"); }

        private void BuildCozyTownEnvironment()
        {
            // Đường phố 2 làn + vạch kẻ phân làn
            CreateBox(_envLayer, "", 0, -960, 2800, 270, new Color(0.72f, 0.64f, 0.52f), 14, 4);
            CreateBox(_envLayer, "", 0, 1030, 2800, 220, new Color(0.72f, 0.64f, 0.52f), 14, 4);
            CreateBox(_envLayer, "", -1060, 0, 220, 2800, new Color(0.72f, 0.64f, 0.52f), 14, 4);
            CreateBox(_envLayer, "", 1080, 0, 220, 2800, new Color(0.72f, 0.64f, 0.52f), 14, 4);
            for (int i = -6; i <= 6; i++)
            {
                CreateBox(_envLayer, "", i * 210f, -960, 95, 10, new Color(0.98f, 0.96f, 0.90f, 0.7f), 10, 4);
                CreateBox(_envLayer, "", i * 210f, 1030, 95, 10, new Color(0.98f, 0.96f, 0.90f, 0.7f), 10, 4);
            }

            // Vỉa hè & khu phức hợp trung tâm
            CreateBox(_envLayer, "", 40, -10, 1840, 1680, new Color(0.95f, 0.90f, 0.84f), 14, 30);
            CreateBox(_envLayer, "", 40, 20, 1740, 1520, UIThemeFactory.RibbonPink, 14, 28);
            CreateBox(_envLayer, "", 40, 20, 1690, 1470, new Color(0.96f, 0.78f, 0.58f), 14, 24);

            // Khu nhà phố dùng Kenney Building Kit
            BuildBuildingProp(-680, 1220, "bld_villa", new Color(0.45f, 0.64f, 0.74f), "Villa Bắc");
            BuildBuildingProp(-240, 1220, "bld_townhouse", new Color(0.52f, 0.72f, 0.62f), "Nhà Vườn");
            BuildBuildingProp(220, 1220, "bld_villa", new Color(0.86f, 0.76f, 0.64f), "Nhà Phố");
            BuildBuildingProp(-1250, 400, "bld_townhouse", new Color(0.46f, 0.62f, 0.76f), "Hometown");
            BuildBuildingProp(1250, 140, "bld_store", new Color(0.82f, 0.42f, 0.28f), "GENERAL STORE");
            BuildBuildingProp(1250, -140, "bld_diner", new Color(0.86f, 0.28f, 0.32f), "CITY DINER");
            BuildBuildingProp(-1250, -240, "bld_post", new Color(0.32f, 0.48f, 0.72f), "POST OFFICE");
            CreateBox(_envLayer, "MAPLEWOOD\nWATER TOWER", 1250, 560, 210, 210, new Color(0.84f, 0.28f, 0.28f), 18, 95);

            Vector2[] trees = { new Vector2(-860, 890), new Vector2(-500, 910), new Vector2(720, 900), new Vector2(960, 740), new Vector2(-940, -680), new Vector2(980, -640), new Vector2(1240, -480), new Vector2(-1240, -640) };
            for (int i = 0; i < trees.Length; i++)
                CreateBox(_envLayer, "", trees[i].x, trees[i].y, 92, 92, i % 3 == 0 ? new Color(0.92f, 0.56f, 0.24f) : new Color(0.36f, 0.68f, 0.28f), 12, 42);

            // Bãi đỗ xe hiển thị các mẫu xe từ Kenney Car Kit
            string[] parkedKeys = { "car_taxi", "car_hatchback", "car_suv", "car_sedan" };
            Color[] parkedCols = { UIThemeFactory.Gold, UIThemeFactory.SkyBlue, UIThemeFactory.MintGreen, UIThemeFactory.RibbonPink };
            for (int i = 0; i < 4; i++)
            {
                float px = -260f + i * 180f;
                CreateBox(_envLayer, "", px, -795, 155, 108, new Color(0.98f, 0.96f, 0.92f, 0.65f), 12, 10);
                SpawnCarVisual(_envLayer, parkedKeys[i], px, -795, 150, 105, parkedCols[i], 1, false);
            }

            // Xe giao hàng đậu cạnh góc nhập hàng phía trên
            SpawnCarVisual(_envLayer, "car_truck", -760, 690, 175, 120, UIThemeFactory.RibbonPink, 1, false);

            // 6 chiếc xe Kenney Car Kit chạy 2 chiều trên đường phố phía dưới & phía trên
            AddStreetVehicle("car_taxi", -900, -910, 165, 115, UIThemeFactory.Gold, 195f, 1);
            AddStreetVehicle("car_sedan", 100, -910, 165, 115, UIThemeFactory.SkyBlue, 175f, 1);
            AddStreetVehicle("car_van", 850, -1010, 175, 120, UIThemeFactory.MintGreen, 160f, -1);
            AddStreetVehicle("car_suv", -250, -1010, 170, 118, UIThemeFactory.Coral, 185f, -1);
            AddStreetVehicle("car_hatchback", -550, 995, 160, 112, UIThemeFactory.RibbonPink, 170f, 1);
            AddStreetVehicle("car_sport", 500, 1065, 170, 115, UIThemeFactory.Gold, 225f, -1);
        }

        private void BuildBuildingProp(float x, float y, string spriteKey, Color fallbackCol, string label)
        {
            var sp = Resources.Load<Sprite>("Sprites/" + spriteKey);
            if (sp != null)
            {
                var plot = CreateBox(_envLayer, "", x, y, 310, 230, new Color(0.96f, 0.96f, 0.94f, 0.7f), 12, 18);
                var imgObj = new GameObject("BldImg", typeof(RectTransform), typeof(Image));
                imgObj.transform.SetParent(plot, false);
                var im = imgObj.GetComponent<Image>(); im.sprite = sp; im.preserveAspect = true; im.raycastTarget = false;
                UIThemeFactory.Stretch(imgObj.GetComponent<RectTransform>(), 6f);
                CreateBox(plot, label, 0, -92, 220, 42, UIThemeFactory.BrownDark, 16, 12, UIThemeFactory.Cream);
                return;
            }
            CreateBox(_envLayer, "", x, y, 340, 210, new Color(0.96f, 0.96f, 0.96f), 12, 16);
            CreateBox(_envLayer, "", x, y - 14, 250, 115, fallbackCol, 12, 14);
            CreateBox(_envLayer, label, x, y + 36, 270, 72, UIThemeFactory.BrownMid, 18, 16);
        }

        private void AddStreetVehicle(string spriteKey, float x, float y, float w, float h, Color fallbackCol, float speed, int dir)
        {
            var rt = SpawnCarVisual(_envLayer, spriteKey, x, y, w, h, fallbackCol, dir, true);
            _vehicles.Add(new StreetVehicle { Rt = rt, Speed = speed, Dir = dir });
        }

        private RectTransform SpawnCarVisual(Transform parent, string spriteKey, float x, float y, float w, float h, Color fallbackCol, int dir, bool withHeadlight)
        {
            var sp = Resources.Load<Sprite>("Sprites/" + spriteKey);
            RectTransform carRt;
            if (sp != null)
            {
                var go = new GameObject("Car_" + spriteKey, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                carRt = go.GetComponent<RectTransform>();
                carRt.anchorMin = new Vector2(0.5f, 0.5f); carRt.anchorMax = new Vector2(0.5f, 0.5f);
                carRt.anchoredPosition = new Vector2(x, y); carRt.sizeDelta = new Vector2(w, h);
                var im = go.GetComponent<Image>(); im.sprite = sp; im.preserveAspect = true; im.raycastTarget = false;
                carRt.localScale = new Vector3(dir >= 0 ? 1f : -1f, 1f, 1f);
            }
            else
            {
                carRt = CreateBox(parent, "", x, y, w * 0.8f, h * 0.52f, fallbackCol, 12, 18);
                carRt.localScale = new Vector3(dir >= 0 ? 1f : -1f, 1f, 1f);
            }
            if (withHeadlight) CreateBox(carRt, "", w * 0.52f, -4f, 52, 34, new Color(1f, 0.94f, 0.42f, 0.52f), 10, 14);
            return carRt;
        }

        public void RenderMap()
        {
            UIThemeFactory.ClearChildren(_zoneLayer);
            UIThemeFactory.ClearChildren(_agentLayer);
            _agents.Clear();
            _zonePositions.Clear();
            _expandingBubbleText = null;

            var city = _game.GetCurrentCity();
            var slots = GetDefaultPlacements();

            for (int i = 0; i < city.modules.Count; i++)
            {
                var mod = city.modules[i];
                var slot = FindPlacement(mod.moduleId, i, slots);
                _zonePositions[mod.moduleId] = slot.Pos;
                BuildModuleZoneOnMap(mod, slot);
            }

            var carSlot = slots[slots.Length - 1];
            _zonePositions["SHOWROOM"] = carSlot.Pos;
            BuildShowroomZoneOnMap(city, carSlot);
            if (HasActiveCelebrity) RenderCelebrityVisual();
        }

        public void Tick(float dt)
        {
            if (!_viewportObj.activeSelf) return;

            if (_expandingBubbleText != null && _meta.ExpandSecondsRemaining > 0f)
                _expandingBubbleText.text = "Expanding...\n" + CityMetaState.FormatTimer(_meta.ExpandSecondsRemaining);

            foreach (var a in _agents)
            {
                if (a.Rt == null) continue;
                a.Phase += dt * 5.5f;
                var p = a.Rt.anchoredPosition; p.x += a.Dir * a.Speed * dt;
                if (p.x > a.MaxX) { p.x = a.MaxX; a.Dir = -1; } else if (p.x < a.MinX) { p.x = a.MinX; a.Dir = 1; }
                p.y = a.BaseY + Mathf.Abs(Mathf.Sin(a.Phase)) * 6f;
                a.Rt.anchoredPosition = p;
            }

            foreach (var v in _vehicles)
            {
                if (v.Rt == null) continue;
                var p = v.Rt.anchoredPosition; p.x += v.Dir * v.Speed * dt;
                if (v.Dir > 0 && p.x > 1380f) p.x = -1380f;
                else if (v.Dir < 0 && p.x < -1380f) p.x = 1380f;
                v.Rt.anchoredPosition = p;
            }

            if (_vipAuraRt != null)
            {
                _vipPulseTimer += dt * 3.5f;
                float s = 1f + Mathf.Sin(_vipPulseTimer) * 0.14f;
                _vipAuraRt.localScale = new Vector3(s, s, 1f);
            }

            double income = _meta.GetDisplayedIncomePerSec();
            if (income > 0 && !_isPlayingCutscene)
            {
                _incomeFxTimer += dt;
                if (_incomeFxTimer >= 2.1f)
                {
                    _incomeFxTimer = 0f;
                    SpawnFloatingCash(new Vector2(UnityEngine.Random.Range(-380f, 380f), UnityEngine.Random.Range(-300f, 340f)),
                        "+$" + BigNumberFormatter.Format(income * 2.1));
                }
            }

            for (int i = _fxList.Count - 1; i >= 0; i--)
            {
                var fx = _fxList[i]; fx.Life -= dt;
                fx.Rt.anchoredPosition += new Vector2(0f, 75f * dt);
                var c = fx.Txt.color; c.a = Mathf.Clamp01(fx.Life); fx.Txt.color = c;
                if (fx.Life <= 0f) { UnityEngine.Object.Destroy(fx.Rt.gameObject); _fxList.RemoveAt(i); }
            }

            if (_isPlayingCutscene && _cutsceneCar != null)
            {
                _cutsceneTimer += dt;
                float t = Mathf.Clamp01(_cutsceneTimer / 2.8f);
                _cutsceneCar.anchoredPosition = new Vector2(Mathf.Lerp(-600f, 600f, t), -20f + Mathf.Sin(_cutsceneTimer * 24f) * 3f);
                if (_cutsceneTimer >= 2.8f) { _isPlayingCutscene = false; _cutsceneLayer.gameObject.SetActive(false); }
            }
        }

        private void BuildModuleZoneOnMap(ModuleConfig mod, ZonePlacement slot)
        {
            var st = _game.SaveData.GetOrCreateModule(mod.moduleId);
            bool isExpanding = _meta.ExpandingModuleId == mod.moduleId;
            int curLvl = 0, maxLvl = 0;
            foreach (var u in mod.upgrades) { maxLvl += u.maxLevel; curLvl += _game.SaveData.GetUpgradeLevel(mod.moduleId, u.upgradeId); }

            Color frameCol = st.isUnlocked ? slot.Wall : (isExpanding ? UIThemeFactory.Gold : UIThemeFactory.CaramelBorder);
            var zoneObj = UIThemeFactory.CreateCard(_zoneLayer, "Zone_" + mod.moduleId, frameCol, 22, false, true);
            var rt = zoneObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = slot.Pos; rt.sizeDelta = slot.Size;

            string capturedId = mod.moduleId;
            zoneObj.AddComponent<MapDragSafeClick>().OnCleanClick = () => _onZoneClicked?.Invoke(capturedId);

            var artObj = CreateRect(rt, "Art", st.isUnlocked ? Color.white : new Color(0.95f, 0.90f, 0.80f, 0.92f));
            UIThemeFactory.Stretch(artObj.GetComponent<RectTransform>(), 12f);
            var img = artObj.GetComponent<Image>();
            img.sprite = ZoneSpriteHelper.GetZoneSprite(mod.moduleId, slot.Floor, slot.Wall, slot.Accent);
            img.raycastTarget = false;

            // Nếu là Office for Rent, hiển thị thêm mô hình tòa nhà Kenney Building Kit bên trong
            if (mod.moduleId.Contains("office"))
            {
                var offSp = Resources.Load<Sprite>("Sprites/bld_office_tower") ?? Resources.Load<Sprite>("Sprites/off_facade");
                if (offSp != null)
                {
                    var bObj = new GameObject("OfficeBldPreview", typeof(RectTransform), typeof(Image));
                    bObj.transform.SetParent(rt, false);
                    var bRt = bObj.GetComponent<RectTransform>();
                    bRt.anchorMin = new Vector2(0.5f, 0.5f); bRt.anchorMax = new Vector2(0.5f, 0.5f);
                    bRt.anchoredPosition = new Vector2(0f, -26f); bRt.sizeDelta = new Vector2(215f, 200f);
                    var bim = bObj.GetComponent<Image>(); bim.sprite = offSp; bim.preserveAspect = true; bim.raycastTarget = false;
                }
            }

            if (!st.isUnlocked && !isExpanding)
            {
                var plusObj = CreateRect(rt, "PlusPlot", Color.white);
                var pRt = plusObj.GetComponent<RectTransform>();
                pRt.anchorMin = new Vector2(0.5f, 0.5f); pRt.anchorMax = new Vector2(0.5f, 0.5f);
                pRt.anchoredPosition = new Vector2(0f, -24f); pRt.sizeDelta = new Vector2(106f, 106f);
                plusObj.GetComponent<Image>().sprite = UIThemeFactory.GetPlusPlotSprite();
                plusObj.GetComponent<Image>().raycastTarget = false;
            }

            if (isExpanding)
            {
                var bub = CreateBox(rt, "Expanding...\n" + CityMetaState.FormatTimer(_meta.ExpandSecondsRemaining), 0, -10, 290, 96, UIThemeFactory.Cream, 22, 20, UIThemeFactory.BrownDark);
                _expandingBubbleText = bub.GetComponentInChildren<Text>();
            }

            bool isHouse = mod.moduleId.Contains("house");
            bool isOffice = mod.moduleId.Contains("office");
            string sub = isExpanding ? "Đang thi công..." : (st.isCompleted ? "★ HOÀN THÀNH" : (st.isUnlocked ? (isHouse ? "Nội thất " + curLvl + "/" + maxLvl : (isOffice ? "Tòa nhà Lv." + curLvl + "/" + maxLvl + " • Vào thiết kế" : "Lv." + curLvl + "/" + maxLvl + " • Chạm nâng cấp")) : "Xây $" + BigNumberFormatter.Format(mod.unlockCost)));
            Color badgeCol = isHouse ? UIThemeFactory.RibbonPink : (isOffice ? UIThemeFactory.SkyBlue : (st.isCompleted ? UIThemeFactory.MintDark : (st.isUnlocked ? UIThemeFactory.RibbonPink : UIThemeFactory.BrownMid)));
            CreateBox(rt, mod.moduleName.ToUpper() + "\n" + sub, 0, slot.Size.y * 0.5f - 46f, slot.Size.x - 32f, 74, badgeCol, 18, 16);

            if (st.isUnlocked)
            {
                int count = Mathf.Clamp(1 + curLvl / 3, 1, 3);
                for (int i = 0; i < count; i++)
                {
                    float y = slot.Pos.y - 52f + i * 32f;
                    var aRt = CreateBox(_agentLayer, i == 0 ? "NV" : "Khách", slot.Pos.x - 75f + i * 70f, y, 68, 42,
                        i == 0 ? UIThemeFactory.Gold : UIThemeFactory.RibbonPink, 16, 14, i == 0 ? UIThemeFactory.BrownDark : Color.white);
                    _agents.Add(new MovingAgent { Rt = aRt, MinX = slot.Pos.x - slot.Size.x * 0.34f, MaxX = slot.Pos.x + slot.Size.x * 0.34f, BaseY = y, Speed = 58f + i * 15f, Dir = i % 2 == 0 ? 1 : -1, Phase = i });
                }
            }
        }

        private void BuildShowroomZoneOnMap(CityConfig city, ZonePlacement slot)
        {
            bool ready = _game.AreAllModulesCompleted();
            var zoneObj = UIThemeFactory.CreateCard(_zoneLayer, "Zone_SHOWROOM", ready ? UIThemeFactory.Gold : UIThemeFactory.CaramelBorder, 22, false, true);
            var rt = zoneObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = slot.Pos; rt.sizeDelta = slot.Size;
            zoneObj.AddComponent<MapDragSafeClick>().OnCleanClick = () => _onZoneClicked?.Invoke("SHOWROOM");

            var artObj = CreateRect(rt, "Art", Color.white);
            UIThemeFactory.Stretch(artObj.GetComponent<RectTransform>(), 12f);
            var img = artObj.GetComponent<Image>();
            img.sprite = ZoneSpriteHelper.GetZoneSprite("SHOWROOM", slot.Floor, slot.Wall, slot.Accent);
            img.raycastTarget = false;

            // Trưng bày 2 mẫu siêu xe từ Kenney Car Kit ngay trên sàn Showroom
            SpawnCarVisual(rt, "car_sport", -90f, -35f, 200f, 145f, UIThemeFactory.Coral, 1, false);
            SpawnCarVisual(rt, "car_suv", 105f, -45f, 185f, 135f, UIThemeFactory.SkyBlue, -1, false);

            string stTxt = ready ? "Mua xe $" + BigNumberFormatter.Format(city.transitionCar.unlockCost) : "Hoàn thành các khu để mở";
            CreateBox(rt, "SHOWROOM CAR\n" + stTxt, 0, slot.Size.y * 0.5f - 46f, slot.Size.x - 32f, 74, ready ? UIThemeFactory.MintDark : UIThemeFactory.BrownMid, 19, 16);
        }

        private void RenderCelebrityVisual()
        {
            UIThemeFactory.ClearChildren(_vipLayer);
            _vipAuraRt = CreateBox(_vipLayer, "", _vipPos.x, _vipPos.y, 200, 200, new Color(1f, 0.88f, 0.25f, 0.45f), 14, 30);
            var vipObj = UIThemeFactory.CreateCard(_vipLayer, "CelebrityOnMap", UIThemeFactory.BrownDark, 24, true, true);
            var rt = vipObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = _vipPos; rt.sizeDelta = new Vector2(134, 142);
            vipObj.AddComponent<MapDragSafeClick>().OnCleanClick = () => _onCelebrityClicked?.Invoke();
            CreateBox(rt, "★ SVIP ★\nBẤM ĐÓN", 0, 96, 200, 58, UIThemeFactory.Gold, 19, 16, UIThemeFactory.BrownDark);
            CreateBox(rt, "NGƯỜI\nNỔI TIẾNG", 0, 0, 118, 120, UIThemeFactory.RibbonPinkDark, 18, 18, UIThemeFactory.Cream);
        }

        private ZonePlacement[] GetDefaultPlacements() => new[]
        {
            new ZonePlacement { Id = "c1_sushi", Pos = new Vector2(-460, 340), Size = new Vector2(490, 350), Floor = new Color(0.52f, 0.80f, 0.76f), Wall = UIThemeFactory.RibbonPink, Accent = new Color(0.88f, 0.36f, 0.28f) },
            new ZonePlacement { Id = "c1_coffee", Pos = new Vector2(85, 470), Size = new Vector2(470, 330), Floor = new Color(0.96f, 0.83f, 0.66f), Wall = UIThemeFactory.CaramelBorder, Accent = UIThemeFactory.BrownMid },
            new ZonePlacement { Id = "c1_office", Pos = new Vector2(600, 130), Size = new Vector2(450, 350), Floor = new Color(0.76f, 0.89f, 0.94f), Wall = UIThemeFactory.SkyBlue, Accent = UIThemeFactory.BrownMid },
            new ZonePlacement { Id = "c1_house", Pos = new Vector2(-40, -50), Size = new Vector2(480, 340), Floor = new Color(0.98f, 0.90f, 0.78f), Wall = UIThemeFactory.RibbonPink, Accent = UIThemeFactory.RibbonPinkDark },
            new ZonePlacement { Id = "c1_restaurant", Pos = new Vector2(-360, -470), Size = new Vector2(540, 355), Floor = new Color(0.95f, 0.80f, 0.64f), Wall = UIThemeFactory.MintDark, Accent = UIThemeFactory.CaramelBorder },
            new ZonePlacement { Id = "SHOWROOM", Pos = new Vector2(410, -450), Size = new Vector2(490, 340), Floor = new Color(0.94f, 0.92f, 0.86f), Wall = UIThemeFactory.SkyBlue, Accent = UIThemeFactory.Coral }
        };

        private ZonePlacement FindPlacement(string id, int idx, ZonePlacement[] list) { foreach (var p in list) if (p.Id == id) return p; return list[idx % (list.Length - 1)]; }

        private void PlayCarTransitionCutscene(CityConfig completedCity)
        {
            UIThemeFactory.ClearChildren(_cutsceneLayer); _cutsceneLayer.gameObject.SetActive(true);
            CreateBox(_cutsceneLayer, "Đang lái " + completedCity.transitionCar.carName + " sang vùng đất mới!", 0, 220, 880, 82, UIThemeFactory.RibbonPink, 26, 20);
            CreateBox(_cutsceneLayer, "", 0, -60, 1100, 220, new Color(0.72f, 0.64f, 0.52f), 14, 6);
            _cutsceneCar = SpawnCarVisual(_cutsceneLayer, "car_sport", -600, -20, 310, 190, UIThemeFactory.Gold, 1, true);
            _cutsceneTimer = 0f; _isPlayingCutscene = true;
        }

        private void SpawnFloatingCash(Vector2 pos, string label)
        {
            var go = new GameObject("FloatCash", typeof(RectTransform), typeof(Text)); go.transform.SetParent(_fxLayer, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(360, 56);
            var txt = go.GetComponent<Text>(); txt.font = _font; txt.text = label; txt.fontSize = 32; txt.fontStyle = FontStyle.Bold;
            txt.color = new Color(0.14f, 0.68f, 0.30f); txt.alignment = TextAnchor.MiddleCenter; txt.raycastTarget = false;
            var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(1f, 1f, 1f, 0.85f); sh.effectDistance = new Vector2(0f, -2f);
            _fxList.Add(new FloatingIncome { Rt = rt, Txt = txt, Life = 1.3f });
        }

        private RectTransform CreateBox(Transform parent, string label, float x, float y, float w, float h, Color color, int fontSize, int radius = 16, Color? txtColor = null)
        {
            var go = UIThemeFactory.CreateCard(parent, string.IsNullOrEmpty(label) ? "Box" : label, color, radius, false, false);
            go.GetComponent<Image>().raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            if (!string.IsNullOrEmpty(label)) { var t = UIThemeFactory.CreateText(rt, label, _font, fontSize, FontStyle.Bold, txtColor ?? Color.white, TextAnchor.MiddleCenter); UIThemeFactory.Stretch(t.rectTransform); }
            return rt;
        }

        private GameObject CreateRect(Transform parent, string name, Color color) { var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false); go.GetComponent<Image>().color = color; return go; }
        private RectTransform CreateFullLayer(Transform parent, string name) { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); var rt = go.GetComponent<RectTransform>(); UIThemeFactory.Stretch(rt); return rt; }
    }
}
