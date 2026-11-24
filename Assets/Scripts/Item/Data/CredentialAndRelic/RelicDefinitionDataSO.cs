using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Credential and Relic/Relic")]
    public sealed class RelicDefinitionDataSO : ItemDefinitionDataSO
    {
        public override ItemBranch Branch => ItemBranch.Relic;
    }
}
