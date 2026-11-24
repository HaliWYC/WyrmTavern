using UnityEngine;

namespace WyrmTavern.Items
{
    public enum ToolKind
    {
        Appraisal,
        GatheringAndHunting,
        CraftingAndMaintenance
    }

    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Tool/Tool")]
    public sealed class ToolDefinitionDataSO : DurableToolDefinitionDataSO
    {
        [SerializeField] private ToolKind toolKind;

        public ToolKind ToolKind => toolKind;
        public override ItemBranch Branch => toolKind switch
        {
            ToolKind.Appraisal => ItemBranch.AppraisalTool,
            ToolKind.GatheringAndHunting => ItemBranch.GatheringAndHuntingTool,
            ToolKind.CraftingAndMaintenance => ItemBranch.CraftingAndMaintenanceTool,
            _ => throw new System.ArgumentOutOfRangeException(nameof(toolKind), toolKind, null)
        };

        // Appraisal, gathering and crafting will decide which actions use this tool and when it wears.
    }
}
