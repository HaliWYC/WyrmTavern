using UnityEngine;

namespace WyrmTavern.Items
{
    public enum IntermediateMaterialKind
    {
        Other,
        Metal,
        Hide,
        Plant,
        Magic
    }

    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Material/Intermediate Material")]
    public sealed class IntermediateMaterialDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField] private IntermediateMaterialKind productKind;

        public override ItemBranch Branch => ItemBranch.IntermediateMaterial;
        public IntermediateMaterialKind ProductKind => productKind;

        // Refining and crafting will fold ingredient purity or freshness into the finished item's QualityScore.
    }
}
