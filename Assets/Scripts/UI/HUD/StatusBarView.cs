using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace WyrmTavern.UI
{
    [DisallowMultipleComponent]
    public sealed class StatusBarView : MonoBehaviour
    {
        private const float LogicalHeight = 56f;
        private const float OuterInset = 14f;
        private const float ReadoutHeight = 44f;
        private const int ReadoutSidePadding = 26;
        private const float IconSize = 23f;
        private const int ReadoutFontSize = 21;
        private static readonly Vector4 PlateBorders = new Vector4(24f, 10f, 24f, 10f);
        private static readonly Color Parchment = new Color32(239, 224, 191, 255);
        private static readonly Color GoldInk = new Color32(245, 204, 122, 255);
        private static readonly Color Bronze = new Color32(124, 88, 53, 255);

        private Canvas canvas;
        private RawImage band;
        private Font displayFont;
        private bool ownsFont;
        private Text dateText;
        private Text timeText;
        private Text goldText;
        private RectTransform calendarRow;
        private RectTransform treasuryRow;
        private RectTransform menuButton;
        private Sprite calendarFrame;
        private Sprite treasuryFrame;
        private int lastWidth = -1;

        private static float Scale => Mathf.Lerp(.72f, 1f, Mathf.InverseLerp(640f, 1280f, Screen.width));
        public static int Height => Mathf.RoundToInt(LogicalHeight * Scale);
        internal Font DisplayFont => displayFont;
        public event Action MenuRequested;

        public static StatusBarView Create(Transform parent, Texture2D band, Texture2D calendarPlate,
            Texture2D treasuryPlate, Texture2D icons)
        {
            var panel = new GameObject("Status Bar", typeof(Canvas), typeof(GraphicRaycaster), typeof(StatusBarView));
            panel.transform.SetParent(parent, false);
            var view = panel.GetComponent<StatusBarView>();
            view.Build(band, calendarPlate, treasuryPlate, icons);
            return view;
        }

        public void Refresh(int day, string phaseLabel, int gold)
        {
            dateText.text = $"第 {day} 天";
            timeText.text = phaseLabel;
            goldText.text = $"{gold.ToString("N0", CultureInfo.InvariantCulture)} 金币";
            FitReadouts();
        }

        private void Build(Texture2D bandTexture, Texture2D calendarPlate, Texture2D treasuryPlate, Texture2D icons)
        {
            canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            canvas.pixelPerfect = true;

            displayFont = Font.CreateDynamicFontFromOSFont(
                new[] { "PingFang SC", "Microsoft YaHei", "Noto Sans CJK SC", "Hiragino Sans GB", "Arial Unicode MS" }, ReadoutFontSize);
            ownsFont = displayFont != null;
            if (!displayFont) displayFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            band = CreateChild<RawImage>("Band", transform);
            band.texture = bandTexture;
            var bandRect = band.rectTransform;
            bandRect.anchorMin = new Vector2(0f, 1f);
            bandRect.anchorMax = Vector2.one;
            bandRect.pivot = new Vector2(.5f, 1f);
            bandRect.sizeDelta = new Vector2(0f, LogicalHeight);
            bandRect.anchoredPosition = Vector2.zero;

            calendarRow = CreateRow("Calendar", bandRect, false);
            calendarFrame = AddPlate(calendarRow, calendarPlate);
            AddIcon("Date icon", calendarRow, icons, 0);
            dateText = AddText("Date", calendarRow, Parchment);
            var divider = CreateChild<Image>("Date separator", calendarRow);
            divider.color = Bronze;
            var dividerSize = divider.gameObject.AddComponent<LayoutElement>();
            dividerSize.preferredWidth = 1f;
            dividerSize.preferredHeight = 20f;
            AddIcon("Time icon", calendarRow, icons, 1);
            timeText = AddText("Time", calendarRow, Parchment);

            treasuryRow = CreateRow("Treasury", bandRect, true);
            treasuryFrame = AddPlate(treasuryRow, treasuryPlate);
            AddIcon("Coin icon", treasuryRow, icons, 2);
            goldText = AddText("Gold", treasuryRow, GoldInk);
            var menuFace = CreateChild<Image>("Character menu", bandRect);
            menuButton = menuFace.rectTransform;
            menuButton.anchorMin = menuButton.anchorMax = menuButton.pivot = new Vector2(0f, .5f);
            menuButton.sizeDelta = new Vector2(82f, ReadoutHeight);
            menuFace.sprite = calendarFrame;
            menuFace.type = Image.Type.Sliced;
            menuFace.raycastTarget = true;
            var openMenu = menuFace.gameObject.AddComponent<Button>();
            openMenu.targetGraphic = menuFace;
            openMenu.navigation = new Navigation { mode = Navigation.Mode.None };
            openMenu.onClick.AddListener(() => MenuRequested?.Invoke());
            var menuText = AddText("角色", menuButton, Parchment);
            menuText.text = "角色";
            menuText.alignment = TextAnchor.MiddleCenter;
            menuText.rectTransform.anchorMin = Vector2.zero;
            menuText.rectTransform.anchorMax = Vector2.one;
            menuText.rectTransform.offsetMin = menuText.rectTransform.offsetMax = Vector2.zero;
            FitToScreen();
        }

        private void Update() => FitToScreen();

        private void FitToScreen()
        {
            if (lastWidth == Screen.width) return;
            lastWidth = Screen.width;
            float scale = Scale;
            canvas.scaleFactor = scale;
            if (band.texture) band.uvRect = new Rect(0f, 0f, Screen.width / (scale * band.texture.width), 1f);
            FitReadouts();
        }

        private void FitReadouts()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(calendarRow);
            LayoutRebuilder.ForceRebuildLayoutImmediate(treasuryRow);
            float requiredWidth = calendarRow.rect.width + treasuryRow.rect.width + menuButton.rect.width + 8f;
            float availableWidth = Screen.width / canvas.scaleFactor - 2f * OuterInset - 8f;
            float fit = Mathf.Clamp01(availableWidth / requiredWidth);
            menuButton.localScale = calendarRow.localScale = treasuryRow.localScale = new Vector3(fit, fit, 1f);
            menuButton.anchoredPosition = new Vector2(OuterInset + (calendarRow.rect.width + 8f) * fit, 0f);
        }

        private static RectTransform CreateRow(string label, Transform parent, bool right)
        {
            var group = new GameObject(label, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            var rect = (RectTransform)group.transform;
            rect.SetParent(parent, false);
            var edge = new Vector2(right ? 1f : 0f, .5f);
            rect.anchorMin = rect.anchorMax = rect.pivot = edge;
            rect.anchoredPosition = new Vector2(right ? -OuterInset : OuterInset, 0f);
            rect.sizeDelta = new Vector2(0f, ReadoutHeight);

            var layout = group.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.padding = new RectOffset(ReadoutSidePadding, ReadoutSidePadding, 0, 0);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            group.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            return rect;
        }

        private static Sprite AddPlate(Transform row, Texture2D texture)
        {
            if (!texture) return null;
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, PlateBorders, false);
            sprite.name = texture.name;
            var plate = CreateChild<Image>("Riveted trim", row);
            plate.sprite = sprite;
            plate.type = Image.Type.Sliced;
            plate.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            plate.rectTransform.anchorMin = Vector2.zero;
            plate.rectTransform.anchorMax = Vector2.one;
            plate.rectTransform.offsetMin = plate.rectTransform.offsetMax = Vector2.zero;
            return sprite;
        }

        private Text AddText(string label, Transform row, Color color)
        {
            var text = CreateChild<Text>(label, row);
            text.font = displayFont;
            text.fontSize = ReadoutFontSize;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        private static void AddIcon(string label, Transform row, Texture2D icons, int column)
        {
            var icon = CreateChild<RawImage>(label, row);
            icon.texture = icons;
            icon.uvRect = new Rect(column / 3f, 0f, 1f / 3f, 1f);
            var size = icon.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = size.preferredHeight = IconSize;
        }

        private static T CreateChild<T>(string label, Transform parent) where T : Graphic
        {
            var graphic = new GameObject(label, typeof(RectTransform), typeof(T)).GetComponent<T>();
            graphic.transform.SetParent(parent, false);
            graphic.raycastTarget = false;
            return graphic;
        }

        private void OnDestroy()
        {
            if (calendarFrame) Destroy(calendarFrame);
            if (treasuryFrame) Destroy(treasuryFrame);
            if (ownsFont && displayFont) Destroy(displayFont);
        }
    }
}
