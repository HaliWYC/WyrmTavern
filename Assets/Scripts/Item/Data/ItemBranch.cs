namespace WyrmTavern.Items
{
    public enum ItemCategory
    {
        Equipment,
        Supply,
        Material,
        Tool,
        Miscellaneous,
        CredentialAndRelic
    }

    public enum ItemBranch
    {
        Weapon = 0,
        Armor = 1,
        Shield = 2,
        Accessory = 3,
        Quiver = 4,
        // Keep the value previously serialized for arrows.
        Ammunition = 14,
        FoodAndDrink = 10,
        Potion = 11,
        CastScroll = 12,
        Book = 13,
        AnimalMaterial = 20,
        PlantMaterial = 21,
        Ore = 22,
        IntermediateMaterial = 23,
        MagicMaterial = 24,
        AppraisalTool = 30,
        GatheringAndHuntingTool = 31,
        CraftingAndMaintenanceTool = 32,
        ServingContainer = 33,
        Miscellaneous = 40,
        Decoration = 41,
        StorageContainer = 42,
        KeyAndPass = 50,
        LetterAndDeed = 51,
        Relic = 52
    }
}
