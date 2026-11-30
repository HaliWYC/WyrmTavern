using UnityEngine;
using UnityEngine.EventSystems;
using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.UI
{
    internal sealed class BackpackItemHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private BackpackPageView page;
        private ItemDetails item;
        private CharacterBackpack.Entry packedEntry;
        private CharacterEquipmentSlot? wornSlot;

        internal void Bind(BackpackPageView owner, ItemDetails value, CharacterBackpack.Entry entry = null,
            CharacterEquipmentSlot? slot = null)
        {
            page = owner;
            item = value;
            packedEntry = entry;
            wornSlot = slot;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            e.eligibleForClick = false;
            page.BeginDrag(item, packedEntry, wornSlot, (RectTransform)transform, e);
        }

        public void OnDrag(PointerEventData e) => page.Drag(e);
        public void OnEndDrag(PointerEventData e) => page.Drop(e);
    }
}
