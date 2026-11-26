using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WyrmTavern.Characters;

namespace WyrmTavern.UI
{
    [DisallowMultipleComponent]
    public sealed class CharacterMenuView : MonoBehaviour
    {
        private static readonly string[] Pages = { "角色", "专精", "背包", "招式与魔法", "任务", "地图", "设置" };
        private static readonly Color Ink = new Color32(58, 41, 29, 255);

        private RectTransform pageBody;
        private MenuSkinDataSO skin;
        private CharacterSheetView sheet;
        private Text gold;
        private Image watermark;
        private Font font;
        private readonly Image[] selectionPlates = new Image[Pages.Length];
        private readonly Text[] tabLabels = new Text[Pages.Length];
        private int selected;

        public static CharacterMenuView Create(Transform owner, Action close, Font fallbackFont)
        {
            var root = new GameObject("Character Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(CharacterMenuView));
            root.transform.SetParent(owner, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue - 2;
            canvas.pixelPerfect = true;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            // Retain enough logical space for all seven page names and the full character sheet.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var view = root.GetComponent<CharacterMenuView>();
            view.skin = MenuSkinDataSO.Load();
            view.font = view.skin && view.skin.InkFont ? view.skin.InkFont : fallbackFont;
            view.Build(close);
            root.SetActive(false);
            return view;
        }

        private void Build(Action close)
        {
            var root = (RectTransform)transform;
            var page = AddFace("Parchment background", root, "parchment-background", false);
            Stretch(page.rectTransform, 0, 0, 0, 0);
            page.raycastTarget = true;
            watermark = AddFace("Tavern watermark", root, "tavern-crest", false);
            watermark.enabled = watermark.sprite != null;
            watermark.preserveAspect = true;
            watermark.rectTransform.anchorMin = watermark.rectTransform.anchorMax = new Vector2(.5f, .5f);
            watermark.rectTransform.sizeDelta = new Vector2(550, 550);

            var header = AddFace("Menu navigation", root, "navigation-band", true).rectTransform;
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = Vector2.one;
            header.pivot = new Vector2(.5f, 1f);
            header.sizeDelta = new Vector2(0, 104);
            var balance = AddFace("Money", header, "resource-plate", true).rectTransform;
            balance.anchorMin = balance.anchorMax = balance.pivot = new Vector2(0, .5f);
            balance.anchoredPosition = new Vector2(32, 0);
            balance.sizeDelta = new Vector2(202, 62);
            var coin = AddFace("Coin", balance, "Icons/coin", false);
            coin.enabled = coin.sprite != null;
            coin.preserveAspect = true;
            coin.rectTransform.anchorMin = coin.rectTransform.anchorMax = new Vector2(0, .5f);
            coin.rectTransform.anchoredPosition = new Vector2(32, 0);
            coin.rectTransform.sizeDelta = new Vector2(28, 28);
            gold = AddLabel("Gold", balance, "", 28);
            Stretch(gold.rectTransform, 51, 4, 12, 4);
            gold.resizeTextForBestFit = true;
            gold.resizeTextMinSize = 17;
            gold.resizeTextMaxSize = 28;

            RectTransform pages = AddRect("Pages", header);
            Stretch(pages, 260, 16, 112, 16);
            var layout = pages.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = true;
            layout.childForceExpandWidth = false;
            for (int index = 0; index < Pages.Length; index++)
            {
                int pageIndex = index;
                if (index == 4)
                {
                    var space = AddRect("Page group spacing", pages).gameObject.AddComponent<LayoutElement>();
                    space.flexibleWidth = .38f;
                }
                var plate = AddFace(Pages[index], pages, "navigation-selected", true);
                plate.gameObject.AddComponent<LayoutElement>().flexibleWidth = index == 3 ? 1.5f : 1f;
                selectionPlates[index] = plate;
                var label = AddLabel("Title", plate.rectTransform, Pages[index], 33);
                tabLabels[index] = label;
                AddButton(plate, () => SelectPage(pageIndex));
            }
            var exit = AddFace("Close menu", header, "resource-plate", true);
            exit.rectTransform.anchorMin = exit.rectTransform.anchorMax = exit.rectTransform.pivot = new Vector2(1f, .5f);
            exit.rectTransform.anchoredPosition = new Vector2(-27, 0);
            exit.rectTransform.sizeDelta = new Vector2(61, 54);
            AddLabel("Close", exit.rectTransform, "×", 33);
            AddButton(exit, close);
            pageBody = AddRect("Menu page", root);
            Stretch(pageBody, 36, 130, 36, 34);
        }

        internal void ShowCharacter(CharacterDetails character, int balance)
        {
            gameObject.SetActive(true);
            var portrait = skin ? skin.GetSprite("portrait-arthur") : null;
            if (!sheet) sheet = CharacterSheetView.Create(pageBody, character, font, portrait);
            else sheet.Refresh(character, portrait);
            SetGold(balance);
            SelectPage(0);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        internal void SetGold(int balance) => gold.text = $"{balance.ToString("N0", CultureInfo.InvariantCulture)} 金币";
        internal void Cycle(int direction) => SelectPage((Pages.Length + selected + direction) % Pages.Length);

        private void SelectPage(int index)
        {
            selected = index;
            watermark.color = new Color(1f, 1f, 1f, index == 0 ? .15f : .31f);
            for (int i = 0; i < Pages.Length; i++)
            {
                bool active = i == index;
                selectionPlates[i].color = active ? Color.white : Color.clear;
                tabLabels[i].color = active ? new Color32(49, 32, 18, 255) : Ink;
                tabLabels[i].fontSize = active ? 37 : 30;
            }
            if (sheet) sheet.gameObject.SetActive(index == 0);
        }

        private Image AddFace(string label, Transform parent, string key, bool sliced)
        {
            var face = AddRect(label, parent).gameObject.AddComponent<Image>();
            face.sprite = skin ? skin.GetSprite(key) : null;
            face.raycastTarget = false;
            if (sliced && face.sprite) face.type = Image.Type.Sliced;
            if (!face.sprite) face.color = new Color32(232, 213, 172, 255);
            return face;
        }

        private Text AddLabel(string objectName, Transform parent, string value, int size)
        {
            var label = AddRect(objectName, parent).gameObject.AddComponent<Text>();
            Stretch(label.rectTransform, 0, 0, 0, 0);
            label.font = font;
            if (skin && skin.InkMaterial) label.material = skin.InkMaterial;
            label.fontSize = size;
            label.text = value;
            label.color = Ink;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        private static void AddButton(Image face, Action clicked)
        {
            face.raycastTarget = true;
            face.canvasRenderer.cullTransparentMesh = false;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => clicked());
        }

        private static RectTransform AddRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect, int left, int top, int right, int bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
