using UnityEngine;

namespace WyrmTavern.Items
{
    public abstract class EquipmentDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField, Min(1)] private int maxDurability = 100;

        public int MaxDurability => Mathf.Max(1, maxDurability);

        // TODO: 鉴定系统接入后，按款式配置可检查的位置、材质及对应的贴图。
        // TODO: 装备系统接入后，为确有使用条件的款式配置条件及佩戴效果。
    }
}
