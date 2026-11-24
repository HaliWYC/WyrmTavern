using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Credential and Relic/Demon Fragment")]
    public sealed class DemonFragmentDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField] private string pillarId;

        public string PillarId => pillarId;
        public override ItemBranch Branch => ItemBranch.Relic;

        // The world record will replace a pillar's active fragment ID only when its successor is slain
        // and drops a new fragment. The same record decides whether it acts as a magic material,
        // qualifies for pillar crafting and grants its buff. Expired fragments keep their original ID.
    }
}
