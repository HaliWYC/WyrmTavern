using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Equipment/Ammunition/Arrow")]
    public sealed class ArrowDefinitionDataSO : ItemDefinitionDataSO
    {
        public override ItemBranch Branch => ItemBranch.Ammunition;

        protected override ItemDetails CreateDetails() => new ArrowItemDetails(this);
    }
}
