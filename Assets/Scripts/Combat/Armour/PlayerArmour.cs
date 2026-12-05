using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// What armour the player is wearing. Goes on the Player.
// Open the inventory, hover over an armour item and press 7 to put it on, press 7 again to take
// it off. That matches 1-6 putting things on the hotbar. You can wear one full set and one helmet.
// Worn items get a small "WORN" tag in the inventory. This only uses the inventory's public
// functions, so Uliana's inventory scripts don't need changing.
// PlayerDefence calls ReduceDamage on every enemy hit.
// Wearing a full set swaps the character for the armour model, the same way PlayerCharacterLook
// swaps in the chosen body, and taking it off brings your own character back. A helmet goes on
// the head bone.
public class PlayerArmour : MonoBehaviour
{
    public KeyCode wearKey = KeyCode.Alpha7;
    [Tooltip("The most damage reduction you can ever have, in percent, so you can't become unkillable.")]
    [Range(0f, 90f)] public float maxDamageReduction = 60f;

    [Header("Testing")]
    [Tooltip("Armour put in the inventory when the game starts. Only for testing, leave empty in the real game.")]
    public Armour[] giveOnStart;

    public Armour WornSet { get; private set; }
    public Armour WornHelmet { get; private set; }
    public event System.Action Changed;   // the visuals listen to this

    private Inventory inventory;
    private float classMultiplier = 1f;
    private readonly Dictionary<Slot, GameObject> wornTags = new Dictionary<Slot, GameObject>();

    // The looks side.
    private PlayerLocomotionAnimation locomotion;
    private PlayerCombatAnimation combatAnimation;
    private WeaponHandSocket socket;
    private CharacterController controller;
    private Animator ownModel;        // your own character, hidden while a full set is on
    private GameObject setModel;      // the armour model being worn, if any
    private GameObject helmetModel;
    private Armour shownSet, shownHelmet;

    // Total damage reduction in percent: set + helmet, boosted by the class, then capped.
    public float DamageReduction
    {
        get
        {
            float total = (WornSet != null ? WornSet.damageReduction : 0f)
                        + (WornHelmet != null ? WornHelmet.damageReduction : 0f);
            return Mathf.Min(maxDamageReduction, total * classMultiplier);
        }
    }

    public float ReduceDamage(float damage) => damage * (1f - DamageReduction / 100f);

    // How much harder your attacks hit from armour with weapons built in (1 = normal). PlayerCombat uses it.
    public float DamageMultiplier => 1f + ((WornSet != null ? WornSet.damageBonus : 0f)
                                         + (WornHelmet != null ? WornHelmet.damageBonus : 0f)) / 100f;

    private IEnumerator Start()
    {
        CharacterLook look = CharacterLook.LoadSaved();
        if (look != null) classMultiplier = Origins.ArmourMultiplier(look.startingClass);

        // PlayerCharacterLook has already swapped in the chosen body in its Awake, so this is it.
        locomotion = GetComponent<PlayerLocomotionAnimation>();
        combatAnimation = GetComponent<PlayerCombatAnimation>();
        socket = GetComponent<WeaponHandSocket>();
        controller = GetComponent<CharacterController>();
        ownModel = locomotion != null ? locomotion.characterAnimator : GetComponentInChildren<Animator>();

        inventory = FindFirstObjectByType<Inventory>();
        yield return null;   // let the inventory set itself up first
        if (inventory != null && giveOnStart != null)
            foreach (Armour piece in giveOnStart)
                if (piece != null) inventory.AddItem(piece, 1);
    }

    private void Update()
    {
        if (inventory == null) return;

        if (inventory.IsOpen() && Input.GetKeyDown(wearKey))
        {
            Slot hovered = HoveredSlot();
            if (hovered != null && hovered.HasItem() && hovered.GetItem() is Armour piece)
                Toggle(piece);
        }

        // If a worn piece leaves the inventory, it comes off.
        if (WornSet != null && inventory.CountItem(WornSet) == 0) Wear(ArmourSlot.FullSet, null);
        if (WornHelmet != null && inventory.CountItem(WornHelmet) == 0) Wear(ArmourSlot.Helmet, null);

        if (inventory.IsOpen()) RefreshWornTags();
    }

