using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WyrmTavern.Items;

namespace WyrmTavern.UI
{
    [DisallowMultipleComponent]
    public sealed class ItemTooltipTarget : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler, IPointerClickHandler
    {
        private ItemDetails item;
        private int quarterTurns;

        public static void Bind(Graphic graphic, ItemDetails item, int quarterTurns = 0)
        {
            if (item == null) return;
            if (!graphic.TryGetComponent<ItemTooltipTarget>(out var target))
                target = graphic.gameObject.AddComponent<ItemTooltipTarget>();
            target.item = item;
            target.quarterTurns = quarterTurns;
            graphic.raycastTarget = true;
        }

        public void OnPointerEnter(PointerEventData e) => Point(e);
        public void OnPointerMove(PointerEventData e) => Point(e);

        private void Point(PointerEventData e)
        {
            if (e.dragging || e.button != PointerEventData.InputButton.Left) return;
            ItemTooltipView.Show(this, item, e.position, quarterTurns: quarterTurns);
        }

        public void OnPointerExit(PointerEventData e) => ItemTooltipView.Hide(this);

        public void OnPointerClick(PointerEventData e)
        {
            if (!e.dragging && e.button == PointerEventData.InputButton.Right)
                ItemAppraisalPrompt.Open(this, item);
        }

        private void OnDisable() => ItemTooltipView.Hide(this);
    }
}
