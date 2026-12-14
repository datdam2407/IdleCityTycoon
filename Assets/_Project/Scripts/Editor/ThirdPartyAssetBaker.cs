#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace IdleCityTycoon.EditorTools
{
    public static class ThirdPartyAssetBaker
    {
        private const string OutRelDir = "Assets/_Project/Resources/Sprites";
        private const string FurnDir = "Assets/ThirdParty/FurnitureBits";
        private const string FoodDir = "Assets/ThirdParty/FoodKit";
        private const string BldgDir = "Assets/ThirdParty/BuildingKit";
        private const string CarDir = "Assets/ThirdParty/CarKit";

        private static readonly Vector3 IsoCamDir = new Vector3(0.85f, 0.78f, 1.0f);
        private static readonly Vector3 CarCamDir = new Vector3(1.0f, 0.42f, 0.50f);

        [MenuItem("Tools/City Simulator/Gắn Toàn Bộ 4 Gói 3D (Furniture, Food, Building, Car)")]
        public static void BakeAllThirdPartySprites()
        {
            Directory.CreateDirectory(OutRelDir);
            var generated = new List<string>();

            int houseCnt = BakeGroup(FurnDir, "furniture", GetMyHouseMap(), IsoCamDir, generated, false);
            int officeFurnCnt = BakeGroup(FurnDir, "furniture", GetOfficeFurnMap(), IsoCamDir, generated, false);
            int bldgCnt = BakeGroup(BldgDir, "colormap", GetBuildingMap(), IsoCamDir, generated, false);
            int carCnt = BakeGroup(CarDir, "colormap", GetCarMap(), CarCamDir, generated, false);
            int foodCnt = BakeGroup(FoodDir, "colormap", GetFullFoodMap(), IsoCamDir, generated, true);

            AssetDatabase.Refresh();
            foreach (var relPath in generated)
            {
                var imp = AssetImporter.GetAtPath(relPath) as TextureImporter;
                if (imp == null) continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }

            string summary = "Đã gắn hoàn tất 4 gói tài nguyên 3D:\n" +
                "• My House (KayKit): " + houseCnt + "/6 món\n" +
                "• Office for Rent (KayKit + Building): " + (officeFurnCnt + (bldgCnt > 0 ? 1 : 0)) + "/6 hạng mục\n" +
                "• Công trình phố (Kenney Building): " + bldgCnt + "/7 mẫu\n" +
                "• Xe đường phố & Showroom (Kenney Car): " + carCnt + "/7 xe\n" +
                "• Thực đơn & Bếp (Kenney Food): " + foodCnt + "/24 món";
            Debug.Log("[AssetBaker] " + summary.Replace("\n", " | "));
            EditorUtility.DisplayDialog("Gắn 4 gói tài nguyên thành công", summary, "OK");
        }

        private static Dictionary<string, string[]> GetMyHouseMap() => new Dictionary<string, string[]>
        {
            { "hou_sofa", new[] { "couch_pillows", "couch", "sofa", "armchair" } },
            { "hou_tv", new[] { "cabinet_television", "television", "tv", "bookcase" } },
            { "hou_plants", new[] { "plant", "cactus", "lamp_standing", "lamp" } },
            { "hou_desk", new[] { "desk", "chair_desk", "table_small", "table" } },
            { "hou_kitchen", new[] { "kitchen_stove", "kitchen_counter", "kitchen", "stove", "cabinet" } },
            { "hou_bed", new[] { "bed_double", "bed_single", "bed" } }
        };

        private static Dictionary<string, string[]> GetOfficeFurnMap() => new Dictionary<string, string[]>
        {
            { "off_reception", new[] { "cabinet_medium", "cabinet", "counter", "desk" } },
            { "off_desk", new[] { "desk", "table_medium", "chair_desk", "chair" } },
            { "off_meet", new[] { "table_long", "table_large", "table", "chair" } },
            { "off_lounge", new[] { "couch", "armchair", "table_coffee", "plant" } },
            { "off_mgr", new[] { "bookcase", "shelf", "desk", "lamp" } }
        };

        private static Dictionary<string, string[]> GetBuildingMap() => new Dictionary<string, string[]>
        {
            { "off_facade", new[] { "wall-window-glass", "wall-door-rotate", "wall-window", "wall-door", "wall" } },
            { "bld_office_tower", new[] { "roof-flat", "wall-window-glass", "wall-window", "stairs", "balcony" } },
            { "bld_villa", new[] { "roof-gable", "roof-hip", "wall-window-shutters", "wall-door", "wall" } },
            { "bld_townhouse", new[] { "roof-flat", "wall-window", "balcony", "door" } },
            { "bld_store", new[] { "awning", "store", "window-wide", "door-double", "wall" } },
            { "bld_diner", new[] { "roof-overhang", "awning", "window", "door", "wall" } },
            { "bld_post", new[] { "stairs", "pillar", "arch", "door", "wall" } }
        };

        private static Dictionary<string, string[]> GetCarMap() => new Dictionary<string, string[]>
        {
            { "car_taxi", new[] { "taxi", "sedan-sports", "sedan" } },
            { "car_sedan", new[] { "sedan", "hatchback-sports", "hatchback" } },
            { "car_suv", new[] { "suv-luxury", "suv", "van" } },
            { "car_hatchback", new[] { "hatchback", "compact", "sedan" } },
            { "car_van", new[] { "van", "delivery", "ambulance" } },
            { "car_truck", new[] { "delivery-flat", "delivery", "truck-flat", "truck" } },
            { "car_sport", new[] { "race", "sedan-sports", "hatchback-sports", "suv-luxury" } }
        };

        private static Dictionary<string, string[]> GetFullFoodMap() => new Dictionary<string, string[]>
        {
            // Restaurant (8 món mặn, tráng miệng & đồ uống)
            { "food_rest_1", new[] { "burger-double", "burger-cheese", "burger" } },
            { "food_rest_2", new[] { "pizza-box", "pizza" } },
            { "food_rest_3", new[] { "turkey", "steak", "meat-cooked", "drumstick" } },
            { "food_rest_4", new[] { "fries", "hot-dog", "taco", "sub" } },
            { "food_rest_5", new[] { "salad", "bowl-soup", "soup", "stew" } },
            { "food_rest_6", new[] { "cake-birthday", "cake-slicer", "cake" } },
            { "food_rest_7", new[] { "sundae", "ice-cream", "pudding", "pie" } },
            { "food_rest_8", new[] { "cocktail", "soda-glass", "soda", "wine" } },
            // Coffee & Bakery (6 món)
            { "food_coffee_1", new[] { "cup-coffee", "coffee" } },
            { "food_coffee_2", new[] { "croissant", "baguette", "bread" } },
            { "food_coffee_3", new[] { "donut-sprinkles", "donut-chocolate", "donut" } },
            { "food_coffee_4", new[] { "muffin", "cupcake", "pancakes" } },
            { "food_coffee_5", new[] { "waffle", "cookie", "gingerbread" } },
            { "food_coffee_6", new[] { "cup-tea", "mug", "carton" } },
            // Sushi & Asian (6 món)
            { "food_sushi_1", new[] { "sushi-egg", "sushi-salmon", "sushi" } },
            { "food_sushi_2", new[] { "maki-salmon", "maki-vegetable", "maki" } },
            { "food_sushi_3", new[] { "onigiri", "rice-ball", "bowl-broth" } },
            { "food_sushi_4", new[] { "fish", "shrimp", "lobster" } },
            { "food_sushi_5", new[] { "skewer-vegetables", "skewer", "sausage" } },
            { "food_sushi_6", new[] { "chopsticks", "bowl", "plate-deep" } },
            // Dụng cụ & Thiết bị bếp (4 mẫu)
            { "food_kitchen_1", new[] { "cooking-knife", "cutting-board", "rolling-pin" } },
            { "food_kitchen_2", new[] { "frying-pan", "pan-stew", "pot" } },
            { "food_kitchen_3", new[] { "plate-dinner", "plate", "tray" } },
            { "food_kitchen_4", new[] { "bottle-ketchup", "bottle-oil", "shaker-salt", "bottle" } }
        };

        private static int BakeGroup(string dir, string paletteHint, Dictionary<string, string[]> map, Vector3 camDir, List<string> outPaths, bool allowPreviewCopy)
        {
            if (!AssetDatabase.IsValidFolder(dir))
            {
                Debug.LogWarning("[AssetBaker] Chưa tìm thấy thư mục: " + dir);
                return 0;
            }

            var fallbackTex = FindPaletteTexture(dir, paletteHint);
            var usedModels = new HashSet<string>();
            var usedPreviews = new HashSet<string>();
            int ok = 0;

            foreach (var kv in map)
            {
                string relPath = OutRelDir + "/" + kv.Key + ".png";
                if (allowPreviewCopy)
                {
                    string prevSrc = FindPreviewPng(dir + "/Previews", kv.Value, usedPreviews);
                    if (!string.IsNullOrEmpty(prevSrc))
                    {
                        File.Copy(prevSrc, relPath, true);
                        outPaths.Add(relPath);
                        ok++;
                        continue;
                    }
                }

                var model = FindModelByKeywords(dir, kv.Value, usedModels);
                if (model == null) continue;
                if (BakeModelToPng(model, fallbackTex, relPath, camDir))
                {
                    outPaths.Add(relPath);
                    ok++;
                }
            }
            return ok;
        }

        private static string FindPreviewPng(string previewFolder, string[] keywords, HashSet<string> used)
        {
            if (!AssetDatabase.IsValidFolder(previewFolder)) return null;
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { previewFolder });
            foreach (var kw in keywords)
            {
                foreach (var g in guids)
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    if (used.Contains(p)) continue;
                    if (Path.GetFileNameWithoutExtension(p).ToLowerInvariant().Contains(kw)) { used.Add(p); return p; }
                }
            }
            return null;
        }

        private static GameObject FindModelByKeywords(string folder, string[] keywords, HashSet<string> used)
        {
            var guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
            GameObject fallback = null; string fallbackPath = null;
            foreach (var kw in keywords)
            {
                foreach (var g in guids)
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    if (used.Contains(p)) continue;
                    string n = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
                    if (n.Contains(kw))
                    {
                        var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                        if (go != null) { used.Add(p); return go; }
                    }
                    if (fallback == null) { fallback = AssetDatabase.LoadAssetAtPath<GameObject>(p); fallbackPath = p; }
                }
            }
            if (fallback != null && fallbackPath != null) { used.Add(fallbackPath); return fallback; }
            return null;
        }

        private static Texture2D FindPaletteTexture(string folder, string preferWord)
        {
            Texture2D first = null;
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (p.Contains("/Previews/")) continue;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (tex == null) continue;
                if (first == null) first = tex;
                if (Path.GetFileName(p).ToLowerInvariant().Contains(preferWord)) return tex;
            }
            return first;
        }

        private static bool BakeModelToPng(GameObject prefab, Texture2D fallbackTex, string outRelPath, Vector3 camDir)
        {
            const int layer = 31;
            const int size = 256;
            var root = new GameObject("TempBakeRoot");
            root.transform.position = new Vector3(5000f, 5000f, 5000f);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (inst == null) inst = UnityEngine.Object.Instantiate(prefab);
            inst.transform.SetParent(root.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;

            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Unlit/Texture");

            Bounds b = new Bounds(root.transform.position, Vector3.one);
            bool hasBounds = false;
            var tempMats = new List<Material>();

            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var origMats = r.sharedMaterials;
                var newMats = new Material[origMats.Length];
                for (int i = 0; i < origMats.Length; i++)
                {
                    var om = origMats[i];
                    Texture tex = fallbackTex;
                    Color col = Color.white;
                    if (om != null)
                    {
                        if (om.HasProperty("_BaseMap") && om.GetTexture("_BaseMap") != null) tex = om.GetTexture("_BaseMap");
                        else if (om.HasProperty("_MainTex") && om.GetTexture("_MainTex") != null) tex = om.GetTexture("_MainTex");
                        if (om.HasProperty("_BaseColor")) col = om.GetColor("_BaseColor");
                        else if (om.HasProperty("_Color")) col = om.GetColor("_Color");
                    }
                    var m = new Material(unlit);
                    if (m.HasProperty("_BaseMap") && tex != null) m.SetTexture("_BaseMap", tex);
                    else if (m.HasProperty("_MainTex") && tex != null) m.SetTexture("_MainTex", tex);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                    else if (m.HasProperty("_Color")) m.SetColor("_Color", col);
                    tempMats.Add(m);
                    newMats[i] = m;
                }
                r.sharedMaterials = newMats;
                if (!hasBounds) { b = r.bounds; hasBounds = true; }
                else b.Encapsulate(r.bounds);
            }

            if (!hasBounds) { UnityEngine.Object.DestroyImmediate(root); return false; }

            var camObj = new GameObject("TempBakeCam", typeof(Camera));
            var cam = camObj.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.cullingMask = 1 << layer;
            cam.orthographic = true;
            float radius = Mathf.Max(b.extents.magnitude, 0.25f);
            cam.orthographicSize = radius * 1.15f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = radius * 12f;

            camObj.transform.position = b.center + camDir.normalized * (radius * 3.5f);
            camObj.transform.LookAt(b.center);

            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 1;
            var prevRt = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var rawTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            rawTex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            rawTex.Apply();
            RenderTexture.active = prevRt;

            var finalTex = PostProcessCozySprite(rawTex, size);
            File.WriteAllBytes(outRelPath, finalTex.EncodeToPNG());

            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(rawTex);
            UnityEngine.Object.DestroyImmediate(finalTex);
            UnityEngine.Object.DestroyImmediate(camObj);
            UnityEngine.Object.DestroyImmediate(root);
            foreach (var m in tempMats) UnityEngine.Object.DestroyImmediate(m);
            return true;
        }

        private static Texture2D PostProcessCozySprite(Texture2D src, int size)
        {
            var pix = src.GetPixels();
            int minX = size, minY = size, maxX = 0, maxY = 0;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    if (pix[y * size + x].a > 0.1f) { if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y; }
            if (maxX <= minX || maxY <= minY) return src;

            int bw = maxX - minX + 1, bh = maxY - minY + 1;
            float scale = (size * 0.82f) / Mathf.Max(bw, bh);
            int dstW = Mathf.RoundToInt(bw * scale), dstH = Mathf.RoundToInt(bh * scale);
            int offX = (size - dstW) / 2, offY = (size - dstH) / 2;

            var outPix = new Color[size * size];
            for (int y = 0; y < dstH; y++)
            {
                float grad = Mathf.Lerp(0.88f, 1.06f, (float)y / Mathf.Max(1, dstH));
                int sy = Mathf.Clamp(minY + Mathf.FloorToInt(y / scale), 0, size - 1);
                for (int x = 0; x < dstW; x++)
                {
                    int sx = Mathf.Clamp(minX + Mathf.FloorToInt(x / scale), 0, size - 1);
                    Color c = pix[sy * size + sx];
                    if (c.a > 0.1f) { c.r = Mathf.Clamp01(c.r * grad); c.g = Mathf.Clamp01(c.g * grad); c.b = Mathf.Clamp01(c.b * grad); outPix[(offY + y) * size + (offX + x)] = c; }
                }
            }

            var outlined = (Color[])outPix.Clone();
            Color edgeCol = new Color(0.36f, 0.20f, 0.11f, 0.70f);
            for (int y = 2; y < size - 2; y++)
                for (int x = 2; x < size - 2; x++)
                {
                    if (outPix[y * size + x].a > 0.15f) continue;
                    bool near = outPix[(y + 2) * size + x].a > 0.3f || outPix[(y - 2) * size + x].a > 0.3f || outPix[y * size + (x + 2)].a > 0.3f || outPix[y * size + (x - 2)].a > 0.3f;
                    if (near) outlined[y * size + x] = edgeCol;
                }

            var res = new Texture2D(size, size, TextureFormat.RGBA32, false);
            res.SetPixels(outlined);
            res.Apply();
            return res;
        }
    }
}
#endif
