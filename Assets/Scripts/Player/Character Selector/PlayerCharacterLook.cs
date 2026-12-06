// AI-generated snippets in this file were copied and integrated by Kartik (kartikeyapro1).
// Tool used: Claude Code in VS Code. Model used: Claude Opus 5.5, medium.
// The comments beside each snippet explain why I needed help and what it does.
// See README.md under Character creation > AI assistance for the declaration.

using UnityEngine;

// Builds the player's character from the look saved in the character creator. Goes on the
// Player. When the scene starts it swaps the default character model for the chosen body, shows
// the chosen look, points the animation scripts at the new model, sets health and stamina for
// the chosen class and puts the class weapon in the player's hand and on hotbar 1. It also
// gives the class and keepsake items every time the scene loads (see Start for why). If
// nothing has been saved yet, the default character is left as it is.
// AI-generated snippet. I needed help getting the loading order right.
// Run this first so the other player scripts find the new model in Awake.
// Prompt used:
// Help me load the selected character before the other player components
// initialise so they use the new model
[DefaultExecutionOrder(-200)]
public class PlayerCharacterLook : MonoBehaviour
{
    public GameObject malePrefab;
    public GameObject femalePrefab;

    [Header("Starting items (from the class and keepsake)")]
    public Item sword;
    public Item axe;
    public Item healingPotion;
    public Item apple;
    public Item duskroot;
    public Item moonpetal;
    public Item wardleaf;
    public Item pickaxe;

    private CharacterLook look;
    private Weapon classWeapon;   // Put on hotbar 1 once the inventory is ready (see Start).

    private void Awake()
    {
        look = CharacterLook.LoadSaved();
        if (look == null) return;

        // Class stats. PlayerStats fills health and stamina up to these in its Start.
        PlayerStats stats = GetComponent<PlayerStats>();
        if (stats != null)
        {
            Origins.Stats origin = Origins.For(look.startingClass);
            stats.maxHealth = origin.health;
            stats.maxStamina = origin.stamina;
        }

        // Start holding the class weapon (Ranger: axe, Knight and Wanderer: sword). PlayerCombat
        // equips this in its Start, and our Start puts it on hotbar 1 a frame later.
        PlayerCombat combat = GetComponent<PlayerCombat>();
        classWeapon = Find(Origins.ClassWeapon(look.startingClass)) as Weapon;
        if (combat != null && classWeapon != null) combat.equippedWeapon = classWeapon;

        PlayerLocomotionAnimation locomotion = GetComponent<PlayerLocomotionAnimation>();
        Animator old = locomotion != null ? locomotion.characterAnimator : GetComponentInChildren<Animator>();
        GameObject prefab = look.body == BodyType.Female ? femalePrefab : malePrefab;
        if (old == null || prefab == null)
        {
            Debug.LogWarning("Player Character Look needs the character prefabs and a character model on the Player.", this);
            return;
        }

        // AI-generated model replacement snippet.
        // I needed help putting the selected model into gameplay without replacing Player.
        // Keep the old placement and controller then apply the saved size and appearance.
        // Prompt used:
        // Help me replace the default model with the selected character while keeping
        // the player controller animations and weapon attachment working
        Transform slot = old.transform;
        GameObject model = Instantiate(prefab, slot.parent, false);
        model.transform.localPosition = slot.localPosition;
        model.transform.localRotation = slot.localRotation;
        model.transform.localScale = Vector3.Scale(slot.localScale, new Vector3(look.build, look.height, look.build));
        model.name = prefab.name;
        Animator animator = model.GetComponent<Animator>();
        animator.runtimeAnimatorController = old.runtimeAnimatorController;
        animator.applyRootMotion = false;
        model.GetComponent<CharacterAppearance>().Apply(look);

        old.gameObject.SetActive(false);
        Destroy(old.gameObject);

        // Part of the same AI-generated model replacement solution.
        // Point movement, combat and the weapon at the new Animator.
        // Otherwise they'd still be using the old model.
        if (locomotion != null) locomotion.characterAnimator = animator;
        PlayerCombatAnimation combatAnimation = GetComponent<PlayerCombatAnimation>();
        if (combatAnimation != null) combatAnimation.characterAnimator = animator;
        WeaponHandSocket socket = GetComponent<WeaponHandSocket>();
        if (socket != null) socket.characterAnimator = animator;
    }

    // AI-generated snippet. I needed help waiting for the inventory to be ready.
    // Wait a frame for its Start, then give the class and keepsake items.
    // Prompt used:
    // Help me give the class and keepsake items after inventory initialisation
    // without giving them again every time the player respawns
    //
    // The items are now given EVERY time the scene loads, not just once per new game.
    // Why: there's no save system yet. When the player dies the scene reloads and the
    // inventory starts empty again, so giving the items only once left the player with no
    // weapon or potions after their first death. Giving them on every load also works like the
    // Estus Flask in Dark Souls, where your healing refills when you die.
    // When we add saving, change this back to giving the items once on a new game (when Begin
    // is pressed in the character creator) and let the save restore the inventory after that.
    // The class weapon is also put on hotbar 1 and selected, so the weapon in the player's
    // hand always matches the hotbar (Cole spotted the Ranger holding an axe that wasn't on it).
    private System.Collections.IEnumerator Start()
    {
        if (look == null) yield break;
        yield return null;
        Inventory inventory = FindFirstObjectByType<Inventory>();
        if (inventory == null) yield break;

        foreach (var (item, amount) in Origins.ClassItems(look.startingClass))
            Give(inventory, item, amount);
        foreach (var (item, amount) in Origins.KeepsakeItems(look.keepsake))
            Give(inventory, item, amount);

        if (classWeapon != null) PutOnHotbar(inventory, classWeapon);
    }

    // Puts the inventory slot holding the weapon on hotbar 1 and selects it. Selecting it is
    // what equips it, the same as the player pressing 1. Only uses the inventory's public
    // methods, so Uliana's Inventory script doesn't need changing.
    private static void PutOnHotbar(Inventory inventory, Weapon weapon)
    {
        Slot slot = inventory.InventorySlots.Find(s => s.HasItem() && s.GetItem() == weapon);
        HotbarSlot[] hotbar = inventory.hotbarObject != null
            ? inventory.hotbarObject.GetComponentsInChildren<HotbarSlot>(true) : new HotbarSlot[0];
        if (slot == null || hotbar.Length == 0) return;
        hotbar[0].SetItem(slot);
        inventory.ChangeCurrentSelectedHotbarSlot(0);
    }

    private void Give(Inventory inventory, StartingItem which, int amount)
    {
        Item item = Find(which);
        if (item == null)
        {
            Debug.LogWarning("Player Character Look has no " + which + " set, so it couldn't be given.", this);
            return;
        }
        inventory.AddItem(item, amount);
    }

    private Item Find(StartingItem which)
    {
        switch (which)
        {
            case StartingItem.Sword: return sword;
            case StartingItem.Axe: return axe;
            case StartingItem.HealingPotion: return healingPotion;
            case StartingItem.Apple: return apple;
            case StartingItem.Duskroot: return duskroot;
            case StartingItem.Moonpetal: return moonpetal;
            case StartingItem.Pickaxe: return pickaxe;
            default: return wardleaf;
        }
    }
}
