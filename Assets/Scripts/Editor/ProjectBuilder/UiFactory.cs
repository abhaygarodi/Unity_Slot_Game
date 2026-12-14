using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>Sprites for the four (or three) visual states of a sprite-swap button.</summary>
    internal sealed class ButtonSprites
    {
        public ButtonSprites(Sprite normal, Sprite highlighted, Sprite pressed, Sprite disabled)
        {
            Normal = normal;
            Highlighted = highlighted;
            Pressed = pressed;
            Disabled = disabled;
        }

        public Sprite Normal { get; }

        public Sprite Highlighted { get; }

        public Sprite Pressed { get; }

        public Sprite Disabled { get; }
    }

    /// <summary>Text styling shared by the builder: font asset plus material presets.</summary>
    internal sealed class TextStyles
    {
        public TextStyles(TMP_FontAsset font, Material outlined, Material title)
        {
            Font = font;
            Outlined = outlined;
            Title = title;
        }

        public TMP_FontAsset Font { get; }

        /// <summary>Dark outline for readable labels on busy backgrounds.</summary>
        public Material Outlined { get; }

        /// <summary>Heavier outline plus drop shadow for headlines.</summary>
        public Material Title { get; }
    }

    /// <summary>
    /// Small helpers for creating uGUI objects from code with consistent defaults.
    /// Positions are in canvas units relative to the parent's centre unless stated otherwise.
    /// </summary>
    internal static class UiFactory
    {
        public static readonly Color Gold = new Color(1f, 0.83f, 0.36f);
        public static readonly Color SoftWhite = new Color(0.96f, 0.95f, 1f);
        public static readonly Color MeterGreen = new Color(0.6f, 1f, 0.55f);

        private static int UiLayer => LayerMask.NameToLayer("UI");

        public static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var gameObject = new GameObject(name, typeof(RectTransform)) { layer = UiLayer };
            var rect = (RectTransform)gameObject.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform CreateStretched(string name, Transform parent)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.zero);
            Stretch(rect);
            return rect;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>Anchors a rect to a point of its parent (e.g. (0, 0.5) = left middle).</summary>
        public static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
        }

        public static Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size, bool raycastTarget = false)
        {
            RectTransform rect = CreateRect(name, parent, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = raycastTarget;
            return image;
        }

        /// <summary>Solid-colour rectangle (no sprite).</summary>
        public static Image CreateBlock(string name, Transform parent, Color colour, Vector2 position, Vector2 size, bool raycastTarget = false)
        {
            Image image = CreateImage(name, parent, null, position, size, raycastTarget);
            image.color = colour;
            return image;
        }

        public static Image CreateSlicedImage(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size, float borderScale)
        {
            Image image = CreateImage(name, parent, sprite, position, size);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f / borderScale; // > 1 border scale = thicker frame
            return image;
        }

        public static TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            TextStyles styles,
            string content,
            float fontSize,
            Color colour,
            Vector2 position,
            Vector2 size,
            Material material = null,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            RectTransform rect = CreateRect(name, parent, position, size);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = styles.Font;
            text.fontSharedMaterial = material != null ? material : styles.Outlined;
            text.text = content;
            text.fontSize = fontSize;
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = Mathf.Max(10f, fontSize * 0.45f);
            text.fontStyle = FontStyles.Bold;
            text.color = colour;
            text.alignment = alignment;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Button CreateSpriteSwapButton(string name, Transform parent, ButtonSprites sprites, Vector2 position, Vector2 size)
        {
            Image image = CreateImage(name, parent, sprites.Normal, position, size, raycastTarget: true);
            image.preserveAspect = true;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = sprites.Highlighted,
                pressedSprite = sprites.Pressed,
                selectedSprite = sprites.Normal,
                disabledSprite = sprites.Disabled != null ? sprites.Disabled : sprites.Normal,
            };
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }
    }
}
