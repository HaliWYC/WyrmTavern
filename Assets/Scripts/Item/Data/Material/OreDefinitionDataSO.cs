using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Material/Ore")]
    public sealed class OreDefinitionDataSO : ItemDefinitionDataSO
    {
        public override ItemBranch Branch => ItemBranch.Ore;

        protected override ItemDetails CreateDetails() => new OreDetails(this);
    }
}
