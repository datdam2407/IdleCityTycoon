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
        private class MovingAgent
        {
            public RectTransform Rt;
            public float MinX, MaxX, BaseY, Speed, Phase;
            public int Dir;
        }

        private class FloatingIncome
        {
            public RectTransform Rt;
            public Text Txt;
            public float Life;
        }

        private readonly GameStateManager _game;
        private readonly Font _font;
        private readonly RectTransform _stageRoot;
        private readonly Image _bgImage;
        private readonly Text _stageBadge;
        private readonly RectTransform _propLayer;
        private readonly RectTransform _agentLayer;
        private readonly RectTransform _fxLayer;
        private readonly RectTransform _cutsceneLayer;

        private readonly List<MovingAgent> _agents = new List<MovingAgent>();
        private readonly List<FloatingIncome> _fxList = new List<FloatingIncome>();
        private readonly List<RectTransform> _roadStripes = new List<RectTransform>();

        private string _currentTabId;
        private float _incomeFxTimer;
        private bool _isPlayingCutscene;
        private float _cutsceneTimer;
        private RectTransform _cutsceneCar;

        public CityStageView(GameStateManager game, Transform parent, Font font)
        {
            _game = game;
            _font = font;

            var rootObj = CreateRect(parent, "StageViewport", new Color(0.18f, 0.22f, 0.28f));
            rootObj.AddComponent<RectMask2D>();
            var le = rootObj.AddComponent<LayoutElement>();
            le.minHeight = 620; le.preferredHeight = 620; le.flexibleHeight = 0;

            _stageRoot = rootObj.GetComponent<RectTransform>();
            _bgImage = rootObj.GetComponent<Image>();

            _propLayer = CreateFullLayer(_stageRoot, "PropLayer");
            _agentLayer = CreateFullLayer(_stageRoot, "AgentLayer");
            _fxLayer = CreateFullLayer(_stageRoot, "FxLayer");

            var badgeObj = CreateRect(_stageRoot, "StageBadge", new Color(0f, 0f, 0f, 0.55f));
            var badgeRt = badgeObj.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0f, 1f); badgeRt.anchorMax = new Vector2(0f, 1f);
            badgeRt.pivot = new Vector2(0f, 1f);
            badgeRt.anchoredPosition = new Vector2(18, -16);
            badgeRt.sizeDelta = new Vector2(420, 52);
            _stageBadge = CreateText(badgeRt, "Khung cảnh 2D", 24, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(_stageBadge.rectTransform);

            _cutsceneLayer = CreateFullLayer(_stageRoot, "CutsceneLayer");
            _cutsceneLayer.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.16f, 0.24f, 0.96f);
            _cutsceneLayer.gameObject.SetActive(false);

            EventBus.OnCityCompleted += PlayCarTransitionCutscene;
        }

        public void RenderTab(string tabId)
        {
            _currentTabId = tabId;
            ClearLayer(_propLayer);
            ClearLayer(_agentLayer);
            _agents.Clear();
            _roadStripes.Clear();

            var city = _game.GetCurrentCity();
            if (tabId == "SHOWROOM") { BuildShowroomScene(city); return; }

            ModuleConfig mod = null;
            foreach (var m in city.modules) if (m.moduleId == tabId) { mod = m; break; }
            if (mod == null) return;

            var state = _game.SaveData.GetOrCreateModule(mod.moduleId);
            _stageBadge.text = state.isUnlocked ? $"{mod.moduleName} ({mod.moduleType})" : $"{mod.moduleName} [Chưa mở khóa]";

            if (!state.isUnlocked)
            {
                _bgImage.color = new Color(0.20f, 0.22f, 0.26f);
                CreateBox(_propLayer, "Mảnh đất trống\n(Mở khóa bên dưới để xây dựng)", 0, 0, 560, 150, new Color(0.28f, 0.30f, 0.35f), 26);
                return;
            }

            if (string.Equals(mod.moduleType, "Decoration", StringComparison.OrdinalIgnoreCase))
                BuildHouseScene(mod);
            else
                BuildServiceScene(mod);
        }

        public void Tick(float dt)
        {
            // Di chuyển nhân viên và khách hàng
            foreach (var a in _agents)
            {
                if (a.Rt == null) continue;
                a.Phase += dt * 6f;
                var p = a.Rt.anchoredPosition;
                p.x += a.Dir * a.Speed * dt;
                if (p.x > a.MaxX) { p.x = a.MaxX; a.Dir = -1; }
                else if (p.x < a.MinX) { p.x = a.MinX; a.Dir = 1; }
                p.y = a.BaseY + Mathf.Abs(Mathf.Sin(a.Phase)) * 10f;
                a.Rt.anchoredPosition = p;
            }

            // Vạch kẻ đường trôi trong Showroom
            foreach (var s in _roadStripes)
            {
                if (s == null) continue;
                var p = s.anchoredPosition;
                p.x -= 180f * dt;
                if (p.x < -560f) p.x = 560f;
                s.anchoredPosition = p;
            }

            // Hiệu ứng bay chữ +Vàng định kỳ khi có thu nhập
            double income = _game.GetTotalIncomePerSec();
            if (income > 0 && !_isPlayingCutscene && _currentTabId != "SHOWROOM")
            {
                _incomeFxTimer += dt;
                if (_incomeFxTimer >= 1.6f)
                {
                    _incomeFxTimer = 0f;
                    SpawnFloatingCash($"+{BigNumberFormatter.Format(income * 1.6)}");
                }
            }

            for (int i = _fxList.Count - 1; i >= 0; i--)
            {
                var fx = _fxList[i];
                fx.Life -= dt;
                fx.Rt.anchoredPosition += new Vector2(0, 75f * dt);
                var c = fx.Txt.color; c.a = Mathf.Clamp01(fx.Life); fx.Txt.color = c;
                if (fx.Life <= 0) { UnityEngine.Object.Destroy(fx.Rt.gameObject); _fxList.RemoveAt(i); }
            }

            // Cắt cảnh xe chạy qua thành phố mới
            if (_isPlayingCutscene && _cutsceneCar != null)
            {
                _cutsceneTimer += dt;
                float t = Mathf.Clamp01(_cutsceneTimer / 2.8f);
                _cutsceneCar.anchoredPosition = new Vector2(Mathf.Lerp(-580f, 580f, t), -20f + Mathf.Sin(_cutsceneTimer * 25f) * 3f);
                if (_cutsceneTimer >= 2.8f)
                {
                    _isPlayingCutscene = false;
                    _cutsceneLayer.gameObject.SetActive(false);
                }
            }
        }

        private void BuildServiceScene(ModuleConfig mod)
        {
            bool isSushi = mod.moduleId.Contains("sushi");
            _bgImage.color = isSushi ? new Color(0.24f, 0.16f, 0.16f) : new Color(0.25f, 0.19f, 0.15f);

            // Sàn nhà & tường hậu cảnh
            CreateBox(_propLayer, "", 0, -90, 1040, 440, isSushi ? new Color(0.32f, 0.26f, 0.20f) : new Color(0.34f, 0.27f, 0.21f), 18);
            CreateBox(_propLayer, isSushi ? "SAKURA SUSHI" : "CORNER COFFEE", 0, 210, 420, 66, isSushi ? new Color(0.75f, 0.20f, 0.20f) : new Color(0.45f, 0.26f, 0.14f), 28);

            int equipLvl = mod.upgrades.Count > 0 ? _game.SaveData.GetUpgradeLevel(mod.moduleId, mod.upgrades[0].upgradeId) : 0;
            int tableLvl = mod.upgrades.Count > 1 ? _game.SaveData.GetUpgradeLevel(mod.moduleId, mod.upgrades[1].upgradeId) : 0;
            int staffLvl = mod.upgrades.Count > 2 ? _game.SaveData.GetUpgradeLevel(mod.moduleId, mod.upgrades[2].upgradeId) : 0;

            // Quầy pha chế / Băng chuyền Sushi
            Color counterCol = equipLvl > 0 ? (isSushi ? new Color(0.85f, 0.35f, 0.25f) : new Color(0.60f, 0.38f, 0.20f)) : new Color(0.28f, 0.28f, 0.30f);
            string counterTxt = equipLvl > 0 ? $"{mod.upgrades[0].name} (Lv.{equipLvl})" : $"{mod.upgrades[0].name} [Chưa mua]";
            CreateBox(_propLayer, counterTxt, 0, 95, 760, 82, counterCol, 24);

            // Bàn ghế khách (mọc thêm theo số cấp độ)
            for (int i = 0; i < 5; i++)
            {
                float x = -360f + i * 180f;
                bool built = i < tableLvl;
                CreateBox(_propLayer, built ? $"Bàn {i + 1}" : "Trống", x, -125, 130, 95, built ? new Color(0.72f, 0.54f, 0.32f) : new Color(0.24f, 0.22f, 0.20f, 0.6f), 20);
            }

            // Nhân viên đứng sau quầy (di chuyển qua lại)
            for (int i = 0; i < staffLvl; i++)
            {
                float startX = -180f + i * 180f;
                var staffRt = CreateBox(_agentLayer, isSushi ? "Chef" : "Barista", startX, 155, 92, 60, new Color(0.20f, 0.68f, 0.90f), 18);
                _agents.Add(new MovingAgent { Rt = staffRt, MinX = -320, MaxX = 320, BaseY = 155, Speed = 75f + i * 20f, Dir = i % 2 == 0 ? 1 : -1, Phase = i });
            }

            // Khách hàng đi lại nếu đã có quầy hoạt động
            int customerCount = equipLvl > 0 ? Mathf.Clamp(1 + tableLvl, 1, 4) : 0;
            for (int i = 0; i < customerCount; i++)
            {
                float y = -230f + (i % 2) * 35f;
                var custRt = CreateBox(_agentLayer, "Khách", -300f + i * 190f, y, 86, 56, new Color(0.95f, 0.72f, 0.22f), 18);
                _agents.Add(new MovingAgent { Rt = custRt, MinX = -420, MaxX = 420, BaseY = y, Speed = 95f + i * 18f, Dir = i % 2 == 0 ? 1 : -1, Phase = i * 1.5f });
            }
        }

        private void BuildHouseScene(ModuleConfig mod)
        {
            _bgImage.color = new Color(0.20f, 0.26f, 0.30f);
            CreateBox(_propLayer, "", 0, -60, 960, 440, new Color(0.32f, 0.36f, 0.40f), 18);
            CreateBox(_propLayer, "NỘI THẤT CĂN HỘ", 0, 210, 420, 62, new Color(0.25f, 0.55f, 0.50f), 26);

            float[] xPositions = { -300f, 0f, 300f };
            Color[] colors = { new Color(0.35f, 0.58f, 0.85f), new Color(0.85f, 0.48f, 0.28f), new Color(0.22f, 0.24f, 0.30f) };

            for (int i = 0; i < mod.upgrades.Count && i < 3; i++)
            {
                var upg = mod.upgrades[i];
                bool owned = _game.SaveData.GetUpgradeLevel(mod.moduleId, upg.upgradeId) > 0;
                string label = owned ? $"{upg.name}\n(+{upg.globalIncomeBonusPercent}%)" : $"{upg.name}\n[Chưa mua]";
                CreateBox(_propLayer, label, xPositions[i], -40f, 250, 190, owned ? colors[i] : new Color(0.22f, 0.24f, 0.28f, 0.65f), 22);
            }
        }

        private void BuildShowroomScene(CityConfig city)
        {
            _stageBadge.text = $"Showroom: {city.transitionCar.carName}";
            _bgImage.color = new Color(0.16f, 0.20f, 0.28f);

            // Mặt đường nhựa & vạch kẻ chạy
            CreateBox(_propLayer, "", 0, -110, 1050, 230, new Color(0.18f, 0.19f, 0.22f), 16);
            for (int i = 0; i < 6; i++)
            {
                var stripe = CreateBox(_propLayer, "", -450f + i * 200f, -110, 95, 16, new Color(0.95f, 0.82f, 0.22f), 12);
                _roadStripes.Add(stripe);
            }

            bool ready = _game.AreAllModulesCompleted();
            CreateCarGraphic(_propLayer, city.transitionCar.carName, 0, -65, ready ? new Color(0.92f, 0.32f, 0.20f) : new Color(0.42f, 0.45f, 0.50f));
            CreateBox(_propLayer, ready ? "Sẵn sàng khởi hành sang thành phố mới!" : "Hoàn thành 100% các mục để mở khóa xe", 0, 155, 760, 68, new Color(0f, 0f, 0f, 0.45f), 24);
        }

        private void PlayCarTransitionCutscene(CityConfig completedCity)
        {
            ClearLayer(_cutsceneLayer);
            _cutsceneLayer.gameObject.SetActive(true);
            CreateBox(_cutsceneLayer, $"Đang lái {completedCity.transitionCar.carName} rời {completedCity.cityName}...", 0, 170, 880, 74, new Color(0.18f, 0.55f, 0.85f), 28);
            CreateBox(_cutsceneLayer, "", 0, -70, 1050, 190, new Color(0.20f, 0.21f, 0.24f), 14);
            _cutsceneCar = CreateCarGraphic(_cutsceneLayer, completedCity.transitionCar.carName, -580, -20, new Color(0.95f, 0.35f, 0.20f));
            _cutsceneTimer = 0f;
            _isPlayingCutscene = true;
        }

        private RectTransform CreateCarGraphic(Transform parent, string carName, float x, float y, Color bodyColor)
        {
            var body = CreateBox(parent, carName, x, y, 270, 95, bodyColor, 22);
            CreateBox(body, "", 0, 62, 160, 52, new Color(0.75f, 0.90f, 1f), 14); // Kính xe
            CreateBox(body, "", -78, -50, 52, 52, new Color(0.10f, 0.10f, 0.12f), 12); // Bánh sau
            CreateBox(body, "", 78, -50, 52, 52, new Color(0.10f, 0.10f, 0.12f), 12);  // Bánh trước
            return body;
        }

        private void SpawnFloatingCash(string label)
        {
            var go = new GameObject("FloatCash", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_fxLayer, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-280f, 280f), UnityEngine.Random.Range(-40f, 90f));
            rt.sizeDelta = new Vector2(220, 50);
            var txt = go.GetComponent<Text>();
            txt.font = _font; txt.text = label; txt.fontSize = 30; txt.fontStyle = FontStyle.Bold;
            txt.color = new Color(1f, 0.92f, 0.30f); txt.alignment = TextAnchor.MiddleCenter;
            _fxList.Add(new FloatingIncome { Rt = rt, Txt = txt, Life = 1.2f });
        }

        private RectTransform CreateBox(Transform parent, string label, float x, float y, float w, float h, Color color, int fontSize)
        {
            var go = CreateRect(parent, string.IsNullOrEmpty(label) ? "Box" : label, color);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            if (!string.IsNullOrEmpty(label))
            {
                var t = CreateText(rt, label, fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                Stretch(t.rectTransform);
            }
            return rt;
        }

        private GameObject CreateRect(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        private RectTransform CreateFullLayer(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt);
            return rt;
        }

        private Text CreateText(Transform parent, string content, int size, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font; t.text = content; t.fontSize = size; t.fontStyle = style; t.color = color; t.alignment = align;
            return t;
        }

        private static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }
        private static void ClearLayer(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject); }
    }
}
