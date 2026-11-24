using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public abstract class EquipmentItemDetails : ItemDetails
    {
        [SerializeField] private DurabilityDetails durability;
        [SerializeField] private ItemDefect[] defects = Array.Empty<ItemDefect>();

        public DurabilityDetails Durability => durability;
        public IReadOnlyList<ItemDefect> Defects => defects;

        protected EquipmentItemDetails(int maxDurability)
        {
            durability = new DurabilityDetails(maxDurability);
        }

        // TODO: 鉴定系统分别记录客人描述及玩家核实的线索；缺陷始终保存在实物上。
        // TODO: 战斗和修理接入后，按实际使用、损毁和修复更新耐久与缺陷。
    }
}
