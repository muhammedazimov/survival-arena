using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SurvivalArena.UI
{
    // Shared presentation primitives for the runtime-built menus and HUD.
    internal static class ArenaTheme
    {
        internal static readonly Color Background = new Color32(17, 23, 32, 255);
        internal static readonly Color Surface = new Color32(24, 30, 40, 245);
        internal static readonly Color Gold = new Color32(201, 164, 106, 255);
        internal static readonly Color Text = new Color32(232, 223, 207, 255);
        internal static readonly Color Muted = new Color32(170, 166, 157, 255);
        internal static readonly Color Health = new Color32(167, 55, 55, 255);
        internal static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        internal static RectTransform Rect(Transform parent, string name, Vector2 anchor,
            Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        internal static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = -Vector2.one * inset;
        }

        internal static Image Fill(RectTransform rect, Color color, bool raycast = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        internal static RectTransform Panel(Transform parent, string name, Vector2 anchor,
            Vector2 pivot, Vector2 position, Vector2 size)
        {
            var rect = Rect(parent, name, anchor, pivot, position, size);
            Fill(rect, new Color32(126, 103, 69, 255));
            var inner = Rect(rect, "Surface", Center, Center, Vector2.zero, Vector2.zero);
            Stretch(inner, 1.5f);
            Fill(inner, Surface);
            return inner;
        }

        internal static Text Label(Transform parent, Font font, string value, int size, Color color,
            Vector2 position, Vector2 dimensions, TextAnchor alignment = TextAnchor.MiddleCenter,
            FontStyle style = FontStyle.Normal)
        {
            var rect = Rect(parent, "Label", Center, Center, position, dimensions);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        internal static Button Button(Transform parent, Font font, string caption, float y,
            UnityAction action, bool primary = false, float width = 340f)
        {
            var border = Rect(parent, caption, Center, Center, new Vector2(0f, y), new Vector2(width, 52f));
            Fill(border, Gold);
            var inner = Rect(border, "Button Face", Center, Center, Vector2.zero, Vector2.zero);
            Stretch(inner, 1.5f);
            var image = Fill(inner, primary ? Gold : new Color32(46, 43, 38, 255), true);
            var button = inner.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.12f, 1.04f);
            colors.selectedColor = new Color(1.15f, 1.12f, 1.04f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
            button.onClick.AddListener(action);
            Label(inner, font, caption, 22, primary ? Background : Text, Vector2.zero,
                new Vector2(width - 12f, 48f), TextAnchor.MiddleCenter, FontStyle.Bold);
            return button;
        }

        internal static GameObject CanvasRoot(string name, int order)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            // Fit the entire reference layout on narrower or wider displays.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return root;
        }

        internal static void Set(Text label, string value)
        {
            if (label.text != value) label.text = value;
        }
    }
}
