using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using BalanceBound.Core;

namespace BalanceBound.UI
{
    public sealed class UIWidgets
    {
        private readonly Transform root;
        private readonly Font font;
        private readonly Material material;
        private readonly Font pixelFont;
        private readonly MedievalArt art;
        public static readonly Color Ink = new Color(0.94f, 0.92f, 0.88f);
        public static readonly Color Muted = new Color(0.78f, 0.77f, 0.75f);
        public static readonly Color Teal = new Color(0.93f, 0.76f, 0.45f);
        public static readonly Color Blue = new Color(0.42f, 0.79f, 1);
        public static readonly Color Green = new Color(0.47f, 0.96f, 0.58f);

        public UIWidgets(Transform parent)
        {
            root = parent;
            font = Resources.Load<Font>("Fonts/BalanceText");
            if (font == null) font = Resources.Load<Font>("Fonts/BalancePixel");
            material = Resources.Load<Material>("BalanceBoundUI");
            pixelFont = Resources.Load<Font>("Fonts/BalancePixel");
            art = new MedievalArt();
        }

        private Image AddImage(RectTransform rect)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.material = material;
            return image;
        }

        public RectTransform Rect(string name, Vector2 position, Vector2 size, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent != null ? parent : root, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public Image Panel(string name, Vector2 position, Vector2 size, Color color, bool blocks = false)
        {
            var image = AddImage(Rect(name, position, size));
            image.color = color;
            image.raycastTarget = blocks;
            return image;
        }

        public Image Art(string sprite, Vector2 position, Vector2 size, string name = null, bool sliced = false)
        {
            var image = AddImage(Rect(name ?? sprite, position, size));
            image.sprite = art[sprite];
            image.color = Color.white;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 3;
            image.raycastTarget = false;
            return image;
        }

        public Image SpriteImage(Sprite sprite, Vector2 position, Vector2 size, string name)
        {
            var image = AddImage(Rect(name, position, size));
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            return image;
        }

        public Text PixelLabel(string text, Vector2 position, Vector2 size, int pixels = 22, Color? color = null)
        {
            var label = Label(text, position, size, pixels, color);
            if (pixelFont != null) label.font = pixelFont;
            label.fontStyle = FontStyle.Normal;
            return label;
        }

        public Text Label(string text, Vector2 position, Vector2 size, int sizeInPixels = 22, Color? color = null)
        {
            var label = Rect("Label", position, size).gameObject.AddComponent<Text>();
            label.font = font;
            label.material = material;
            label.fontSize = sizeInPixels;
            label.fontStyle = FontStyle.Normal;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.Min(sizeInPixels, Mathf.Max(13, sizeInPixels - 5));
            label.resizeTextMaxSize = sizeInPixels;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.lineSpacing = 1.15f;
            label.color = color ?? Ink;
            label.alignment = TextAnchor.MiddleCenter;
            label.text = text;
            label.raycastTarget = false;
            label.supportRichText = false;
            return label;
        }

        public Button Button(string title, Vector2 position, UnityAction action, float width = 320)
        {
            var rect = Rect(title, position, new Vector2(width, 48));
            var image = AddImage(rect);
            image.sprite = art["Button"];
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 3;
            image.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.6f, 1, 0.86f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(0.35f, 0.75f, 0.65f);
            colors.disabledColor = new Color(0.3f, 0.35f, 0.38f);
            button.colors = colors;
            button.onClick.AddListener(action);
            var label = PixelLabel(title, Vector2.zero, rect.sizeDelta, 22);
            label.resizeTextMinSize = 11;
            label.rectTransform.sizeDelta = rect.sizeDelta - new Vector2(30, 10);
            label.transform.SetParent(rect, false);
            label.rectTransform.anchoredPosition = Vector2.zero;
            var arrow = Art("Cursor", Vector2.zero, new Vector2(15, 20), "Selection pointer");
            arrow.transform.SetParent(rect, false);
            arrow.rectTransform.anchoredPosition = new Vector2(-width * 0.5f - 8, 0);
            rect.gameObject.AddComponent<MedievalButtonVisual>().Configure(button, image, arrow, label, art["Button"], art["ButtonSelected"]);
            return button;
        }

        public Slider VolumeSlider(string title, float value, float y)
        {
            Label(title, new Vector2(-240, y), new Vector2(240, 35), 20);
            var rect = Rect(title + " slider", new Vector2(145, y), new Vector2(390, 24));
            var background = AddImage(rect);
            background.color = new Color(0.12f, 0.13f, 0.17f);
            var slider = rect.gameObject.AddComponent<Slider>();
            var fillRect = Rect("Fill", Vector2.zero, Vector2.zero, rect);
            fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
            var fill = AddImage(fillRect); fill.color = Teal; fill.raycastTarget = false;
            var handleRect = Rect("Handle", Vector2.zero, new Vector2(18, 30), rect);
            var handle = AddImage(handleRect); handle.color = Ink;
            handle.sprite = art["ButtonSelected"]; handle.type = Image.Type.Sliced; handle.pixelsPerUnitMultiplier = 6;
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle;
            slider.minValue = 0; slider.maxValue = 1; slider.value = value;
            return slider;
        }

        public Image HealthBar(Vector2 position, Color color)
        {
            var track = Panel("HP track", position, new Vector2(350, 8), new Color(0.14f, 0.23f, 0.28f));
            var rect = Rect("HP fill", Vector2.zero, Vector2.zero, track.transform);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var fill = AddImage(rect);
            fill.color = color; fill.raycastTarget = false;
            return fill;
        }

        public Image Portrait(Sprite sprite, Vector2 position, Color color, float size = 132)
        {
            var image = AddImage(Rect("Player portrait", position, new Vector2(size, size)));
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }
    }
}
