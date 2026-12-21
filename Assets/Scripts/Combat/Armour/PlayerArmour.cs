using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// What armour the player is wearing. Goes on the Player.
// Open the inventory, hover over an armour item and press 7 to put it on. It leaves the grid and
// goes in the Armour or Helmet box to the left of the inventory, so it doesn't take up space.
// Hover over the box and press 7 to take it off again, which puts it back in the grid if there's
// room. That matches 1-6 putting things on the hotbar. You can wear one full set and one helmet.
// The boxes are copies of an inventory slot made when the game starts, so they look the same as
// the rest of the inventory and there's nothing to set up in each scene.
// PlayerDefence calls ReduceDamage on every enemy hit.
// Wearing a full set swaps the character for the armour model, the same way PlayerCharacterLook
// swaps in the chosen body, and taking it off brings your own character back. A helmet goes on
// the head bone.
public class PlayerArmour : MonoBehaviour
{
    public KeyCode wearKey = KeyCode.Alpha7;
    [Tooltip("The most damage reduction you can ever have, in percent, so you can't become unkillable.")]
    [Range(0f, 90f)] public float maxDamageReduction = 60f;
    [Tooltip("Where the Armour and Helmet boxes go, from the top left corner of the inventory grid.")]
    public Vector2 boxesOffset = new Vector2(-40f, 0f);

    [Header("Equip load")]
    [Tooltip("Total weight (set + helmet) where you go from a light to a medium load.")]
    [Min(0f)] public float mediumLoadFrom = 8f;
    [Tooltip("Total weight where you go from a medium to a heavy load.")]
    [Min(0f)] public float heavyLoadFrom = 15f;
    [Tooltip("Roll speed in medium armour, 1 = normal. The roll lasts the same time, so slower also means shorter.")]
    [Range(0.1f, 1f)] public float mediumRollSpeed = 0.85f;
    [Range(0.1f, 1f)] public float heavyRollSpeed = 0.65f;
    [Tooltip("How much more stamina a roll costs in medium armour, 1 = normal.")]
    [Range(1f, 3f)] public float mediumRollStamina = 1.25f;
    [Range(1f, 3f)] public float heavyRollStamina = 1.6f;

    [Header("Testing")]
    [Tooltip("Armour put in the inventory when the game starts. Only for testing, leave empty in the real game.")]
    public Armour[] giveOnStart;

    public Armour WornSet { get; private set; }
    public Armour WornHelmet { get; private set; }
    public event System.Action Changed;   // the visuals listen to this

    private Inventory inventory;
    private float classMultiplier = 1f;

    // The equipment boxes next to the inventory.
    private Slot setBox, helmetBox;
    private TextMeshProUGUI reductionText;
    private Armour boxSet, boxHelmet;   // what the boxes are showing
    private bool boxesShown;
    private JournalToast toast;         // for "no room" messages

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

    // Equip load, like Elden Ring: the more your armour weighs, the slower your roll and the more
    // stamina it costs. Playermovement uses these for the roll.
    public enum Load { Light, Medium, Heavy }

    public float EquipWeight => (WornSet != null ? WornSet.weight : 0f) + (WornHelmet != null ? WornHelmet.weight : 0f);

    public Load CurrentLoad => EquipWeight >= heavyLoadFrom ? Load.Heavy
                             : EquipWeight >= mediumLoadFrom ? Load.Medium : Load.Light;

    public float RollSpeedMultiplier => CurrentLoad == Load.Heavy ? heavyRollSpeed
                                      : CurrentLoad == Load.Medium ? mediumRollSpeed : 1f;

    public float RollStaminaMultiplier => CurrentLoad == Load.Heavy ? heavyRollStamina
                                        : CurrentLoad == Load.Medium ? mediumRollStamina : 1f;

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
        toast = FindFirstObjectByType<JournalToast>(FindObjectsInactive.Include);
        yield return null;   // let the inventory set itself up first
        if (inventory == null) yield break;