    // Puts the piece on, or takes it off if it's already on. A new set replaces the old set.
    public void Toggle(Armour piece)
    {
        if (piece == null) return;
        Armour current = piece.slot == ArmourSlot.FullSet ? WornSet : WornHelmet;
        Wear(piece.slot, current == piece ? null : piece);
    }

    private void Wear(ArmourSlot slot, Armour piece)
    {
        if (slot == ArmourSlot.FullSet) WornSet = piece;
        else WornHelmet = piece;
        UpdateLook();
        Changed?.Invoke();
    }

    private void UpdateLook()
    {
        if (ownModel == null) return;
        bool setChanged = shownSet != WornSet;
        if (setChanged) ShowSet(WornSet);
        // The helmet sits on the old model's head, so it moves over whenever the set changes.
        if (setChanged || shownHelmet != WornHelmet) ShowHelmet(WornHelmet);
    }

    // Swaps the character for the armour model, or back to your own character when piece is null.
    private void ShowSet(Armour piece)
    {
        shownSet = piece;
        GameObject oldSet = setModel;
        setModel = null;
        Animator wearing = ownModel;

        if (piece != null && piece.armourModel != null)
        {
            Transform slot = ownModel.transform;
            GameObject model = Instantiate(piece.armourModel, slot.parent, false);
            model.name = piece.armourModel.name + " (worn)";
            model.transform.localPosition = slot.localPosition;
            model.transform.localRotation = slot.localRotation;

            Animator animator = model.GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman)
            {
                Debug.LogWarning(piece.name + "'s armour model needs a Humanoid Animator, so your own character is shown instead.", this);
                Destroy(model);
            }
            else
            {
                // Same animations as the player, so movement and combat look the same in armour.
                animator.runtimeAnimatorController = ownModel.runtimeAnimatorController;
                animator.applyRootMotion = false;
                animator.cullingMode = ownModel.cullingMode;

                piece.HideParts(model);

                MatchSize(animator, ownModel);
                animator.Update(0f);
                CharacterGrounding.PutFeetOnGround(model.transform, controller);
                setModel = model;
                wearing = animator;
            }
        }

