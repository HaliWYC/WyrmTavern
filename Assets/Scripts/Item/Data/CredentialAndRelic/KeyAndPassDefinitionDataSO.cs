using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Credential and Relic/Key or Pass")]
    public sealed class KeyAndPassDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField] private string lockId;

        public string LockId => lockId;
        public override ItemBranch Branch => ItemBranch.KeyAndPass;

        // Door or checkpoint interactions will match LockId against their own access rules.
    }
}
