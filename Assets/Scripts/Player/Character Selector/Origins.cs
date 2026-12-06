using UnityEngine;

public enum StartingItem { Sword, Axe, HealingPotion, Apple, Duskroot, Moonpetal, Wardleaf, Pickaxe }

// What each starting class and keepsake gives you.
// The creator shows these values and PlayerCharacterLook applies them in the game.
public static class Origins
{
    public struct Stats
    {
        public float health, stamina;
        public string description;
    }

    public static Stats For(StartingClass origin)
    {
        switch (origin)
        {
            case StartingClass.Knight:
                return new Stats { health = 120f, stamina = 90f, description = "Tough, but tires quickly." };
            case StartingClass.Ranger:
                return new Stats { health = 95f, stamina = 120f, description = "Quick and light on their feet." };
            default:
                return new Stats { health = 105f, stamina = 105f, description = "A bit of everything. Starts with two healing potions." };
        }
    }

    // Items the class starts with. PlayerCharacterLook has the actual item for each of these.
    public static (StartingItem item, int amount)[] ClassItems(StartingClass origin)
    {
        switch (origin)
        {
            case StartingClass.Wanderer: return new[] { (StartingItem.Axe, 1), (StartingItem.Pickaxe, 1), (StartingItem.HealingPotion, 1) };
            default: return new[] { (StartingItem.Axe, 1), (StartingItem.Pickaxe, 2) };
        }
    }

    // The weapon each class starts holding, and has on hotbar 1. The Wanderer used to start
    // empty-handed; Cole asked for every class to start with something in hand.
    public static StartingItem ClassWeapon(StartingClass origin) =>
        origin == StartingClass.Ranger ? StartingItem.Axe : StartingItem.Sword;

    // How much better armour works for each class. Nobody starts with armour (Cole's idea), so
    // the class decides how good you are in it instead. The Knight gets the most out of it.
    public static float ArmourMultiplier(StartingClass origin)
    {
        switch (origin)
        {
            case StartingClass.Knight: return 1.25f;
            case StartingClass.Wanderer: return 1.1f;
            default: return 1f;
        }
    }

    public static (StartingItem item, int amount)[] KeepsakeItems(Keepsake keepsake)
    {
        switch (keepsake)
        {
            case Keepsake.HealingPotions: return new[] { (StartingItem.HealingPotion, 2) };
            case Keepsake.Apples: return new[] { (StartingItem.Apple, 5) };
            case Keepsake.Herbs: return new[] { (StartingItem.Duskroot, 1), (StartingItem.Moonpetal, 1), (StartingItem.Wardleaf, 1) };
            default: return new (StartingItem, int)[0];
        }
    }

    public static string Describe(Keepsake keepsake)
    {
        switch (keepsake)
        {
            case Keepsake.HealingPotions: return "Healing potions (2)";
            case Keepsake.Apples: return "Apples (5)";
            case Keepsake.Herbs: return "Crafting herbs (3)";
            default: return "None";
        }
    }
}
