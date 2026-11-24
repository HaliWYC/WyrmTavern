using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Miscellaneous/Miscellaneous Item")]
    public sealed class MiscellaneousDefinitionDataSO : ItemDefinitionDataSO
    {
        public override ItemBranch Branch => ItemBranch.Miscellaneous;
    }
}
