using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Credential and Relic/Letter or Deed")]
    public sealed class LetterAndDeedDefinitionDataSO : ItemDefinitionDataSO
    {
        public override ItemBranch Branch => ItemBranch.LetterAndDeed;

        // Link a quest only after quest data is defined. A specific handoff can match the original InstanceId.
    }
}
