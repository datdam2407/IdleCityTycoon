using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace IdleCityTycoon.Views
{
    public class MapDragSafeClick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Action OnCleanClick;
        private Vector2 _downPos;

        public void OnPointerDown(PointerEventData eventData) => _downPos = eventData.position;

        public void OnPointerUp(PointerEventData eventData)
        {
            if (Vector2.Distance(_downPos, eventData.position) < 22f)
                OnCleanClick?.Invoke();
        }
    }

    public static class ZoneSpriteHelper
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite GetZoneSprite(string zoneKey, Color floorCol, Color wallCol, Color accentCol)
        {
            if (Cache.TryGetValue(zoneKey, out var cached) && cached != null) return cached;

            var loaded = Resources.Load<Sprite>("Sprites/" + zoneKey);
            if (loaded != null) { Cache[zoneKey] = loaded; return loaded; }

            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    bool tileAlt = ((x / 16) + (y / 16)) % 2 == 0;
                    Color c = tileAlt ? floorCol : floorCol * 0.92f;
                    c.a = 1f;

                    if (y > 106) c = wallCol;
                    else if (y > 102) c = wallCol * 0.72f;
                    else if (x < 6 || x > 121 || y < 6) c = wallCol * 0.80f;

                    tex.SetPixel(x, y, c);
                }
            }

            DrawZoneArt(tex, zoneKey, accentCol);
            tex.Apply();

            var sp = Sprite.Create(tex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f));
            Cache[zoneKey] = sp;
            return sp;
        }

        private static void DrawZoneArt(Texture2D tex, string key, Color accent)
        {
            Color dark = new Color(0.16f, 0.17f, 0.22f, 1f);
            Color light = new Color(0.95f, 0.95f, 0.96f, 1f);

            if (key.Contains("coffee"))
            {
                FillRect(tex, 18, 68, 92, 22, accent);
                FillRect(tex, 26, 26, 26, 26, light);
                FillRect(tex, 74, 26, 26, 26, light);
            }
            else if (key.Contains("sushi"))
            {
                FillRect(tex, 16, 62, 96, 26, accent);
                FillRect(tex, 24, 70, 80, 10, light);
                for (int i = 0; i < 4; i++) FillRect(tex, 20 + i * 24, 28, 16, 16, dark);
            }
            else if (key.Contains("restaurant"))
            {
                FillRect(tex, 18, 72, 92, 22, accent);
                FillRect(tex, 22, 22, 34, 30, light);
                FillRect(tex, 72, 22, 34, 30, light);
            }
            else if (key.Contains("office"))
            {
                FillRect(tex, 22, 66, 36, 22, accent);
                FillRect(tex, 70, 66, 36, 22, accent);
                FillRect(tex, 22, 24, 36, 22, accent);
                FillRect(tex, 70, 24, 36, 22, accent);
            }
            else if (key.Contains("house"))
            {
                FillRect(tex, 30, 32, 68, 44, new Color(0.58f, 0.25f, 0.48f, 1f));
                FillRect(tex, 26, 72, 76, 20, accent);
                FillRect(tex, 48, 42, 32, 18, light);
            }
            else
            {
                FillRect(tex, 20, 26, 88, 56, new Color(0.24f, 0.44f, 0.62f, 1f));
                FillRect(tex, 32, 42, 64, 26, accent);
                FillRect(tex, 42, 60, 44, 14, light);
                FillRect(tex, 38, 34, 14, 12, dark);
                FillRect(tex, 76, 34, 14, 12, dark);
            }
        }

        private static void FillRect(Texture2D tex, int x0, int y0, int w, int h, Color c)
        {
            for (int y = y0; y < y0 + h && y < 128; y++)
                for (int x = x0; x < x0 + w && x < 128; x++)
                    if (x >= 0 && y >= 0) tex.SetPixel(x, y, c);
        }
    }
}
