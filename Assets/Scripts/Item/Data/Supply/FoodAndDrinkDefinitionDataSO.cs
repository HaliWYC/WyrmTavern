using UnityEngine;

namespace WyrmTavern.Items
{
    public enum FoodAndDrinkKind
    {
        Food,
        AlcoholicDrink,
        NonAlcoholicDrink
    }

    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Supply/Food and Drink")]
    public sealed class FoodAndDrinkDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField] private FoodAndDrinkKind kind;
        [SerializeField] private string servingUnit;
        [SerializeField] private bool perishable;

        public override ItemBranch Branch => ItemBranch.FoodAndDrink;
        public FoodAndDrinkKind Kind => kind;
        public string ServingUnit => servingUnit;
        public bool Perishable => perishable;

        public FoodAndDrinkDetails CreateBatch(int producedServings, int quality = 50)
        {
            var foodAndDrink = new FoodAndDrinkDetails(this, producedServings);
            foodAndDrink.Initialize(quality);
            return foodAndDrink;
        }

        protected override ItemDetails CreateDetails() => new FoodAndDrinkDetails(this, 1);

        // Hunger and extra consumption effects belong to the future character effect system.
        // The cooking system supplies the number of servings produced by a recipe.
    }
}
