using UnityEngine;
using UnityEngine.InputSystem;
using WyrmTavern.Items;

namespace WyrmTavern.UI
{
    [DisallowMultipleComponent]
    public sealed class ItemTooltipView : MonoBehaviour
    {
        private static ItemTooltipView active;
        private Component owner;
        private ItemDetails item;
        private Texture artwork;
        private int turns;
        private bool expanded;
        private Vector2 pointer;
        private Vector2 lastCanvasSize;
        private Canvas canvas;
        private MenuSkinDataSO skin;
        private ItemTooltipStyle currentStyle;
        private ItemTooltipCard panel;
        private RectTransform Card => panel.Root;

        public static void Show(Component owner, ItemDetails item, Vector2 screenPosition, Texture artwork = null, int quarterTurns = 0)
        {
            if (!owner || item == null || !owner.gameObject.activeInHierarchy) return;
            if (!CanDisplay)
            {
                Hide(owner);
                return;
            }
            if (Mouse.current?.leftButton.isPressed == true) return;
            if (active && active.owner == owner && active.item == item && active.turns == quarterTurns && active.artwork == artwork)
            {
                active.pointer = screenPosition;
                return;
            }

            var parent = owner.GetComponentInParent<Canvas>();
            if (!parent) return;
            var root = parent.rootCanvas;
            if (!root.TryGetComponent<ItemTooltipView>(out var view))
                view = root.gameObject.AddComponent<ItemTooltipView>();
            if (active && active != view) active.Clear();
            active = view;
            if (view.panel == null)
            {
                view.canvas = root;
                view.skin = MenuSkinDataSO.Load();
                view.panel = new ItemTooltipCard((RectTransform)root.transform, view.skin);
            }
            view.owner = owner;
            view.item = item;
            view.artwork = artwork;
            view.turns = quarterTurns;
            view.pointer = screenPosition;
            view.Card.SetAsLastSibling();
            view.Card.gameObject.SetActive(true);
            view.Refresh();
        }

        public static void Hide(Component owner)
        {
            if (active && active.owner == owner) active.Clear();
        }

        private void Clear()
        {
            if (active == this) active = null;
            owner = null;
            item = null;
            artwork = null;
            if (panel != null && Card) Card.gameObject.SetActive(false);
        }

        private void OnDisable() => Clear();

        private static bool ShiftHeld => Keyboard.current?.shiftKey.isPressed == true;
        private static bool CanDisplay => !ItemAppraisalPrompt.BlocksInput && (Application.isFocused || Application.isBatchMode);

        private void LateUpdate()
        {
            if (item == null) return;
            if (!owner || !owner.gameObject.activeInHierarchy || !CanDisplay)
            {
                Clear();
                return;
            }
            if (Mouse.current?.leftButton.isPressed == true)
            {
                if (Card.gameObject.activeSelf) Card.gameObject.SetActive(false);
                return;
            }
            if (!Card.gameObject.activeSelf)
            {
                Card.gameObject.SetActive(true);
                Refresh();
                return;
            }
            if (expanded != ShiftHeld || currentStyle != skin.TooltipStyle || lastCanvasSize != ((RectTransform)canvas.transform).rect.size) Refresh();
            else Position();
        }

        private void Refresh()
        {
            expanded = ShiftHeld;
            var content = ItemTooltipContent.Build(item, expanded, turns);
            currentStyle = skin.TooltipStyle;
            panel.SetContent(item, artwork, content);
            lastCanvasSize = ((RectTransform)canvas.transform).rect.size;
            float scale = Mathf.Clamp(Mathf.Min(lastCanvasSize.x / 1920f, lastCanvasSize.y / 1080f), .8f, 1.6f);
            float availableWidth = Mathf.Max(1, lastCanvasSize.x - 16) / scale;
            float availableHeight = Mathf.Max(1, lastCanvasSize.y - 16) / scale;
            float width = Mathf.Min(panel.PreferredWidth(expanded), availableWidth);
            float height = panel.Layout(width);
            if (height > availableHeight && availableWidth > width)
            {
                width = Mathf.Min(availableWidth, width * 1.5f);
                height = panel.Layout(width);
            }
            Card.sizeDelta = new Vector2(width, height);
            Card.localScale = Vector3.one * (scale * Mathf.Min(1f, availableHeight / height));
            Position();
        }

        private void Position()
        {
            var root = (RectTransform)canvas.transform;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, pointer, camera, out var point)) return;
            point -= root.rect.min;
            var size = Card.sizeDelta * Card.localScale.x;
            float gap = 16 * Card.localScale.x;
            float x = point.x + gap;
            if (x + size.x + 8 > lastCanvasSize.x) x = point.x - gap - size.x;
            float y = point.y - gap;
            if (y - size.y < 8) y = point.y + gap + size.y;
            Card.anchoredPosition = new Vector2(Mathf.Clamp(x, 8, lastCanvasSize.x - size.x - 8),
                Mathf.Clamp(y, size.y + 8, lastCanvasSize.y - 8));
        }
    }
}
