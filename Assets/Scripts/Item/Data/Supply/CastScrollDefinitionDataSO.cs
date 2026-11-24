using UnityEngine;

namespace WyrmTavern.Items
{
    public enum CastScrollKind
    {
        AttackAndControl,
        ProtectionAndRescue,
        ExplorationAndAppraisal
    }

    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Supply/Cast Scroll")]
    public sealed class CastScrollDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField] private CastScrollKind kind;
        [SerializeField, Min(1)] private int initialCharges = 1;
        [SerializeField, Min(0)] private int maxDurability;

        public override ItemBranch Branch => ItemBranch.CastScroll;
        public CastScrollKind Kind => kind;
        public int InitialCharges => MaxDurability > 0 ? Mathf.Max(1, initialCharges) : 1;
        public int MaxDurability => Mathf.Max(0, maxDurability);

        protected override ItemDetails CreateDetails() => new CastScrollDetails(this);

        // Future spell integration references the shared spell and validates usage before consuming the scroll.
        // The same item quality supplies the sealed power for every eligible user.
    }
}
