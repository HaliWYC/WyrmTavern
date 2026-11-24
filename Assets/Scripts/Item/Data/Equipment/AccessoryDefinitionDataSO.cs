using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Equipment/Accessory")]
    public sealed class AccessoryDefinitionDataSO : EquipmentDefinitionDataSO
    {
        [SerializeField] private AccessoryKind accessoryKind;
        [SerializeField] private RingEquipRule ringRule;

        public override ItemBranch Branch => ItemBranch.Accessory;
        public AccessoryKind AccessoryKind => accessoryKind;
        public RingEquipRule RingRule => accessoryKind == AccessoryKind.Ring ? ringRule : RingEquipRule.AllowStacking;

        protected override ItemDetails CreateDetails() => new AccessoryItemDetails(this);

        // TODO: 佩戴时检查戒指位。独占只影响同时佩戴，同款可持有多件。
        // TODO: 效果系统接入后，再配置只生效一枚的互斥组和各款佩戴效果。
        // TODO: 有实际内容时再考虑储能饰品或带收纳空间的腰带。
    }
}
