using System.Collections.Generic;
using UnityEngine;

// stuff that survives portals + dying, wiped on new game
public static class RunState
{
    public static readonly HashSet<JournalEntry> foundPages = new HashSet<JournalEntry>();
    public static readonly HashSet<Item> foundItems = new HashSet<Item>();
    public static readonly HashSet<Recipe> unlockedRecipes = new HashSet<Recipe>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Clear()
    {
        foundPages.Clear();
        foundItems.Clear();
        unlockedRecipes.Clear();
    }
}