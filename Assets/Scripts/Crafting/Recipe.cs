using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Recipe", menuName = "Recipe")]
public class Recipe : JournalEntry
{
    [System.Serializable]
    public class Ingredient
    {
        public Item item;
        public int amount = 1;
    }

    public Item result;
    public int resultAmount = 1;
    public List<Ingredient> ingredients = new List<Ingredient>();
    [TextArea(2, 4)]
    public string hint;   // shows while its locked

    // recipes always live in the crafting tab
    void OnEnable()
    {
        tab = JournalTab.Crafting;
        if (picture == null && result != null) picture = result.icon;   // recipe page shows what it makes
    }

    // list shows the result name if no title was typed
    public override string GetDisplayTitle()
    {
        if (!RecipeUnlocker.IsUnlocked(this)) return "???";
        return string.IsNullOrEmpty(title) && result != null ? result.itemName : title;
    }

    // locked = hint + the ingredients we know so far
    public override string GetPageText()
    {
        if (RecipeUnlocker.IsUnlocked(this)) return loreText;

        string text = "<i>" + hint + "</i>\n\nIngredients:";
        foreach (Ingredient ingredient in ingredients)
        {
            text += "\n- " + (RunState.foundItems.Contains(ingredient.item) ? ingredient.item.itemName : "???");
        }
        return text;
    }
}