        ownModel.gameObject.SetActive(wearing == ownModel);
        // Point movement, combat and the weapon at whichever model is showing. The weapon has to
        // move hands before the old armour is destroyed, or it would be destroyed with it.
        if (locomotion != null) locomotion.characterAnimator = wearing;
        if (combatAnimation != null) combatAnimation.characterAnimator = wearing;
        if (socket != null) socket.UseAnimator(wearing);
        if (oldSet != null) Destroy(oldSet);
    }

    // Scales the armour model so it's the same height as your character, since the downloaded
    // models all come in at different sizes. Wearing armour shouldn't make you taller or shorter.
    private static void MatchSize(Animator model, Animator reference)
    {
        float size = BodyHeight(model), target = BodyHeight(reference);
        if (size > 0.01f && target > 0.01f) model.transform.localScale *= target / size;
    }

    // Foot to head, adding up the length of each bone on the way: the leg, then up the spine.
    // Bone lengths stay the same whatever pose the character is in, so it doesn't matter that
    // the armour is still in its T pose and your character is mid-animation. Measuring the whole
    // body (not just hips to head) means armour with longer legs or a shorter body comes out the
    // same height as you.
    private static readonly HumanBodyBones[] HeightBones =
    {
        HumanBodyBones.LeftFoot, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftUpperLeg,
        HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest,
        HumanBodyBones.Neck, HumanBodyBones.Head
    };

    private static float BodyHeight(Animator animator)
    {
        float height = 0f;
        Transform previous = null;
        foreach (HumanBodyBones bone in HeightBones)
        {
            Transform current = animator.GetBoneTransform(bone);
            if (current == null) continue;   // some rigs have no upper chest or neck, so skip them
            if (previous != null) height += Vector3.Distance(previous.position, current.position);
            previous = current;
        }
        return height;
    }

    // Puts the helmet on the head of whichever model is showing.
    private void ShowHelmet(Armour piece)
    {
        if (helmetModel != null) Destroy(helmetModel);
        helmetModel = null;
        shownHelmet = piece;
        ShowHair(true);
        if (piece == null || piece.armourModel == null) return;

        Animator wearing = setModel != null ? setModel.GetComponentInChildren<Animator>() : ownModel;
        Transform head = wearing.GetBoneTransform(HumanBodyBones.Head);
        if (head == null) return;

        helmetModel = Instantiate(piece.armourModel, head, false);
        helmetModel.name = piece.armourModel.name + " (worn)";
        helmetModel.transform.localPosition = piece.helmetOffset;
        helmetModel.transform.localRotation = Quaternion.Euler(piece.helmetRotation);
        // Undo any scale on the head bone so the helmet is its real size.
        Vector3 headScale = head.lossyScale;
        helmetModel.transform.localScale = piece.helmetScale * new Vector3(
            1f / Mathf.Max(0.0001f, headScale.x), 1f / Mathf.Max(0.0001f, headScale.y), 1f / Mathf.Max(0.0001f, headScale.z));
        if (piece.hidesHair && wearing == ownModel) ShowHair(false);
    }

    // Hides the hair and beard under a helmet, or puts back the ones picked in the character creator.
    private void ShowHair(bool show)
    {
        CharacterAppearance appearance = ownModel.GetComponent<CharacterAppearance>();
        if (appearance == null) return;
        if (show)
        {
            CharacterLook look = CharacterLook.LoadSaved();
            if (look != null) appearance.Apply(look);
            return;
        }
        foreach (Renderer hair in appearance.hairstyles)
            if (hair != null) hair.enabled = false;
        if (appearance.beard != null) appearance.beard.enabled = false;
    }

    public bool IsWorn(Item item) => item != null && (item == WornSet || item == WornHelmet);

    // The inventory slot under the mouse, found the same way the inventory does it.
    private Slot HoveredSlot()
    {
        if (EventSystem.current == null) return null;
        var pointer = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, results);
        foreach (RaycastResult result in results)
        {
            Slot slot = result.gameObject.GetComponentInParent<Slot>();
            if (slot != null && inventory.InventorySlots.Contains(slot)) return slot;
        }
        return null;
    }

    // Adds a small "WORN" tag to the slots holding worn armour, and removes it from the rest.
    // Items can be moved around the grid, so this is checked while the inventory is open.
    private void RefreshWornTags()
    {
        foreach (Slot slot in inventory.InventorySlots)
        {
            bool worn = slot.HasItem() && IsWorn(slot.GetItem());
            wornTags.TryGetValue(slot, out GameObject tag);
            if (worn && tag == null) wornTags[slot] = MakeTag(slot.transform);
            else if (!worn && tag != null) { Destroy(tag); wornTags.Remove(slot); }
        }
    }

    private static GameObject MakeTag(Transform slot)
    {
        var tag = new GameObject("Worn Tag", typeof(RectTransform));
        var rect = (RectTransform)tag.transform;
        rect.SetParent(slot, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-2f, -2f);
        rect.sizeDelta = new Vector2(40f, 14f);
        var text = tag.AddComponent<TextMeshProUGUI>();
        text.text = "WORN";
        text.fontSize = 10f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.TopRight;
        text.color = new Color(1f, 0.85f, 0.4f);
        text.raycastTarget = false;
        return tag;
    }
}
