using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class WeaponItemDetails : EquipmentItemDetails
    {
        [SerializeField] private WeaponDefinitionDataSO definition;
        [SerializeField, Min(0)] private int currentCharges;

        public override ItemDefinitionDataSO Definition => definition;
        public WeaponDefinitionDataSO WeaponDefinition => definition;
        public int CurrentCharges => definition ? Mathf.Clamp(currentCharges, 0, definition.MaxCharges) : 0;

        internal static WeaponItemDetails SelectNormalAttack(WeaponItemDetails main, WeaponItemDetails off)
        {
            if (main?.WeaponDefinition && main.WeaponDefinition.HasNormalAttack) return main;
            return off?.WeaponDefinition && off.WeaponDefinition.HasNormalAttack ? off : null;
        }

        internal WeaponItemDetails(WeaponDefinitionDataSO definition) : base(definition.MaxDurability)
        {
            this.definition = definition;
            currentCharges = definition.MaxCharges;
        }

        // TODO: 效果系统接入后，三类武器都可记录附魔；附魔增加效果并保留原武器类别。
    }
}
