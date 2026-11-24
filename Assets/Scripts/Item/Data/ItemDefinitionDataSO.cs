using UnityEngine;

namespace WyrmTavern.Items
{
    public abstract class ItemDefinitionDataSO : ScriptableObject
    {
        [SerializeField] private string definitionId;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite sprite;
        [SerializeField] private Vector2Int gridSize = Vector2Int.one;
        [SerializeField, Min(0)] private int basePrice;
        [SerializeField] private bool tradeRestricted;

        public string DefinitionId => definitionId;
        public string DisplayName => displayName;
        public Sprite Sprite => sprite;
        public Vector2Int GridSize => Vector2Int.Max(Vector2Int.one, gridSize);
        public int BasePrice => Mathf.Max(0, basePrice);
        public bool CanTrade => !tradeRestricted;
        public abstract ItemBranch Branch { get; }
        public ItemCategory Category => Branch switch
        {
            ItemBranch.Weapon or ItemBranch.Armor or ItemBranch.Shield or ItemBranch.Accessory =>
                ItemCategory.Equipment,
            ItemBranch.FoodAndDrink or ItemBranch.Potion or ItemBranch.CastScroll or ItemBranch.Book =>
                ItemCategory.Supply,
            ItemBranch.AnimalMaterial or ItemBranch.PlantMaterial or ItemBranch.Ore or
                ItemBranch.IntermediateMaterial or ItemBranch.MagicMaterial => ItemCategory.Material,
            ItemBranch.AppraisalTool or ItemBranch.GatheringAndHuntingTool or
                ItemBranch.CraftingAndMaintenanceTool or ItemBranch.ServingContainer => ItemCategory.Tool,
            ItemBranch.Miscellaneous or ItemBranch.Decoration or ItemBranch.StorageContainer =>
                ItemCategory.Miscellaneous,
            ItemBranch.KeyAndPass or ItemBranch.LetterAndDeed or ItemBranch.Relic =>
                ItemCategory.CredentialAndRelic,
            _ => throw new System.ArgumentOutOfRangeException(nameof(Branch), Branch, null)
        };

        public ItemDetails CreateItem(int quality = 50)
        {
            var item = CreateDetails();
            item.Initialize(quality);
            return item;
        }

        protected virtual ItemDetails CreateDetails() => new StandardItemDetails(this);
    }
}
