using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Equipment/Shield")]
    public sealed class ShieldDefinitionDataSO : EquipmentDefinitionDataSO
    {
        [SerializeField] private string shieldFamily;
        [SerializeField] private ProtectionValues protection;

        public override ItemBranch Branch => ItemBranch.Shield;
        public string ShieldFamily => shieldFamily;
        public WeaponGrip GripModes => WeaponGrip.OneHanded;
        public ProtectionValues Protection => protection;

        protected override ItemDetails CreateDetails() => new ShieldItemDetails(this);

    }
}
