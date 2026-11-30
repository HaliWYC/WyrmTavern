using UnityEngine;
using UnityEngine.UI;

namespace WyrmTavern.FerryLanding
{
    internal sealed class TradeSidebar
    {
        private static readonly Rect DoorBounds = new Rect(13f, 421f, 87f, 25f);
        private static readonly Rect HallBounds = new Rect(13f, 391f, 87f, 25f);
        private static readonly Color ButtonText = new Color32(251, 225, 170, 255);
        private static readonly Color DisabledButton = new Color32(163, 155, 143, 255);
        private static readonly Color FallbackWood = new Color32(73, 44, 24, 255);
        private const int LabelSize = 12;

        private readonly Texture2D normalTexture, hoverTexture, pressedTexture;
        private readonly RawImage plate, hallPlate;
        private readonly Text label, hallLabel;

        public bool ChoosingDestination { get; set; }

        public TradeSidebar(RectTransform frame, Vector2 designSize, Font font, Texture2D normal,
            Texture2D hover, Texture2D pressed)
        {
            normalTexture = normal;
            hoverTexture = hover ? hover : normal;
            pressedTexture = pressed ? pressed : hoverTexture;

            var root = new GameObject("Trade Controls", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(frame, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            (plate, label) = CreateButton("Door Button", DoorBounds, root, designSize, font);
            (hallPlate, hallLabel) = CreateButton("Hall Destination", HallBounds, root, designSize, font);
            hallLabel.text = "入厅喝酒";
            hallPlate.gameObject.SetActive(false);
        }

        private (RawImage, Text) CreateButton(string name, Rect bounds, RectTransform parent, Vector2 designSize, Font font)
        {
            var wood = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            wood.rectTransform.SetParent(parent, false);
            wood.rectTransform.anchorMin = new Vector2(bounds.xMin / designSize.x, 1f - bounds.yMax / designSize.y);
            wood.rectTransform.anchorMax = new Vector2(bounds.xMax / designSize.x, 1f - bounds.yMin / designSize.y);
            wood.rectTransform.offsetMin = wood.rectTransform.offsetMax = Vector2.zero;
            wood.texture = normalTexture;
            wood.raycastTarget = false;
            var text = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(Shadow)).GetComponent<Text>();
            text.rectTransform.SetParent(wood.rectTransform, false);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.font = font;
            text.fontSize = LabelSize;
            text.color = ButtonText;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            var shadow = text.GetComponent<Shadow>();
            shadow.effectColor = new Color32(26, 14, 8, 224);
            shadow.effectDistance = new Vector2(0f, -1f);
            return (wood, text);
        }

        public void Fit(float scale) => label.fontSize = hallLabel.fontSize = Mathf.Max(1, Mathf.RoundToInt(LabelSize * scale));

        public bool IsHallChoice(Vector2 point) => ChoosingDestination && HallBounds.Contains(point);

        public bool IsOver(Vector2 point) => DoorBounds.Contains(point) || IsHallChoice(point);

        public void Refresh(Vector2 point, bool pointerInFrame, bool pointerDown, bool busy, string caption)
        {
            label.text = ChoosingDestination ? "离店" : caption;
            hallPlate.gameObject.SetActive(ChoosingDestination);
            Paint(plate, label, !busy && pointerInFrame && DoorBounds.Contains(point), pointerDown, busy);
            if (ChoosingDestination)
                Paint(hallPlate, hallLabel, pointerInFrame && HallBounds.Contains(point), pointerDown, false);
        }

        private void Paint(RawImage wood, Text text, bool hovered, bool down, bool busy)
        {
            wood.texture = hovered ? (down ? pressedTexture : hoverTexture) : normalTexture;
            wood.color = busy ? DisabledButton : normalTexture ? Color.white : FallbackWood;
            text.color = busy ? DisabledButton : ButtonText;
        }
    }
}
