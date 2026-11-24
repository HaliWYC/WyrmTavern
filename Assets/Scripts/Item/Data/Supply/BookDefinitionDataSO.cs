using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Supply/Book")]
    public sealed class BookDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField, Min(1)] private int maxDurability = 100;
        [SerializeField, Range(0, 100)] private int defaultCompleteness = 100;

        public override ItemBranch Branch => ItemBranch.Book;
        public int MaxDurability => Mathf.Max(1, maxDurability);
        public int DefaultCompleteness => Mathf.Clamp(defaultCompleteness, 0, 100);

        protected override ItemDetails CreateDetails() => new BookDetails(this);

        // The learning system will supply the knowledge taught and its prerequisites.
    }
}
