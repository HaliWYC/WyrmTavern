using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Equipment/Quiver")]
    public sealed class QuiverDefinitionDataSO : EquipmentDefinitionDataSO
    {
        [SerializeField, Min(1)] private int capacity = 24;

        public int Capacity => Mathf.Max(1, capacity);
        public override ItemBranch Branch => ItemBranch.Quiver;

        protected override ItemDetails CreateDetails() => new QuiverItemDetails(this);
    }
}
