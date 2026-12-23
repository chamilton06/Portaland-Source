using System.Collections;
using System.Collections.Generic;
using NUnit.Framework.Internal.Commands;
using UnityEngine;
using UnityEngine.Analytics;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Inventory : MonoBehaviour
{
    public GameObject hotbarObject;
    public GameObject inventorySlotParent;
    public PlayerCombat playerCombat;
    public ItemInfoPanel infoPanel;             // stats panel on the right
    public JournalUI journal;
    public event System.Action<Item, int> ItemAdded;   // quests listen

    public Item testItem;
    public Item testItem2;
    public Item testItem3;

    private List<Slot> inventorySlots = new List<Slot>();
    private List<HotbarSlot> hotbarSlots = new List<HotbarSlot>();
    private List<Slot> allSlots = new List<Slot>();
    private int currentSelectedHotSlot;

    private Slot infoSlot;   // slot the info panel is showing
    private int gridWidth;
    private int gridHeight;
    private Slot[] coveredBy;   // which big item is sitting on each cell
    public List<Slot> InventorySlots => inventorySlots;   // for drag
    public int GridWidth => gridWidth;

    //bool moveMode;
    //Slot movingSlot;

    private void Awake(){
        if (playerCombat == null)
        {
            playerCombat = GetComponent<PlayerCombat>();
        }
        inventorySlots.AddRange(inventorySlotParent.GetComponentsInChildren<Slot>(true));
        hotbarSlots.AddRange(hotbarObject.GetComponentsInChildren<HotbarSlot>(true));
        allSlots.AddRange(inventorySlots);
        // read grid size so can add slots in the editor later
        GridLayoutGroup grid = inventorySlotParent.GetComponent<GridLayoutGroup>();
        gridWidth = grid != null ? grid.constraintCount : 6;
        gridHeight = Mathf.CeilToInt(inventorySlots.Count / (float)gridWidth);
        coveredBy = new Slot[inventorySlots.Count];
        currentSelectedHotSlot = 0;
        playerCombat.inventoryOpen = inventorySlotParent.activeSelf;
        //moveMode = false;
        //movingSlot = null;
    }

    // start closed (in Start so slots wake up first)
    private void Start()
    {
        SetOpen(false);
    }

    private void OnEnable()
    {
        Slot.Clicked += OnSlotClicked;
    }   

    private void OnDisable()
    {
        Slot.Clicked -= OnSlotClicked;
    }

    [System.Obsolete]
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            SetOpen(!IsOpen());
        }

        if (Input.GetKeyDown(KeyCode.R)){ // spawn axe
            AddItem(testItem, 1);
        }
        if (Input.GetKeyDown(KeyCode.T)){ // spawn sword
            AddItem(testItem2, 1);
        }
        if (Input.GetKeyDown(KeyCode.Y)){ // spawn apple
            AddItem(testItem3, 1);
        }

        if (!IsOpen()){
            if (Input.GetKeyDown(KeyCode.Alpha1)){  // equip weapon in hotbar slot 1
                ChangeCurrentSelectedHotbarSlot(0);
            }
            if (Input.GetKeyDown(KeyCode.Alpha2)){  // equip weapon in hotbar slot 2
                ChangeCurrentSelectedHotbarSlot(1);
            }
            if (Input.GetKeyDown(KeyCode.Alpha3)){  // equip weapon in hotbar slot 3
                ChangeCurrentSelectedHotbarSlot(2);
            }
            if (Input.GetKeyDown(KeyCode.Alpha4)){  // equip weapon in hotbar slot 4
                ChangeCurrentSelectedHotbarSlot(3);
            }
            if (Input.GetKeyDown(KeyCode.Alpha5)){  // equip weapon in hotbar slot 5
                ChangeCurrentSelectedHotbarSlot(4);
            }
            if (Input.GetKeyDown(KeyCode.Alpha6)){  // equip weapon in hotbar slot 6
                ChangeCurrentSelectedHotbarSlot(5);
            }
        } else
        {
            //Slot hoveredSlot = GetHoveredInventorySlot();
            if (Input.GetKeyDown(KeyCode.Alpha1)){  // set item in hotbar slot 1
                AssignHotbar(0);
            }
            if (Input.GetKeyDown(KeyCode.Alpha2)){  // set item in hotbar slot 2
                AssignHotbar(1);
            }
            if (Input.GetKeyDown(KeyCode.Alpha3)){  // set item in hotbar slot 3
                AssignHotbar(2);
            }
            if (Input.GetKeyDown(KeyCode.Alpha4)){  // set item in hotbar slot 4
                AssignHotbar(3);
            }
            if (Input.GetKeyDown(KeyCode.Alpha5)){  // set item in hotbar slot 5
                AssignHotbar(4);
            }
            if (Input.GetKeyDown(KeyCode.Alpha6)){  // set item in hotbar slot 6
                AssignHotbar(5);
            }
        }
    }

    public void ChangeCurrentSelectedHotbarSlot(int slotIndex)
    {
        hotbarSlots[currentSelectedHotSlot].SetSelected(false);
        hotbarSlots[slotIndex].SetSelected(true);
        currentSelectedHotSlot = slotIndex;

        if (hotbarSlots[slotIndex].slotRef != null && hotbarSlots[slotIndex].slotRef.GetItem() is Weapon weapon)
        {
            playerCombat.SetEquippedWeapon(weapon);
        }
        else
        {
            playerCombat.SetEquippedWeapon(null);
        }
    }

    // put hovered item on a hotbar key, one key per item
    private void AssignHotbar(int index)
    {
        Slot hoveredSlot = GetHoveredInventorySlot();
        if (hoveredSlot == null || !hoveredSlot.HasItem()) return;

        foreach (HotbarSlot hotSlot in hotbarSlots)
        {
            if (hotSlot.slotRef == hoveredSlot) hotSlot.ClearRef();
        }
        hotbarSlots[index].SetItem(hoveredSlot);
        if (hotbarSlots[currentSelectedHotSlot].isSelected)
        {
            ChangeCurrentSelectedHotbarSlot(currentSelectedHotSlot);   // re-equip in case the active key changed
        }
    }

    public bool IsOpen()
    {
        return inventorySlotParent.activeSelf;
    }

    public void SetOpen(bool open)
    {
        if (open && journal != null && journal.IsOpen())
        {
            journal.Close();
            infoSlot = null;
        }

        inventorySlotParent.SetActive(open);
        playerCombat.inventoryOpen = open;

        foreach (HotbarSlot slot in hotbarSlots)
        {
            slot.RefreshOpacity();
        }

        if (!open && infoPanel != null)
        {
            infoPanel.Hide();
        }
    }

    public void AddItem(Item item, int amount = 1){
        ItemAdded?.Invoke(item, amount);
        if (journal != null)
        {
            journal.Discover(item);  // add to journal
        }

        int remaining = amount;
        foreach (Slot slot in allSlots){
            if (slot.HasItem() && slot.GetItem() == item && slot.GetAmount() < item.maxStackSize){
                int space = item.maxStackSize - slot.GetAmount();
                int toAdd = Mathf.Min(space, remaining);
                slot.SetItem(item, slot.GetAmount() + toAdd);
                remaining -= toAdd;
                if (remaining <= 0)
                {
                    RetargetHotbar(null, null);   // update hotbar numbers
                    return;
                }
            }
        }

        foreach (Slot slot in allSlots){
            if (!slot.HasItem() && CheckValidSlotForItem(slot, item)){
                int toAdd = Mathf.Min(item.maxStackSize, remaining);
                slot.SetItem(item, toAdd);
                RefreshBlocked();
                remaining -= toAdd;
                if (remaining <= 0)
                {
                    RetargetHotbar(null, null);   // update hotbar numbers
                    return;
                }
            }
        }

        if (remaining > 0){
            Debug.Log("Not enough space in inventory for " + remaining + " " + item.itemName);
        }
    }

    // put one item back in a free spot without counting as picking it up (taking armour off),
    // so quests + journal dont fire again. false if theres no room
    public bool PutBack(Item item)
    {
        foreach (Slot slot in inventorySlots)
        {
            if (slot.HasItem() && slot.GetItem() == item && slot.GetAmount() < item.maxStackSize)
            {
                slot.AddAmount(1);
                RetargetHotbar(null, null);
                return true;
            }
        }

        foreach (Slot slot in inventorySlots)
        {
            if (!slot.HasItem() && CheckValidSlotForItem(slot, item))
            {
                slot.SetItem(item, 1);
                RefreshBlocked();
                RetargetHotbar(null, null);
                return true;
            }
        }
        return false;
    }

    // take some off a slot (crafting, eating, dropping), keeps grid + hotbar + info panel right
    public void RemoveFromSlot(Slot slot, int amount)
    {
        slot.RemoveAmount(amount);
        RefreshBlocked();
        RetargetHotbar(null, null);

        if (hotbarSlots[currentSelectedHotSlot].isSelected)
        {
            ChangeCurrentSelectedHotbarSlot(currentSelectedHotSlot);   // unequip if the held weapon got used up
        }
        if (infoSlot == slot && !slot.HasItem())
        {
            infoPanel.Hide();
            infoSlot = null;
        }
    }

    // move or stack an item, false if it doesnt fit
    public bool TryMoveItem(Slot from, Slot to)
    {
        if (from == null || to == null || from == to || !from.HasItem())
        {
            return false;
        }

        Item item = from.GetItem();
        int amount = from.GetAmount();

        if (to.HasItem() && to.GetItem() == item && to.GetAmount() < item.maxStackSize)
        {
            int toAdd = Mathf.Min(item.maxStackSize - to.GetAmount(), amount);
            to.AddAmount(toAdd);
            from.RemoveAmount(toAdd);   // clears it if everything fit, no more dupe
        }
        else if (CheckValidSlotForItem(to, item, from))
        {
            from.ClearSlot();
            to.SetItem(item, amount);
        }
        else
        {
            return false;
        }

        RefreshBlocked();
        RetargetHotbar(from, to);
        return true;
    }

    // AI-generated snippet: grid cell maths for multi-cell items
    // covered cell -> the big item sitting on it
    public Slot GetOwner(Slot slot)
    {
        int index = inventorySlots.IndexOf(slot);
        return index >= 0 && coveredBy[index] != null ? coveredBy[index] : slot;
    }

    // hotbar follows the item when it moves + updates stack numbers
    private void RetargetHotbar(Slot from, Slot to)
    {
        foreach (HotbarSlot hotSlot in hotbarSlots)
        {
            if (hotSlot.slotRef == null) continue;
            Slot target = hotSlot.slotRef == from && !from.HasItem() ? to : hotSlot.slotRef;
            if (target.HasItem()) hotSlot.SetItem(target);
            else hotSlot.ClearRef();   // item is gone, empty the key
        }
    }

    private void OnSlotClicked(Slot slot, PointerEventData.InputButton button)
    {
        if (infoPanel == null || !IsOpen() || button != PointerEventData.InputButton.Left) return;

        // click same item again to close
        if (slot.HasItem() && (slot != infoSlot || !infoPanel.IsShowing))
        {
            infoPanel.Show(slot.GetItem());
            infoSlot = slot;
        }
        else
        {
            infoPanel.Hide();
            infoSlot = null;
        }
    }

    private Slot GetHoveredInventorySlot()
    {
        if (EventSystem.current == null)
        {
            return null;
        }

        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, results);

        foreach (RaycastResult result in results)
        {
            Slot slot = result.gameObject.GetComponentInParent<Slot>();
            if (slot != null && inventorySlots.Contains(slot))
            {
                return slot;
            }
        }

        return null;
    }


    // AI-generated snippet: grid cell maths for multi-cell items
    // hide cells a big item is sitting on, works off grid index so closed inventory is fine
    private void RefreshBlocked()
    {
        System.Array.Clear(coveredBy, 0, coveredBy.Length);
        foreach (Slot slot in inventorySlots)
        {
            slot.SetBlocked(false);
        }

        for (int i = 0; i < inventorySlots.Count; i++)
        {
            Item item = inventorySlots[i].GetItem();
            if (item == null) continue;

            int startX = i % gridWidth;
            int startY = i / gridWidth;
            for (int y = startY; y < startY + item.inventorySize.y; y++)
            {
                for (int x = startX; x < startX + item.inventorySize.x && x < gridWidth; x++)
                {
                    int index = y * gridWidth + x;
                    if (index != i && index < inventorySlots.Count)
                    {
                        coveredBy[index] = inventorySlots[i];
                        inventorySlots[index].SetBlocked(true);
                    }
                }
            }
        }
    }

    // AI-generated snippet: grid cell maths for multi-cell items
    private bool CheckValidSlotForItem(Slot slot, Item item, Slot ignore = null)
    {
        Vector2Int itemSize = item.inventorySize;
        if (itemSize.x <= 0 || itemSize.y <= 0)
        {
            return false;
        }

        int startIndex = inventorySlots.IndexOf(slot);
        if (startIndex < 0)
        {
            return false;
        }

        int startX = startIndex % gridWidth;
        int startY = startIndex / gridWidth;
        if (startX + itemSize.x > gridWidth || startY + itemSize.y > gridHeight)
        {
            return false;
        }

        for (int y = startY; y < startY + itemSize.y; y++)
        {
            for (int x = startX; x < startX + itemSize.x; x++)
            {
                int index = y * gridWidth + x;
                if (index >= inventorySlots.Count || !IsCellFree(index, ignore))
                {
                    return false;
                }
            }
        }

        return true;
    }

    // AI-generated snippet: grid cell maths for multi-cell items
    // empty and not under another item (ignore = the item being moved)
    private bool IsCellFree(int index, Slot ignore)
    {
        Slot cell = inventorySlots[index];
        if (ignore != null && (cell == ignore || coveredBy[index] == ignore))
        {
            return true;
        }
        return !cell.HasItem() && coveredBy[index] == null;
    }

    public int CountItem(Item item)
    {
        int total = 0;
        foreach (Slot slot in inventorySlots)
            if (slot.HasItem() && slot.GetItem() == item) total += slot.GetAmount();
        return total;
    }

    public void RemoveItem(Item item, int amount)
    {
        foreach (Slot slot in inventorySlots)
        {
            if (amount <= 0) return;
            if (!slot.HasItem() || slot.GetItem() != item) continue;
            int take = Mathf.Min(amount, slot.GetAmount());
            RemoveFromSlot(slot, take);
            amount -= take;
        }
    }
}
