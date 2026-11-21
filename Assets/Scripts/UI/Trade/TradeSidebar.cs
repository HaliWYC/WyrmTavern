using UnityEngine;
using UnityEngine.UI;

namespace WyrmTavern.FerryLanding
{
    internal sealed class TradeSidebar
    {
        private static readonly Rect DoorBounds = new Rect(13f, 421f, 87f, 25f);
        private static readonly Color ButtonText = new Color32(251, 225, 170, 255);
        private static readonly Color DisabledButton = new Color32(163, 155, 143, 255);
        private static readonly Color FallbackWood = new Color32(73, 44, 24, 255);
        private const int LabelSize = 12;

        private readonly Texture2D normalTexture;
        private readonly Texture2D hoverTexture;
        private readonly Texture2D pressedTexture;
        private readonly RawImage plate;
        private readonly Text label;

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

            plate = new GameObject("Door Button", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            plate.rectTransform.SetParent(root, false);
            plate.rectTransform.anchorMin = new Vector2(DoorBounds.xMin / designSize.x, 1f - DoorBounds.yMax / designSize.y);
            plate.rectTransform.anchorMax = new Vector2(DoorBounds.xMax / designSize.x, 1f - DoorBounds.yMin / designSize.y);
            plate.rectTransform.offsetMin = plate.rectTransform.offsetMax = Vector2.zero;
            plate.texture = normalTexture;
            plate.raycastTarget = false;

            label = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(Shadow)).GetComponent<Text>();
            label.rectTransform.SetParent(plate.rectTransform, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.text = "打开街门";
            label.font = font;
            label.fontSize = LabelSize;
            label.color = ButtonText;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;

            var shadow = label.GetComponent<Shadow>();
            shadow.effectColor = new Color32(26, 14, 8, 224);
            shadow.effectDistance = new Vector2(0f, -1f);
        }

        public void Fit(float scale) => label.fontSize = Mathf.Max(1, Mathf.RoundToInt(LabelSize * scale));

        public bool IsOver(Vector2 point) => DoorBounds.Contains(point);

        public void Refresh(Vector2 point, bool pointerInFrame, bool pointerDown, bool arriving, bool doorOpen)
        {
            label.text = doorOpen ? "关闭街门" : "打开街门";
            bool hovered = !arriving && pointerInFrame && IsOver(point);
            plate.texture = hovered ? (pointerDown ? pressedTexture : hoverTexture) : normalTexture;
            plate.color = arriving ? DisabledButton : normalTexture ? Color.white : FallbackWood;
            label.color = arriving ? DisabledButton : ButtonText;
        }
    }
}
