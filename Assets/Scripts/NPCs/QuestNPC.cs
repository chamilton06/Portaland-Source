// ============================================================================
// QuestNPC.cs
// Replacement to the original NPCInteractable. 
// ============================================================================

using UnityEngine;
using UnityEngine.Events;

// Data-driven NPC. When the player presses E, plays the first entry
// (top to bottom) whose conditions pass. Needs a trigger collider.
public class QuestNPC : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public string label;                        // Inspector name only, e.g. "Offer", "Turn in"

        [Header("Show when")]
        public QuestCondition[] conditions;         // all must pass
        public ItemAmount[] requiredItems;          // player must be carrying these

        [Header("Dialogue")]
        [TextArea(2, 4)] public string text;        // empty = no popup, run actions straight away
        public string acceptLabel = "Okay";
        public string declineLabel;                 // empty = single button

        [Header("On accept")]
        public Quest acceptQuest;                   // accepted, added to journal, pinned
        public bool takeRequiredItems;              // removes Required Items
        public Quest taskQuest;
        public int[] completeTasks;                 // task indices on Task Quest
        public ItemAmount[] giveItems;
        public bool openShop;                       // opens this NPC's NPCTrader menu
        public UnityEvent onAccept;                 
        public int nextEntry = -1;                  // played right after this closes, conditions ignored
    }

    public GameObject prompt;
    public Inventory inventory;
    public QuestTracker tracker;
    public JournalUI journal;
    public Entry[] entries;

    bool playerInRange;
    int pendingNext = -1;

    void Update()
    {
        bool busy = OfferPopup.Instance.IsOpen || (TradeMenu.Instance != null && TradeMenu.Instance.IsOpen);
        if (playerInRange) prompt.SetActive(!busy && FindEntry() != null);
        if (!playerInRange || busy) return;
        if (!Input.GetKeyDown(KeyCode.E)) return;

        Entry entry = FindEntry();
        if (entry != null) Play(entry);
    }

    Entry FindEntry()
    {
        foreach (Entry e in entries)
            if (QuestCondition.AllMet(e.conditions) && HasItems(e.requiredItems)) return e;
        return null;
    }

    bool HasItems(ItemAmount[] items)
    {
        foreach (ItemAmount i in items)
            if (i.item != null && inventory.CountItem(i.item) < i.amount) return false;
        return true;
    }

    void Play(Entry e)
    {
        if (string.IsNullOrEmpty(e.text))
        {
            Run(e);
            OnClosed();
            return;
        }

        prompt.SetActive(false);
        string decline = string.IsNullOrEmpty(e.declineLabel) ? null : e.declineLabel;
        OfferPopup.Instance.Show(e.text, () => Run(e), null, OnClosed, e.acceptLabel, decline);
    }

    void Run(Entry e)
    {
        if (e.acceptQuest != null)
        {
            QuestLog.Instance.Accept(e.acceptQuest);
            if (journal != null) journal.DiscoverEntry(e.acceptQuest);
            if (tracker != null) tracker.Pin(e.acceptQuest);
        }

        if (e.takeRequiredItems)
            foreach (ItemAmount i in e.requiredItems)
                if (i.item != null) inventory.RemoveItem(i.item, i.amount);

        if (e.taskQuest != null)
            foreach (int t in e.completeTasks)
                QuestLog.Instance.CompleteTask(e.taskQuest, t);

        foreach (ItemAmount i in e.giveItems)
            if (i.item != null) inventory.AddItem(i.item, i.amount);

        if (e.openShop && TryGetComponent(out NPCTrader trader)) trader.OpenMenu();
        e.onAccept?.Invoke();
        pendingNext = e.nextEntry;
    }

    void OnClosed()
    {
        if (pendingNext >= 0 && pendingNext < entries.Length)
        {
            Entry next = entries[pendingNext];
            pendingNext = -1;
            Play(next);
            return;
        }

        pendingNext = -1;
        if (playerInRange) prompt.SetActive(true);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerStats>() == null) return;
        playerInRange = true;
        if (!OfferPopup.Instance.IsOpen) prompt.SetActive(true);
    }

    void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerStats>() == null) return;
        playerInRange = false;
        prompt.SetActive(false);
    }
}