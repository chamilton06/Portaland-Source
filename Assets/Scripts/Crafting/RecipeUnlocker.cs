using System.Collections.Generic;
using UnityEngine;

// pick up every ingredient once = recipe unlocks
public class RecipeUnlocker : MonoBehaviour
{
    public JournalUI journal;
    public Inventory inventory;
    public RecipeCard card;

    void OnEnable()
    {
        if (inventory != null) inventory.ItemAdded += OnItemAdded;
    }

    void OnDisable()
    {
        if (inventory != null) inventory.ItemAdded -= OnItemAdded;
    }

    void OnItemAdded(Item item, int amount)
    {
        // only the first time we ever get it
        if (item == null || !RunState.foundItems.Add(item)) return;
        if (journal == null || journal.database == null) return;

        List<Recipe> stillLocked = new List<Recipe>();
        foreach (JournalEntry entry in journal.database.entries)
        {
            Recipe recipe = entry as Recipe;
            if (recipe == null || IsUnlocked(recipe) || !Uses(recipe, item)) continue;

            if (FoundAll(recipe))
            {
                Unlock(recipe);
            }
            else
            {
                stillLocked.Add(recipe);
                journal.MarkNew(recipe);   // new clue on its page
            }
        }

        // one card, no matter how many recipes use it
        if (card != null && stillLocked.Count > 0) card.ShowFound(item, stillLocked);
    }

    public void Unlock(Recipe recipe)
    {
        if (recipe == null || IsUnlocked(recipe)) return;
        RunState.unlockedRecipes.Add(recipe);
        journal.DiscoverEntry(recipe, false);   // NEW! tag, no toast
        if (card != null) card.ShowUnlocked(recipe);
    }

    public static bool IsUnlocked(Recipe recipe)
    {
        return recipe.startsUnlocked || RunState.unlockedRecipes.Contains(recipe);
    }

    // found at least one ingredient
    public static bool HasClue(JournalEntry entry)
    {
        Recipe recipe = entry as Recipe;
        if (recipe == null) return false;

        foreach (Recipe.Ingredient ingredient in recipe.ingredients)
        {
            if (RunState.foundItems.Contains(ingredient.item)) return true;
        }
        return false;
    }

    static bool Uses(Recipe recipe, Item item)
    {
        foreach (Recipe.Ingredient ingredient in recipe.ingredients)
        {
            if (ingredient.item == item) return true;
        }
        return false;
    }

    static bool FoundAll(Recipe recipe)
    {
        foreach (Recipe.Ingredient ingredient in recipe.ingredients)
        {
            if (!RunState.foundItems.Contains(ingredient.item)) return false;
        }
        return true;
    }
}