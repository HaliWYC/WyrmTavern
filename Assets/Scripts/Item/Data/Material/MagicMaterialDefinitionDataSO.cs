using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Material/Magic Material")]
    public sealed class MagicMaterialDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField] private string demonClanId;

        public override ItemBranch Branch => ItemBranch.MagicMaterial;
        public string DemonClanId => demonClanId;

        // Leave the clan ID empty for ordinary magic materials. A clan-specific recipe will check this ID.
    }
}
