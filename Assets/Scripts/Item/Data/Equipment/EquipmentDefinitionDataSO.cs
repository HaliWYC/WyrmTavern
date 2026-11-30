using System;
using System.Collections.Generic;
using UnityEngine;
using WyrmTavern.Combat;

namespace WyrmTavern.Items
{
    public abstract class EquipmentDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField, Min(1)] private int maxDurability = 100;
        [SerializeField, InspectorName("关联招式"), Tooltip("信息卡展示这些行动的名称和说明。战前准备仍检查人物的学习和专精记录。")]
        private BattleActionDataSO[] relatedActions = Array.Empty<BattleActionDataSO>();

        public int MaxDurability => Mathf.Max(1, maxDurability);
        public IReadOnlyList<BattleActionDataSO> RelatedActions => relatedActions ?? Array.Empty<BattleActionDataSO>();

        // TODO: 鉴定系统接入后，按款式配置可检查的位置、材质及对应的贴图。
        // TODO: 装备系统接入后，为确有使用条件的款式配置条件及佩戴效果。
    }
}
