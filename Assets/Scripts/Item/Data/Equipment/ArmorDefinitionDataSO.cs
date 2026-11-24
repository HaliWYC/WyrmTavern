using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Equipment/Armor")]
    public sealed class ArmorDefinitionDataSO : EquipmentDefinitionDataSO
    {
        [SerializeField] private ArmorSlot equipSlot;
        [SerializeField] private ArmorWeightClass weightClass;
        [SerializeField] private ProtectionValues protection;

        public override ItemBranch Branch => ItemBranch.Armor;
        public ArmorSlot EquipSlot => equipSlot;
        public ArmorWeightClass WeightClass => weightClass;
        public ProtectionValues Protection => protection;

        protected override ItemDetails CreateDetails() => new ArmorItemDetails(this);

        // 现阶段保护穿戴部位。护具的独立部件接入后，再关联额外覆盖区域与局部损毁。
        // TODO: 人物面板接入后，轻甲和重甲通过装备效果修正速度，中甲沿用原速度。
    }
}
