using UnityEngine;

namespace WyrmTavern.Items
{
    public abstract class DurableToolDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField, Min(1)] private int maxDurability = 100;

        public int MaxDurability => Mathf.Max(1, maxDurability);

        protected override ItemDetails CreateDetails() => new ToolDetails(this);
    }
}
