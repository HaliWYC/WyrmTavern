using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Credential and Relic/Demon Fragment")]
    public sealed class DemonFragmentDefinitionDataSO : ItemDefinitionDataSO
    {
        // Legacy prototype identifier. Preserve serialized references until core IDs are assigned.
        [SerializeField] private string pillarId;

        public string PillarId => pillarId;
        public override ItemBranch Branch => ItemBranch.Relic;

        // Planned world state (v2.5 §8.6): destroying a core disables the effects of all its
        // fragments, including socketed and traded ones. The items persist. A new drop alone
        // does not supersede a previous fragment.
    }
}
