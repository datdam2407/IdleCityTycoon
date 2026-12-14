using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IdleCityTycoon.Views
{
    public static class UIThemeFactory
    {
        public static readonly Color Cream = new Color(1.00f, 0.96f, 0.89f);
        public static readonly Color CreamWarm = new Color(0.98f, 0.91f, 0.80f);
        public static readonly Color CreamDark = new Color(0.93f, 0.84f, 0.70f);
        public static readonly Color CaramelBorder = new Color(0.79f, 0.54f, 0.32f);
        public static readonly Color BrownDark = new Color(0.36f, 0.20f, 0.11f);
        public static readonly Color BrownMid = new Color(0.55f, 0.34f, 0.20f);
        public static readonly Color RibbonPink = new Color(0.93f, 0.42f, 0.60f);
        public static readonly Color RibbonPinkDark = new Color(0.76f, 0.27f, 0.45f);
        public static readonly Color MintGreen = new Color(0.37f, 0.82f, 0.60f);
        public static readonly Color MintDark = new Color(0.22f, 0.64f, 0.44f);
        public static readonly Color Gold = new Color(0.97f, 0.72f, 0.20f);
        public static readonly Color Coral = new Color(0.94f, 0.48f, 0.48f);
        public static readonly Color SkyBlue = new Color(0.38f, 0.72f, 0.92f);
        public static readonly Color GrayBtn = new Color(0.74f, 0.72f, 0.69f);

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite GetRoundedSprite(int radius = 18, bool bevel = false)
        {
            string key = "rnd_" + radius + "_" + (bevel ? "b" : "f");
            if (Cache.TryGetValue(key, out var s)) return s;

            int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float r = Mathf.Clamp(radius, 2, sz / 2 - 2);

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (sz - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (sz - 1 - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - dist + 0.7f);
                    float shade = 1f;
                    if (bevel && a > 0.1f)
                    {
                        if (y < 9) shade = 0.80f;
                        else if (y > sz - 10) shade = 1.12f;
                    }
                    tex.SetPixel(x, y, new Color(shade, shade, shade, a));
                }
            }
            tex.Apply();
            int b = Mathf.Clamp(radius + 2, 4, 28);
            s = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            Cache[key] = s;
            return s;
        }

        public static Sprite GetDashedSlotSprite()
        {
            const string key = "dashed_slot";
            if (Cache.TryGetValue(key, out var s)) return s;
            int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    bool edge = x < 4 || x > sz - 5 || y < 4 || y > sz - 5;
                    bool dash = ((x + y) / 8) % 2 == 0;
                    if (edge && dash) tex.SetPixel(x, y, new Color(0.37f, 0.82f, 0.60f, 0.95f));
                    else if (!edge) tex.SetPixel(x, y, new Color(1f, 0.96f, 0.86f, 0.45f));
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
            Cache[key] = s;
            return s;
        }

        public static Sprite GetPlusPlotSprite()
        {
            const string key = "plus_plot";
            if (Cache.TryGetValue(key, out var s)) return s;
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) tex.SetPixel(x, y, Color.clear);
            Fill(tex, 6, 6, 52, 52, new Color(0.95f, 0.92f, 0.82f, 0.95f));
            Fill(tex, 8, 8, 48, 48, new Color(1.00f, 0.98f, 0.92f, 1f));
            Fill(tex, 25, 14, 14, 36, new Color(0.35f, 0.76f, 0.25f, 1f));
            Fill(tex, 14, 25, 36, 14, new Color(0.35f, 0.76f, 0.25f, 1f));
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
            Cache[key] = s;
            return s;
        }

        public static GameObject CreateCard(Transform parent, string name, Color color, int radius = 18, bool bevel = false, bool shadow = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = GetRoundedSprite(radius, bevel);
            img.type = Image.Type.Sliced;
            img.color = color;
            if (shadow)
            {
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0.28f, 0.16f, 0.08f, 0.28f);
                sh.effectDistance = new Vector2(0f, -5f);
            }
            return go;
        }

        public static GameObject CreateFramedPanel(Transform parent, string name, Color fill, Color border, int radius = 22, float borderWidth = 5f)
        {
            var outer = CreateCard(parent, name, border, radius, false, true);
            var inner = CreateCard(outer.transform, "InnerBg", fill, Mathf.Max(8, radius - 4), false, false);
            inner.GetComponent<Image>().raycastTarget = false;
            var le = inner.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            var rt = inner.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(borderWidth, borderWidth);
            rt.offsetMax = new Vector2(-borderWidth, -borderWidth);
            return outer;
        }

        public static GameObject CreatePinkRibbon(Transform parent, string title, Font font, int fontSize = 30, Action onPrev = null, Action onNext = null, Action onClose = null)
        {
            var row = new GameObject("RibbonHeader", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            ConfigureHorizontal(row, new RectOffset(8, 8, 6, 6), 10, false, true);
            AddLayout(row, minH: 74, flexH: 0);

            if (onPrev != null)
            {
                var prev = CreateStyledButton(row.transform, "◀", Gold, font, 26, onPrev, 14);
                AddLayout(prev.gameObject, minW: 64);
            }

            var ribbon = CreateCard(row.transform, "RibbonBar", RibbonPink, 16, true, true);
            AddLayout(ribbon, flexW: 1);
            var txt = CreateText(ribbon.transform, title, font, fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            txt.name = "RibbonTitle";
            var sh = txt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.45f, 0.10f, 0.22f, 0.7f); sh.effectDistance = new Vector2(0f, -2f);
            Stretch(txt.rectTransform, 6f);

            if (onNext != null)
            {
                var next = CreateStyledButton(row.transform, "▶", Gold, font, 26, onNext, 14);
                AddLayout(next.gameObject, minW: 64);
            }
            if (onClose != null)
            {
                var cls = CreateStyledButton(row.transform, "✕", Coral, font, 26, onClose, 16);
                AddLayout(cls.gameObject, minW: 64);
            }
            return row;
        }

        public static Button CreateStyledButton(Transform parent, string label, Color color, Font font, int fontSize, Action onClick, int radius = 18, Color? textColor = null)
        {
            var go = CreateCard(parent, "Btn_" + label, color, radius, true, true);
            var btn = go.AddComponent<Button>();
            var t = CreateText(go.transform, label, font, fontSize, FontStyle.Bold, textColor ?? Color.white, TextAnchor.MiddleCenter);
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.15f, 0.10f, 0.05f, 0.45f); sh.effectDistance = new Vector2(0f, -2f);
            Stretch(t.rectTransform, 6f);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        public static Sprite GetIconSprite(string iconKey)
        {
            string key = "ico_" + iconKey;
            if (Cache.TryGetValue(key, out var s)) return s;

            var loaded = Resources.Load<Sprite>("Sprites/" + iconKey);
            if (loaded != null) { Cache[key] = loaded; return loaded; }

            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) tex.SetPixel(x, y, Color.clear);

            if (iconKey == "cash")
            {
                Fill(tex, 3, 7, 26, 18, new Color(0.18f, 0.64f, 0.28f, 1f));
                Fill(tex, 5, 9, 22, 14, new Color(0.45f, 0.88f, 0.44f, 1f));
                Fill(tex, 12, 12, 8, 8, new Color(0.18f, 0.64f, 0.28f, 1f));
            }
            else if (iconKey == "gem")
            {
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    int dx = Mathf.Abs(x - 16);
                    if (y >= 4 && y <= 26 && dx <= (y < 18 ? (y - 3) : (28 - y) * 2))
                        tex.SetPixel(x, y, y > 18 ? new Color(1f, 0.56f, 0.84f, 1f) : new Color(0.90f, 0.22f, 0.64f, 1f));
                }
            }
            else if (iconKey == "coin")
            {
                FillCircle(tex, 16, 16, 12, new Color(0.88f, 0.58f, 0.10f, 1f));
                FillCircle(tex, 16, 16, 9, new Color(1.00f, 0.82f, 0.24f, 1f));
                Fill(tex, 14, 11, 4, 10, new Color(0.84f, 0.52f, 0.08f, 1f));
            }
            else if (iconKey == "bulb")
            {
                FillCircle(tex, 16, 19, 9, new Color(1.00f, 0.86f, 0.28f, 1f));
                FillCircle(tex, 14, 21, 3, new Color(1.00f, 0.98f, 0.78f, 1f));
                Fill(tex, 12, 6, 8, 6, new Color(0.66f, 0.66f, 0.70f, 1f));
            }
            else if (iconKey == "video")
            {
                Fill(tex, 3, 6, 26, 20, new Color(0.86f, 0.30f, 0.26f, 1f));
                Fill(tex, 5, 8, 22, 16, Color.white);
                Fill(tex, 13, 11, 8, 10, new Color(0.92f, 0.34f, 0.24f, 1f));
            }
            else if (iconKey == "gear")
            {
                FillCircle(tex, 16, 16, 11, BrownMid);
                Fill(tex, 13, 2, 6, 28, BrownMid); Fill(tex, 2, 13, 28, 6, BrownMid);
                FillCircle(tex, 16, 16, 5, Cream);
            }
            else
            {
                FillCircle(tex, 16, 16, 11, Gold);
                FillCircle(tex, 16, 16, 6, Cream);
            }

            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
            Cache[key] = s;
            return s;
        }

        public static Sprite GetFurnitureSprite(string upgradeId)
        {
            string key = "furn_" + upgradeId;
            if (Cache.TryGetValue(key, out var s)) return s;
            var loaded = Resources.Load<Sprite>("Sprites/" + upgradeId);
            if (loaded != null) { Cache[key] = loaded; return loaded; }

            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) tex.SetPixel(x, y, Color.clear);

            Color wood = new Color(0.62f, 0.40f, 0.24f, 1f), dark = new Color(0.22f, 0.18f, 0.20f, 1f);
            if (upgradeId.Contains("sofa"))
            {
                Fill(tex, 6, 8, 52, 16, new Color(0.92f, 0.56f, 0.68f, 0.75f));
                Fill(tex, 8, 22, 48, 24, RibbonPink);
                Fill(tex, 16, 26, 12, 10, Gold); Fill(tex, 36, 26, 12, 10, Gold);
                Fill(tex, 18, 10, 28, 10, wood);
            }
            else if (upgradeId.Contains("tv"))
            {
                Fill(tex, 8, 12, 48, 14, wood); Fill(tex, 26, 26, 12, 6, dark);
                Fill(tex, 10, 32, 44, 24, dark); Fill(tex, 13, 35, 38, 18, SkyBlue);
            }
            else if (upgradeId.Contains("bed"))
            {
                Fill(tex, 8, 10, 48, 44, BrownMid); Fill(tex, 12, 14, 40, 34, Cream);
                Fill(tex, 12, 14, 40, 22, MintGreen); Fill(tex, 12, 32, 40, 5, Gold);
            }
            else if (upgradeId.Contains("kitchen"))
            {
                Fill(tex, 6, 14, 52, 26, Cream); Fill(tex, 6, 36, 52, 8, CaramelBorder);
                Fill(tex, 12, 38, 14, 5, dark); Fill(tex, 34, 38, 14, 5, SkyBlue);
            }
            else if (upgradeId.Contains("desk"))
            {
                Fill(tex, 8, 16, 48, 22, wood); Fill(tex, 20, 34, 24, 18, dark);
                Fill(tex, 23, 37, 18, 12, MintGreen); Fill(tex, 22, 6, 20, 10, RibbonPink);
            }
            else
            {
                Fill(tex, 18, 10, 28, 16, CaramelBorder); Fill(tex, 14, 24, 36, 18, MintDark);
                Fill(tex, 20, 36, 24, 18, MintGreen); Fill(tex, 46, 14, 6, 36, Gold);
            }
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
            Cache[key] = s;
            return s;
        }

        public static Text CreateText(Transform p, string content, Font font, int sz, FontStyle st, Color c, TextAnchor al = TextAnchor.MiddleLeft)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(p, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.text = content; t.fontSize = sz; t.fontStyle = st; t.color = c; t.alignment = al;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }

        public static VerticalLayoutGroup ConfigureVertical(GameObject go, RectOffset pad, float sp, bool expH)
        {
            var l = go.AddComponent<VerticalLayoutGroup>();
            l.padding = pad; l.spacing = sp; l.childControlWidth = true; l.childControlHeight = true; l.childForceExpandWidth = true; l.childForceExpandHeight = expH;
            return l;
        }

        public static HorizontalLayoutGroup ConfigureHorizontal(GameObject go, RectOffset pad, float sp, bool expW, bool expH)
        {
            var l = go.AddComponent<HorizontalLayoutGroup>();
            l.padding = pad; l.spacing = sp; l.childControlWidth = true; l.childControlHeight = true; l.childForceExpandWidth = expW; l.childForceExpandHeight = expH;
            return l;
        }

        public static void AddLayout(GameObject go, float minW = -1, float minH = -1, float flexW = -1, float flexH = -1)
        {
            var le = go.AddComponent<LayoutElement>();
            if (minW >= 0) { le.minWidth = minW; le.preferredWidth = minW; }
            if (minH >= 0) { le.minHeight = minH; le.preferredHeight = minH; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            if (flexH >= 0) le.flexibleHeight = flexH;
        }

        public static void SetAnchor(GameObject go, float x0, float y0, float x1, float y1)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        public static void Stretch(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad);
        }

        public static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        private static void Fill(Texture2D tex, int x0, int y0, int w, int h, Color c)
        {
            for (int y = y0; y < y0 + h && y < tex.height; y++)
                for (int x = x0; x < x0 + w && x < tex.width; x++)
                    if (x >= 0 && y >= 0) tex.SetPixel(x, y, c);
        }

        private static void FillCircle(Texture2D tex, int cx, int cy, int r, Color c)
        {
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                    if (x >= 0 && y >= 0 && x < tex.width && y < tex.height && (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                        tex.SetPixel(x, y, c);
        }
    }

    public class PixelFXController
    {
        private class Particle { public RectTransform Rt; public Image Img; public Vector2 Vel; public float Life, MaxLife; }
        private class PopAnim { public Transform Tr; public float T; }

        private readonly Transform _fxRoot;
        private readonly List<Particle> _particles = new List<Particle>();
        private readonly List<PopAnim> _pops = new List<PopAnim>();

        public PixelFXController(Transform fxRoot) => _fxRoot = fxRoot;

        public void SpawnBurst(Vector2 anchoredPos, Color c1, Color c2, int count = 18)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Px", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_fxRoot, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = anchoredPos;
                float sz = UnityEngine.Random.Range(10f, 18f);
                rt.sizeDelta = new Vector2(sz, sz);
                var img = go.GetComponent<Image>(); img.color = (i % 2 == 0) ? c1 : c2; img.raycastTarget = false;
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(140f, 400f);
                float life = UnityEngine.Random.Range(0.45f, 0.80f);
                _particles.Add(new Particle { Rt = rt, Img = img, Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 130f), Life = life, MaxLife = life });
            }
        }

        public void PopTransform(Transform tr) { if (tr != null) _pops.Add(new PopAnim { Tr = tr, T = 0f }); }

        public void Tick(float dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i]; p.Life -= dt; p.Vel.y -= 600f * dt;
                p.Rt.anchoredPosition += p.Vel * dt; p.Rt.Rotate(0f, 0f, 220f * dt);
                var c = p.Img.color; c.a = Mathf.Clamp01(p.Life / p.MaxLife); p.Img.color = c;
                if (p.Life <= 0f) { UnityEngine.Object.Destroy(p.Rt.gameObject); _particles.RemoveAt(i); }
            }
            for (int i = _pops.Count - 1; i >= 0; i--)
            {
                var pop = _pops[i]; pop.T += dt * 4.5f;
                if (pop.Tr == null || pop.T >= 1f) { if (pop.Tr != null) pop.Tr.localScale = Vector3.one; _pops.RemoveAt(i); continue; }
                float s = 0.72f + Mathf.Sin(pop.T * Mathf.PI) * 0.36f + pop.T * 0.28f;
                pop.Tr.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
