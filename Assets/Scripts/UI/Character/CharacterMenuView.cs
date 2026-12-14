using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WyrmTavern.Characters;
using WyrmTavern.UI.Map;

namespace WyrmTavern.UI
{
    [DisallowMultipleComponent]
    public sealed class CharacterMenuView : MonoBehaviour
    {
        private static readonly string[] Pages = { "角色", "专精", "背包", "招式与魔法", "任务", "地图", "设置" };
        private static readonly Color Ink = new Color32(58, 41, 29, 255);
        private const float DegreesPerTab = 21f;
        private const int MapPageIndex = 5;

        private RectTransform pageBody;
        private MenuSkinDataSO skin;
        private CharacterDetails character;
        private CharacterSheetView sheet;
        private SpecializationPageView specializationPage;
        private BackpackPageView backpackPage;
        private WorldMapPageView worldMap;
        private Sprite portrait;
        private int memberIndex;
        private Text gold;
        private Image watermark;
        private Font font;
        private readonly Image[] selectionPlates = new Image[Pages.Length];
        private readonly CanvasGroup[] tabGroups = new CanvasGroup[Pages.Length];
        private RectTransform ring;
        private int selected;
        private float ringPosition;
        private int ringTarget;
        private float ringVelocity;
        private float lastRingWidth = -1;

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

            ring = AddRect("Pages", header);
            Stretch(ring, 246, 4, 246, 4);
            for (int index = 0; index < Pages.Length; index++)
            {
                int pageIndex = index;
                var plate = AddFace(Pages[index], ring, "navigation-selected", true);
                plate.rectTransform.sizeDelta = new Vector2(246, 65);
                selectionPlates[index] = plate;
                tabGroups[index] = plate.gameObject.AddComponent<CanvasGroup>();
                AddLabel("Title", plate.rectTransform, Pages[index], 36);
                AddButton(plate, () => SelectPage(Mathf.RoundToInt(ringPosition + RingDistance(pageIndex, ringPosition))));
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

        internal bool IsMapSelected => selected == MapPageIndex;

        internal void SelectMap() => SelectPage(ringTarget + Mathf.RoundToInt(RingDistance(MapPageIndex, ringTarget)));

        internal void ShowCharacter(CharacterDetails currentCharacter, int balance, Sprite memberPortrait = null, bool openMap = false)
        {
            character = currentCharacter;
            memberIndex = 0;
            portrait = memberPortrait;
            gameObject.SetActive(true);
            SetGold(balance);
            ringPosition = openMap ? MapPageIndex : 0;
            ringVelocity = 0;
            SelectPage((int)ringPosition, true);
            DrawRing();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        internal void SetGold(int balance) => gold.text = $"{balance.ToString("N0", CultureInfo.InvariantCulture)} 金币";
        internal void Cycle(int direction) => SelectPage(ringTarget + direction);

        internal void RefreshBackpack()
        {
            if (backpackPage && backpackPage.isActiveAndEnabled)
                backpackPage.Refresh(character, portrait);
        }

        private void CycleBackpackMember(int direction)
        {
            var members = GameManager.Instance.BackpackSession.Members;
            if (members.Count < 2) return;
            memberIndex = (memberIndex + direction + members.Count) % members.Count;
            var member = members[memberIndex];
            character = member.Character;
            portrait = member.Portrait;
            SelectPage(ringTarget, true);
        }

        private void SelectPage(int target, bool refresh = false)
        {
            ringTarget = target;
            int previous = selected;
            selected = (target % Pages.Length + Pages.Length) % Pages.Length;
            if (selected == previous && !refresh) return;
            if (sheet) sheet.gameObject.SetActive(selected == 0);
            if (specializationPage) specializationPage.gameObject.SetActive(selected == 1);
            if (backpackPage) backpackPage.gameObject.SetActive(selected == 2);
            if (worldMap) worldMap.gameObject.SetActive(IsMapSelected);
            if (IsMapSelected) Stretch(pageBody, 0, 104, 0, 0);
            else Stretch(pageBody, 36, 130, 36, 34);
            if (selected == 0)
            {
                if (!sheet) sheet = CharacterSheetView.Create(pageBody, character, font, portrait);
                else sheet.Refresh(character, portrait);
            }
            else if (selected == 1)
            {
                if (!specializationPage) specializationPage = SpecializationPageView.Create(pageBody, character, font, portrait);
                else specializationPage.Refresh(character, portrait);
            }
            else if (selected == 2)
            {
                if (!backpackPage) backpackPage = BackpackPageView.Create(pageBody, character, font, portrait, CycleBackpackMember);
                else backpackPage.Refresh(character, portrait);
            }
            else if (IsMapSelected && !worldMap)
            {
                worldMap = WorldMapPageView.Create(pageBody, font);
            }
            watermark.enabled = watermark.sprite && selected != 1 && !IsMapSelected;
            watermark.color = new Color(1f, 1f, 1f, selected <= 2 ? .15f : .31f);
        }

        private static float RingDistance(int page, float position)
        {
            float half = Pages.Length * .5f;
            return Mathf.Repeat(page - position + half, Pages.Length) - half;
        }

        private void LateUpdate()
        {
            if (!ring) return;
            if (ringPosition == ringTarget && Mathf.Approximately(ring.rect.width, lastRingWidth)) return;
            ringPosition = Mathf.SmoothDamp(ringPosition, ringTarget, ref ringVelocity, .09f,
                Mathf.Infinity, Time.unscaledDeltaTime);
            if (Mathf.Abs(ringPosition - ringTarget) < .002f)
            {
                ringTarget = selected;
                ringPosition = selected;
                ringVelocity = 0;
            }
            DrawRing();
        }

        private void DrawRing()
        {
            lastRingWidth = ring.rect.width;
            float radius = Mathf.Min(805, lastRingWidth * .55f);
            for (int i = 0; i < Pages.Length; i++)
            {
                float distance = RingDistance(i, ringPosition);
                float steps = Mathf.Abs(distance);
                float angle = distance * DegreesPerTab;
                float depth = 1f - Mathf.Cos(angle * Mathf.Deg2Rad);
                var plate = selectionPlates[i];
                var rect = plate.rectTransform;
                rect.anchoredPosition = new Vector2(radius * Mathf.Sin(angle * Mathf.Deg2Rad), -5f + 54f * depth);
                rect.localRotation = Quaternion.Euler(0, -angle * .78f, 0);
                rect.localScale = Vector3.one * (1f - depth * .65f);
                plate.color = new Color(1, 1, 1, Mathf.Lerp(1f, .38f, Mathf.Clamp01(steps)));
                // Fade out behind the ring before a tab re-enters from the opposite edge.
                tabGroups[i].alpha = Mathf.Clamp01(1f - .115f * steps) * (1f - Mathf.SmoothStep(0, 1, steps - 2f));
                tabGroups[i].blocksRaycasts = tabGroups[i].alpha > .25f;
            }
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
