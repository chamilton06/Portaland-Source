using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// card in the middle of the screen, ingredient found + recipe unlocked
public class RecipeCard : MonoBehaviour
{
    public JournalUI journal;
    public Vector2 cardSize = new Vector2(600f, 338f);
    public Vector2 cardPosition = new Vector2(0f, 120f);   // from the middle of the screen
    public float showTime = 3.5f;
    public float fadeTime = 0.3f;
    public Color inkColor = new Color(0.2f, 0.15f, 0.1f);
    public Color titleColor = new Color(0.39f, 0.09f, 0.09f);
    public Color slotColor = new Color(0.2f, 0.15f, 0.1f, 0.15f);

    // item = ingredient we just found, null = recipe unlocked
    private readonly Queue<(Item item, List<Recipe> recipes)> waiting = new Queue<(Item, List<Recipe>)>();
    private RectTransform card;
    private RectTransform content;   // wiped for every card
    private CanvasGroup group;
    private bool running;

    public void ShowFound(Item item, List<Recipe> recipes)
    {
        Add(item, recipes);
    }

    public void ShowUnlocked(Recipe recipe)
    {
        Add(null, new List<Recipe> { recipe });
    }

    void Add(Item item, List<Recipe> recipes)
    {
        waiting.Enqueue((item, recipes));
        if (!running) StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        running = true;
        if (card == null) Build();
        card.gameObject.SetActive(true);
        card.SetAsLastSibling();   // on top of the other ui

        while (waiting.Count > 0)
        {
            (Item item, List<Recipe> recipes) next = waiting.Dequeue();
            bool unlocked = next.item == null;

            // drop any that unlocked while this card was waiting
            if (!unlocked)
            {
                next.recipes.RemoveAll(RecipeUnlocker.IsUnlocked);
                if (next.recipes.Count == 0) continue;
            }

            Fill(next.item, next.recipes);
            if (unlocked) CombatAudio.Play(CombatSound.Victory, Vector3.zero);   // same as boss kill

            yield return Fade(0f, 1f);
            yield return new WaitForSecondsRealtime(showTime);
            yield return Fade(1f, 0f);
        }

        card.gameObject.SetActive(false);
        running = false;
    }

    // unscaled so it still works while the journal pauses the game
    IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fadeTime)
        {
            float a = Mathf.Lerp(from, to, t);
            group.alpha = a;
            card.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, a);
            yield return null;
        }
        group.alpha = to;
        card.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, to);
    }

    // same paper as the journal toast
    void Build()
    {
        RectTransform toastCard = journal.toast.card;
        card = MakeRect("RecipeCard", toastCard.parent, cardPosition, cardSize);
        Image paper = card.gameObject.AddComponent<Image>();
        paper.sprite = toastCard.GetComponent<Image>().sprite;
        paper.raycastTarget = false;

        group = card.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
    }

    void Fill(Item item, List<Recipe> recipes)
    {
        if (content != null) Destroy(content.gameObject);
        content = MakeRect("Content", card, Vector2.zero, cardSize);
        float textWidth = cardSize.x - 90f;
        Recipe recipe = recipes[0];

        if (item == null)
        {
            MakeText("Recipe unlocked!", new Vector2(0f, 122f), new Vector2(textWidth, 44f), 32f, titleColor);
            MakeIcon(content, recipe.result != null ? recipe.result.icon : recipe.picture, new Vector2(0f, 46f), 92f);
            MakeText(recipe.GetDisplayTitle(), new Vector2(0f, -24f), new Vector2(textWidth, 36f), 26f, inkColor);
            MakeRow(recipe, true, -92f, 64f);
        }
        else if (recipes.Count > 1)
        {
            MakeText("New ingredient found", new Vector2(0f, 112f), new Vector2(textWidth, 44f), 30f, titleColor);
            MakeIcon(content, item.icon, new Vector2(0f, 36f), 92f);
            MakeText(item.itemName, new Vector2(0f, -34f), new Vector2(textWidth, 36f), 26f, inkColor);
            MakeText("<i>Used in " + recipes.Count + " recipes. Check your journal.</i>", new Vector2(0f, -92f), new Vector2(textWidth, 50f), 22f, inkColor);
        }
        else
        {
            MakeText("New ingredient found", new Vector2(0f, 112f), new Vector2(textWidth, 44f), 30f, titleColor);
            MakeRow(recipe, false, 26f, 88f);
            MakeText("<i>" + recipe.hint + "</i>", new Vector2(0f, -82f), new Vector2(textWidth, 80f), 22f, inkColor);
        }
    }

    // one box per ingredient, ? if we havent found it
    void MakeRow(Recipe recipe, bool showAmounts, float y, float size)
    {
        float step = size + 16f;
        float x = -step * (recipe.ingredients.Count - 1) * 0.5f;

        foreach (Recipe.Ingredient ingredient in recipe.ingredients)
        {
            RectTransform slot = MakeRect("Slot", content, new Vector2(x, y), Vector2.one * size);
            Image back = slot.gameObject.AddComponent<Image>();
            back.color = slotColor;
            back.raycastTarget = false;

            if (showAmounts || RunState.foundItems.Contains(ingredient.item))
            {
                MakeIcon(slot, ingredient.item.icon, Vector2.zero, size * 0.8f);
                if (showAmounts)
                {
                    TextMeshProUGUI amount = MakeText("x" + ingredient.amount, new Vector2(x, y), Vector2.one * size, size * 0.3f, inkColor);
                    amount.alignment = TextAlignmentOptions.BottomRight;
                }
            }
            else
            {
                MakeText("?", new Vector2(x, y), Vector2.one * size, size * 0.6f, inkColor);
            }
            x += step;
        }
    }

    void MakeIcon(Transform parent, Sprite sprite, Vector2 position, float size)
    {
        if (sprite == null) return;
        Image icon = MakeRect("Icon", parent, position, Vector2.one * size).gameObject.AddComponent<Image>();
        icon.sprite = sprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
    }

    TextMeshProUGUI MakeText(string words, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        TextMeshProUGUI text = MakeRect("Text", content, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = journal.toast.headingText.font;
        text.text = words;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    RectTransform MakeRect(string objectName, Transform parent, Vector2 position, Vector2 size)
    {
        RectTransform rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }
}