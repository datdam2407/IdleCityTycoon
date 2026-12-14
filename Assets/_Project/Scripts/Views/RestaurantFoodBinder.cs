using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IdleCityTycoon.Views
{
    public class RestaurantFoodBinder
    {
        private class DynamicBubble { public RectTransform Rt; public Image Img; public string[] Keys; public int Idx; }

        private readonly Canvas _canvas;
        private readonly Dictionary<string, Sprite> _foodSprites = new Dictionary<string, Sprite>();
        private readonly List<DynamicBubble> _bubbles = new List<DynamicBubble>();

        private Transform _zoneLayer, _agentLayer;
        private float _scanTimer, _animTime, _cycleTimer;

        private static readonly string[] RestMenu = { "food_rest_1", "food_rest_2", "food_rest_3", "food_rest_4", "food_rest_5", "food_rest_6", "food_rest_7", "food_rest_8" };
        private static readonly string[] CoffeeMenu = { "food_coffee_1", "food_coffee_2", "food_coffee_3", "food_coffee_4", "food_coffee_5", "food_coffee_6" };
        private static readonly string[] SushiMenu = { "food_sushi_1", "food_sushi_2", "food_sushi_3", "food_sushi_4", "food_sushi_5", "food_sushi_6" };
        private static readonly string[] KitchenGear = { "food_kitchen_1", "food_kitchen_2", "food_kitchen_3", "food_kitchen_4" };

        public RestaurantFoodBinder(Canvas canvas)
        {
            _canvas = canvas;
            LoadAllFoodSprites();
            if (_canvas != null)
            {
                _zoneLayer = _canvas.transform.Find("DraggableMapViewport/MapWorldContent/ZoneLayer");
                _agentLayer = _canvas.transform.Find("DraggableMapViewport/MapWorldContent/AgentLayer");
            }
            ScanAndAttach();
        }

        private void LoadAllFoodSprites()
        {
            foreach (var arr in new[] { RestMenu, CoffeeMenu, SushiMenu, KitchenGear })
                foreach (var k in arr) { var sp = Resources.Load<Sprite>("Sprites/" + k); if (sp != null) _foodSprites[k] = sp; }
        }

        public void Tick(float dt)
        {
            if (_foodSprites.Count == 0 || _canvas == null) return;

            _animTime += dt * 3.2f;
            _cycleTimer += dt;
            bool shouldCycle = _cycleTimer >= 4.0f;
            if (shouldCycle) _cycleTimer = 0f;

            for (int i = _bubbles.Count - 1; i >= 0; i--)
            {
                var b = _bubbles[i];
                if (b.Rt == null || b.Img == null) { _bubbles.RemoveAt(i); continue; }
                b.Rt.anchoredPosition = new Vector2(b.Rt.anchoredPosition.x, 82f + Mathf.Sin(_animTime + i * 1.1f) * 4f);
                if (shouldCycle && b.Keys.Length > 1)
                {
                    b.Idx = (b.Idx + 1) % b.Keys.Length;
                    var nextSp = GetSprite(b.Keys[b.Idx]);
                    if (nextSp != null) b.Img.sprite = nextSp;
                }
            }

            _scanTimer += dt;
            if (_scanTimer >= 0.25f) { _scanTimer = 0f; ScanAndAttach(); }
        }

        private void ScanAndAttach()
        {
            if (_foodSprites.Count == 0) return;

            if (_zoneLayer != null)
            {
                AttachRichZoneDisplay(_zoneLayer.Find("Zone_c1_restaurant"), RestMenu, KitchenGear, 6);
                AttachRichZoneDisplay(_zoneLayer.Find("Zone_c1_coffee"), CoffeeMenu, KitchenGear, 5);
                AttachRichZoneDisplay(_zoneLayer.Find("Zone_c1_sushi"), SushiMenu, KitchenGear, 5);
            }

            AttachOrderBubblesToGuests();
            AttachIconsAndMenuToModals();
        }

        private void AttachRichZoneDisplay(Transform zone, string[] menuKeys, string[] kitchenKeys, int count)
        {
            if (zone == null || zone.Find("FoodShowcase") != null) return;
            bool isLocked = zone.Find("PlusPlot") != null;

            // Quầy trưng bày món ăn chính ở phía dưới khu vực
            var tray = new GameObject("FoodShowcase", typeof(RectTransform));
            tray.transform.SetParent(zone, false);
            var tRt = tray.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.06f, 0.06f); tRt.anchorMax = new Vector2(0.94f, 0.38f);
            tRt.offsetMin = Vector2.zero; tRt.offsetMax = Vector2.zero;
            var lay = tray.AddComponent<HorizontalLayoutGroup>();
            lay.spacing = 6f; lay.childAlignment = TextAnchor.MiddleCenter;
            lay.childControlWidth = true; lay.childControlHeight = true; lay.childForceExpandWidth = true; lay.childForceExpandHeight = true;

            for (int i = 0; i < count; i++)
                CreateDishPlate(tray.transform, menuKeys[i % menuKeys.Length], isLocked);

            // Quầy dụng cụ bếp & món phụ ở hàng giữa (chỉ hiện khi khu đã mở)
            if (!isLocked)
            {
                var kitRow = new GameObject("KitchenShowcase", typeof(RectTransform));
                kitRow.transform.SetParent(zone, false);
                var kRt = kitRow.GetComponent<RectTransform>();
                kRt.anchorMin = new Vector2(0.10f, 0.42f); kRt.anchorMax = new Vector2(0.90f, 0.66f);
                kRt.offsetMin = Vector2.zero; kRt.offsetMax = Vector2.zero;
                var kLay = kitRow.AddComponent<HorizontalLayoutGroup>();
                kLay.spacing = 8f; kLay.childAlignment = TextAnchor.MiddleCenter;
                kLay.childControlWidth = true; kLay.childControlHeight = true; kLay.childForceExpandWidth = true; kLay.childForceExpandHeight = true;

                CreateDishPlate(kitRow.transform, kitchenKeys[0], false);
                CreateDishPlate(kitRow.transform, menuKeys[menuKeys.Length - 2], false);
                CreateDishPlate(kitRow.transform, kitchenKeys[1], false);
                CreateDishPlate(kitRow.transform, menuKeys[menuKeys.Length - 1], false);
            }
        }

        private void CreateDishPlate(Transform parent, string foodKey, bool faded)
        {
            var sp = GetSprite(foodKey);
            if (sp == null) return;
            var plate = UIThemeFactory.CreateCard(parent, "Dish_" + foodKey, new Color(1f, 0.97f, 0.91f, faded ? 0.52f : 0.90f), 18, false, false);
            plate.GetComponent<Image>().raycastTarget = false;
            var dish = new GameObject("Img", typeof(RectTransform), typeof(Image));
            dish.transform.SetParent(plate.transform, false);
            var im = dish.GetComponent<Image>(); im.sprite = sp; im.preserveAspect = true; im.raycastTarget = false;
            im.color = faded ? new Color(1f, 1f, 1f, 0.65f) : Color.white;
            UIThemeFactory.Stretch(dish.GetComponent<RectTransform>(), 5f);
        }

        private void AttachOrderBubblesToGuests()
        {
            if (_agentLayer == null || _zoneLayer == null) return;
            var restZone = _zoneLayer.Find("Zone_c1_restaurant") as RectTransform;
            var coffeeZone = _zoneLayer.Find("Zone_c1_coffee") as RectTransform;
            var sushiZone = _zoneLayer.Find("Zone_c1_sushi") as RectTransform;

            for (int i = 0; i < _agentLayer.childCount; i++)
            {
                var agent = _agentLayer.GetChild(i);
                if (agent.name != "Khách" || agent.Find("OrderBubble") != null) continue;
                var aRt = agent.GetComponent<RectTransform>(); if (aRt == null) continue;

                string[] menu = null;
                if (IsNearZone(aRt.anchoredPosition, restZone)) menu = RestMenu;
                else if (IsNearZone(aRt.anchoredPosition, coffeeZone)) menu = CoffeeMenu;
                else if (IsNearZone(aRt.anchoredPosition, sushiZone)) menu = SushiMenu;
                if (menu == null) continue;

                int startIdx = i % menu.Length;
                var sp = GetSprite(menu[startIdx]); if (sp == null) continue;

                var bub = UIThemeFactory.CreateCard(agent, "OrderBubble", UIThemeFactory.Cream, 24, false, true);
                bub.GetComponent<Image>().raycastTarget = false;
                var bRt = bub.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.5f, 0.5f); bRt.anchorMax = new Vector2(0.5f, 0.5f);
                bRt.anchoredPosition = new Vector2(0f, 82f); bRt.sizeDelta = new Vector2(68f, 68f);

                var food = new GameObject("Food", typeof(RectTransform), typeof(Image));
                food.transform.SetParent(bub.transform, false);
                var img = food.GetComponent<Image>(); img.sprite = sp; img.preserveAspect = true; img.raycastTarget = false;
                UIThemeFactory.Stretch(food.GetComponent<RectTransform>(), 7f);
                _bubbles.Add(new DynamicBubble { Rt = bRt, Img = img, Keys = menu, Idx = startIdx });
            }
        }

        private void AttachIconsAndMenuToModals()
        {
            for (int i = 0; i < _canvas.transform.childCount; i++)
            {
                var child = _canvas.transform.GetChild(i);
                if (child.name != "Overlay") continue;

                var sheet = child.Find("ZoneSheet");
                if (sheet != null)
                {
                    InjectRowIcon(sheet.Find("Row_res_kit"), "food_rest_1");
                    InjectRowIcon(sheet.Find("Row_res_hall"), "food_rest_3");
                    InjectRowIcon(sheet.Find("Row_res_chef"), "food_rest_8");
                    InjectRowIcon(sheet.Find("Row_cof_bar"), "food_coffee_1");
                    InjectRowIcon(sheet.Find("Row_cof_seat"), "food_coffee_3");
                    InjectRowIcon(sheet.Find("Row_cof_staff"), "food_coffee_2");
                    InjectRowIcon(sheet.Find("Row_sus_belt"), "food_sushi_1");
                    InjectRowIcon(sheet.Find("Row_sus_tab"), "food_sushi_3");
                    InjectRowIcon(sheet.Find("Row_sus_chef"), "food_sushi_4");

                    if (sheet.Find("FoodMenuStrip") == null && sheet.Find("StatsBar") != null)
                    {
                        if (sheet.Find("Row_res_kit") != null) InjectMenuStrip(sheet, RestMenu);
                        else if (sheet.Find("Row_cof_bar") != null) InjectMenuStrip(sheet, CoffeeMenu);
                        else if (sheet.Find("Row_sus_belt") != null) InjectMenuStrip(sheet, SushiMenu);
                    }
                }

                var stats = child.Find("StatsBox");
                if (stats != null)
                {
                    InjectRowIcon(stats.Find("Stat_c1_restaurant"), "food_rest_1");
                    InjectRowIcon(stats.Find("Stat_c1_coffee"), "food_coffee_1");
                    InjectRowIcon(stats.Find("Stat_c1_sushi"), "food_sushi_1");
                }

                var res = child.Find("ResearchBox");
                if (res != null)
                {
                    InjectRowIcon(res.Find("R_res_latte"), "food_coffee_1");
                    InjectRowIcon(res.Find("R_res_omakase"), "food_sushi_1");
                    InjectRowIcon(res.Find("R_res_steak"), "food_rest_3");
                }
            }
        }

        private void InjectMenuStrip(Transform sheet, string[] menuKeys)
        {
            var strip = UIThemeFactory.CreateFramedPanel(sheet, "FoodMenuStrip", UIThemeFactory.CreamWarm, UIThemeFactory.CaramelBorder, 14, 2f);
            UIThemeFactory.AddLayout(strip, minH: 88, flexH: 0);
            UIThemeFactory.ConfigureHorizontal(strip, new RectOffset(10, 10, 6, 6), 8, true, true);
            strip.transform.SetSiblingIndex(3);

            int show = Mathf.Min(6, menuKeys.Length);
            for (int i = 0; i < show; i++) CreateDishPlate(strip.transform, menuKeys[i], false);
        }

        private void InjectRowIcon(Transform row, string foodKey)
        {
            if (row == null || row.Find("KenneyIcon") != null) return;
            var sp = GetSprite(foodKey); if (sp == null) return;
            var wrap = UIThemeFactory.CreateCard(row, "KenneyIcon", UIThemeFactory.Cream, 14, false, false);
            wrap.GetComponent<Image>().raycastTarget = false;
            UIThemeFactory.AddLayout(wrap, minW: 82, minH: 82);
            wrap.transform.SetSiblingIndex(1);

            var imgObj = new GameObject("Img", typeof(RectTransform), typeof(Image));
            imgObj.transform.SetParent(wrap.transform, false);
            var im = imgObj.GetComponent<Image>(); im.sprite = sp; im.preserveAspect = true; im.raycastTarget = false;
            UIThemeFactory.Stretch(imgObj.GetComponent<RectTransform>(), 5f);
        }

        private static bool IsNearZone(Vector2 pos, RectTransform zone) =>
            zone != null && Mathf.Abs(pos.x - zone.anchoredPosition.x) < zone.sizeDelta.x * 0.55f && Mathf.Abs(pos.y - zone.anchoredPosition.y) < zone.sizeDelta.y * 0.55f;

        private Sprite GetSprite(string key) { if (_foodSprites.TryGetValue(key, out var sp)) return sp; foreach (var kv in _foodSprites) return kv.Value; return null; }
    }
}
