using UnityEngine;

namespace WyrmTavern.Items
{
    public enum BiologicalMaterialKind
    {
        Animal,
        Plant
    }

    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Material/Biological Material")]
    public sealed class BiologicalMaterialDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField] private BiologicalMaterialKind materialKind;
        [SerializeField] private string part;

        public override ItemBranch Branch => materialKind == BiologicalMaterialKind.Plant
            ? ItemBranch.PlantMaterial
            : ItemBranch.AnimalMaterial;
        public BiologicalMaterialKind MaterialKind => materialKind;
        public string Part => part;

        protected override ItemDetails CreateDetails() => new BiologicalMaterialDetails(this);
    }
}