        MakeBoxes();
        if (giveOnStart != null)
            foreach (Armour piece in giveOnStart)
                if (piece != null) inventory.AddItem(piece, 1);
    }

    private void Update()
    {
        if (inventory == null || !inventory.IsOpen()) return;

        if (Input.GetKeyDown(wearKey))
        {
            Slot hovered = HoveredSlot();
            if (hovered == setBox) TakeOff(ArmourSlot.FullSet);
            else if (hovered == helmetBox) TakeOff(ArmourSlot.Helmet);
            else if (hovered != null && hovered.GetItem() is Armour piece) PutOn(hovered, piece);
        }

        RefreshBoxes();
    }

    // Takes the piece out of the grid and wears it. Anything already in that box goes back in
    // the grid, and if it doesn't fit nothing changes.
    private void PutOn(Slot from, Armour piece)
    {
        Armour old = Worn(piece.slot);
        inventory.RemoveFromSlot(from, 1);
        if (old != null && !inventory.PutBack(old))
        {
            inventory.PutBack(piece);   // always fits, its space was just freed
            NoRoom(old);
            return;
        }
        Wear(piece.slot, piece);
    }

    // Puts the piece back in the grid, if there's room for it.
    private void TakeOff(ArmourSlot slot)
    {
        Armour piece = Worn(slot);
        if (piece == null) return;
        if (!inventory.PutBack(piece))
        {
            NoRoom(piece);
            return;
        }
        Wear(slot, null);
        if (inventory.infoPanel != null) inventory.infoPanel.Hide();   // it might be showing the piece
    }

    private Armour Worn(ArmourSlot slot) => slot == ArmourSlot.FullSet ? WornSet : WornHelmet;

    private void NoRoom(Armour piece)
    {
        if (toast != null) toast.Show("Inventory full", "No room to take off the " + piece.itemName);
        else Debug.Log("No room in the inventory to take off the " + piece.itemName);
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

    // The inventory slot or armour box under the mouse, found the same way the inventory does it.
    private Slot HoveredSlot()
    {
        if (EventSystem.current == null) return null;
        var pointer = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, results);
        foreach (RaycastResult result in results)
        {
            Slot slot = result.gameObject.GetComponentInParent<Slot>();
            if (slot != null && (slot == setBox || slot == helmetBox || inventory.InventorySlots.Contains(slot))) return slot;
        }
        return null;
    }

    // Makes the Armour and Helmet boxes to the left of the inventory grid, with the total damage
    // reduction under them. They go inside the grid object so they open and close with the
    // inventory, but are left out of its layout.
    private void MakeBoxes()
    {
        if (inventory.InventorySlots.Count == 0) return;
        Slot template = inventory.InventorySlots[0];
        GridLayoutGroup grid = inventory.inventorySlotParent.GetComponent<GridLayoutGroup>();
        Vector2 boxSize = grid != null ? grid.cellSize : new Vector2(100f, 100f);
        ItemInfoPanel info = inventory.infoPanel;

        var panel = new GameObject("Armour Boxes", typeof(RectTransform), typeof(LayoutElement));
        panel.GetComponent<LayoutElement>().ignoreLayout = true;
        var rect = (RectTransform)panel.transform;
        rect.SetParent(inventory.inventorySlotParent.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = boxesOffset;

        // Everything is copied from Uliana's inventory UI so it matches: the paper background and
        // gold border from the item info panel, its fonts for the text, and a grid Cell and Slot
        // for each box. The beige squares in the grid are Cells in its Backdrop, drawn behind the
        // see-through Slots, so each box gets a Cell behind it too.
        Transform backdrop = inventory.inventorySlotParent.transform.Find("Backdrop");
        Transform cell = backdrop != null && backdrop.childCount > 0 ? backdrop.GetChild(0) : null;
        Transform infoPanel = info != null && info.panelRoot != null ? info.panelRoot.transform : null;
        Image paper = infoPanel != null ? infoPanel.GetComponent<Image>() : null;
        Transform border = infoPanel != null ? infoPanel.Find("Border") : null;
        if (paper != null)
        {
            Image background = panel.AddComponent<Image>();
            background.sprite = paper.sprite;
            background.type = paper.type;
            background.color = paper.color;
            background.raycastTarget = false;
        }
        else if (cell != null) MakeCell(rect, cell, Vector2.zero, Vector2.zero, true);
        if (border != null) Stretch(rect, border);

        TextMeshProUGUI titleStyle = info != null ? info.nameText : null;
        TextMeshProUGUI statsStyle = info != null ? info.statsText : null;
        float y = 20f;
        MakeText(rect, titleStyle, "Armour", 26f, ref y);
        setBox = MakeBox(rect, template, cell, boxSize, ref y);
        MakeText(rect, titleStyle, "Helmet", 26f, ref y);
        helmetBox = MakeBox(rect, template, cell, boxSize, ref y);
        reductionText = MakeText(rect, statsStyle, "", 20f, ref y, 104f);
        rect.sizeDelta = new Vector2(boxSize.x + 110f, y + 20f);
    }

    // A copy of the info panel's border, stretched over the whole panel.
    private static void Stretch(RectTransform parent, Transform template)
    {
        var rect = (RectTransform)Instantiate(template, parent, false);
        rect.name = "Border";
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
        foreach (Graphic graphic in rect.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
    }

    // A copy of a backdrop Cell. Stretched to fill the parent, or a box-sized one at the given spot.
    private static void MakeCell(RectTransform parent, Transform template, Vector2 position, Vector2 size, bool stretch)
    {
        var rect = (RectTransform)Instantiate(template, parent, false);
        rect.name = stretch ? "Background" : "Cell";
        if (stretch)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }
        else
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
        foreach (Graphic graphic in rect.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
    }

    // A copy of an inventory slot, without the dragging and the big item frame.
    private static Slot MakeBox(RectTransform parent, Slot template, Transform cell, Vector2 size, ref float y)
    {
        if (cell != null) MakeCell(parent, cell, new Vector2(0f, -y), size, false);   // behind the box
        Slot box = Instantiate(template, parent, false);
        box.name = "Armour Box";
        SlotFootprint footprint = box.GetComponent<SlotFootprint>();
        if (footprint != null)
        {
            if (footprint.footprint != null) footprint.footprint.gameObject.SetActive(false);
            Destroy(footprint);
        }
        SlotDrag drag = box.GetComponent<SlotDrag>();
        if (drag != null) Destroy(drag);

        // The copied slot might be covered by a big item, which turns off its clicks.
        CanvasGroup group = box.GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.alpha = 1f;
            group.blocksRaycasts = true;
        }

        var rect = (RectTransform)box.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -y);
        rect.sizeDelta = size;
        y += size.y + 8f;
        return box;
    }

    // A copy of one of the info panel's texts (so same font, colour and look) with new words.
    private static TextMeshProUGUI MakeText(RectTransform parent, TextMeshProUGUI style, string text, float size, ref float y, float height = 34f)
    {
        TextMeshProUGUI tmp = style != null
            ? Instantiate(style, parent, false)
            : new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        tmp.name = text + " Label";
        tmp.gameObject.SetActive(true);
        var rect = tmp.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -y);
        rect.sizeDelta = new Vector2(-16f, height);
        rect.localScale = Vector3.one;

        tmp.text = text;
        tmp.fontSize = size;
        tmp.enableAutoSizing = false;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        y += height;
        return tmp;
    }

    // Shows what's worn in the boxes. Only while the inventory is open, since the boxes aren't
    // set up until they've been shown once.
    private void RefreshBoxes()
    {
        if (setBox == null || (boxesShown && boxSet == WornSet && boxHelmet == WornHelmet)) return;
        boxesShown = true;
        boxSet = WornSet;
        boxHelmet = WornHelmet;
        ShowInBox(setBox, WornSet);
        ShowInBox(helmetBox, WornHelmet);
        reductionText.text = "Damage reduction\n" + DamageReduction.ToString("0") + "%\n"
                           + "Equip load\n" + CurrentLoad + " (" + EquipWeight.ToString("0.#") + ")";
    }

    private static void ShowInBox(Slot box, Armour piece)
    {
        if (piece == null)
        {
            box.ClearSlot();
            return;
        }
        box.SetItem(piece, 1);
        // SetItem makes the picture as big as the item is in the grid, so shrink it to fit the box.
        RectTransform icon = box.iconImage.rectTransform;
        icon.anchorMin = Vector2.zero;
        icon.anchorMax = Vector2.one;
        icon.pivot = new Vector2(0.5f, 0.5f);
        icon.anchoredPosition = Vector2.zero;
        icon.sizeDelta = new Vector2(-10f, -10f);
        box.iconImage.preserveAspect = true;
        box.iconImage.color = Color.white;
    }
}
