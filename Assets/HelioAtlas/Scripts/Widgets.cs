// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace HelioAtlas
{
    internal sealed class Widgets
    {
        public readonly Color Ink = Rgb(0xF5F5F5);
        public readonly Color Muted = Rgb(0xBDBDBD);
        public readonly Color Warm = Rgb(0xFFC583);
        public readonly Color Accent = Rgb(0xFFE2B5);
        public readonly Color Empty = Color.clear;
        public readonly Color Line = Rgb(0xFFFFFF, .096f);
        public readonly Color Card = Rgb(0x080808, .76f);
        private readonly List<(Image panel, float difference)> panels = new List<(Image, float)>();
        private readonly TMP_FontAsset[] fonts;
        public int Opacity { get; private set; } = 85;

        public void ChangeOpacity(int change)
        {
            Opacity = Mathf.Clamp(Opacity + change, 65, 100);
            foreach (var (panel, difference) in panels)
            {
                Color color = panel.color;
                color.a = Mathf.Clamp01(Opacity * .01f + difference);
                panel.color = color;
            }
        }
        private readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        public readonly RectTransform Root;
        private readonly Canvas canvas;
        public float Scale => canvas.scaleFactor;
        public float Width => Screen.width / Scale;
        public float Height => Screen.height / Scale;
        public readonly List<Control> Controls = new List<Control>();

        internal sealed class Control
        {
            public RectTransform Box;
            public Image Background;
            public TMP_Text Title;
            public Image Symbol;
            public Color Normal;
            public Color Foreground;
            public Action OnPress;
            public bool Selected;

            public void Paint(Widgets ui, bool hover)
            {
                Background.color = hover ? Rgb(0x434343,.86f) : Selected ? Rgb(0x333333,.94f) : Normal;
                Color text = hover ? Color.white : Selected ? ui.Accent : Foreground;
                if (Symbol)
                {
                    Symbol.color = text;
                }
                if (Title)
                {
                    Title.color = text;
                }
            }
        }

        public Widgets(Transform parent)
        {
            var go = new GameObject("Interface", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(parent, false);
            Root = Box(go.GetComponent<RectTransform>(), "Observatory", 0, 0, 0, 0);
            Root.anchorMin = Vector2.zero;
            Root.anchorMax = Vector2.one;
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Resize();
            fonts = new[] { Font("Regular"), Font("Medium"), Font("SemiBold") };
        }

        public void Resize()
        {
            canvas.scaleFactor = Mathf.Min(Screen.width / 1440f, Screen.height / 1080f);
        }

        private static TMP_FontAsset Font(string weight)
        {
            var font = Resources.Load<Font>("Atlas/Fonts/Pretendard-" + weight);
            var sdf = TMP_FontAsset.CreateFontAsset(font, 56, 6, GlyphRenderMode.SDFAA, 2048, 2048);
            sdf.name = "Pretendard " + weight;
            sdf.TryAddCharacters("0123456789.,: UTC년월일시분초");
            return sdf;
        }

        public static Color Rgb(int hex, float opacity = 1)
        {
            return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, opacity);
        }

        public Sprite Icon(string key)
        {
            if (!icons.TryGetValue(key, out var sprite))
            {
                var texture = Resources.Load<Texture2D>("Atlas/UI/" + key);
                var border = key == "plate" || key == "outline" ? Vector4.one * 24 : Vector4.zero;
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f,
                    100, 0, SpriteMeshType.FullRect, border);
                sprite.name = key;
                icons.Add(key, sprite);
            }
            return sprite;
        }

        public static void Move(RectTransform rect, float x, float y)
        {
            rect.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
        }

        public RectTransform Box(RectTransform parent, string key, float x, float y, float w, float h)
        {
            var rect = new GameObject(key, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.pivot = rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.sizeDelta = new Vector2(w, h);
            Move(rect, x, y);
            return rect;
        }

        private Image Paint(RectTransform rect, Color color, string icon = "")
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (!string.IsNullOrEmpty(icon))
            {
                image.sprite = Icon(icon);
                if (icon == "plate" || icon == "outline")
                {
                    image.type = Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier = 2;
                }
            }
            return image;
        }

        public Image Mark(RectTransform p, string icon, float x, float y, float size, Color color)
        {
            return Paint(Box(p, icon, x, y, size, size), color, icon);
        }

        public void Portrait(Control button, int id)
        {
            var sprite = Sprite.Create(Icon("Portraits").texture,
                new Rect(id % 6 * 128, id / 6 * 128, 128, 128), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            var image = Paint(Box(button.Box, "Portrait", 7, 4, 43, 43), Color.white);
            image.sprite = sprite;
            Move(button.Title.rectTransform, 57, 0);
            button.Title.rectTransform.sizeDelta -= Vector2.right * 62;
            button.Title.alignment = TextAlignmentOptions.MidlineLeft;
        }

        public void Rule(RectTransform p, float x, float y, float w, float h = 1)
        {
            Paint(Box(p, "Rule", x, y, w, h), Line);
        }

        public RectTransform Panel(RectTransform p, string key, float x, float y, float w, float h, Color color)
        {
            var root = Box(p, key, x, y, w, h);
            var panel = Paint(root, color, "plate");
            panels.Add((panel, color.a - .85f));
            Paint(Box(root, "Hairline", 0, 0, w, h), Rgb(0xFFFFFF,.06f), "outline");
            return root;
        }

        public TMP_Text Text(RectTransform p, string content, float x, float y, float w, float h,
            float size, Color color, int weight = 0, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var rect = Box(p, string.IsNullOrEmpty(content) ? "Label" : content, x, y, w, h);
            rect.gameObject.SetActive(false);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = fonts[weight];
            text.text = content;
            text.color = color;
            text.fontSize = size;
            text.alignment = align;
            text.raycastTarget = false;
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            rect.gameObject.SetActive(true);
            return text;
        }

        public Control Button(RectTransform p, string icon, string title, float x, float y, float w, float h,
            Action action, int size = 19, bool filled = false, bool left = false)
        {
            var normal = filled ? Rgb(0x1A1A1A, .87f) : Empty;
            var rect = Box(p, title.Length > 0 ? title : icon, x, y, w, h);
            var c = new Control
            {
                Box = rect,
                Background = Paint(rect, normal, "plate"),
                Normal = normal,
                Foreground = Ink,
                OnPress = action
            };
            bool word = title.Length > 0;
            bool symbol = icon.Length > 0;
            if (symbol)
            {
                float sz = Mathf.Min(23, h * .5f);
                c.Symbol = Mark(rect, icon, word ? 14 : (w - sz) / 2, (h - sz) / 2, sz, Ink);
            }
            if (word)
            {
                float offset = symbol ? 47 : left ? 16 : 0;
                c.Title = Text(rect, title, offset, 0, w - offset, h, size, Ink, 1,
                    left || symbol ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline);
            }
            Controls.Add(c);
            return c;
        }
    }
}
