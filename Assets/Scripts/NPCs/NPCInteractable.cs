using UnityEngine;

public class NPCInteractable : MonoBehaviour
{
    public GameObject prompt;
    public string offerText = "I'll forge you the best sword in the land, but you have to gather some materials first. Interested?";

    [Header("Quest given on Accept")]
    public Quest quest;
    public Quest requiredQuest;   // must be complete before this quest is offered
    public QuestTracker tracker;
    public JournalUI journal;

    [Header("Turn-in")]
    public Inventory inventory;
    public Item reward;
    public int returnTaskIndex = 2;   // "Bring the materials to the blacksmith"
    [TextArea] public string waitingText = "Still waiting on those materials.";
    [TextArea] public string readyText = "That's everything. Give me a moment at the forge... Here, your sword.";

    [Header("After quest")]
    public Quest followUpQuest;                 // given automatically on completion
    public Item followUpItem;                   // e.g. iron for the farmer
    [Min(1)] public int followUpAmount = 1;     // amount of the item

    [TextArea] public string followUpText = "One more thing. The farmer's been waiting on iron for his tools. Take it to him for me.";
    bool followUpPending;

    bool playerInRange;

    bool QuestAccepted => quest != null && QuestLog.Instance.IsAccepted(quest);
    bool QuestDone => quest != null && quest.IsComplete;

    void Update()
    {
        if (!playerInRange || OfferPopup.Instance.IsOpen) return;
        if (!Input.GetKeyDown(KeyCode.E)) return;
        if (TryGetComponent(out DeliveryTarget delivery) && delivery.CanDeliver) return;
        if (requiredQuest != null && !requiredQuest.IsComplete) return;
        if (QuestDone) return;   // shop takes over from here

        prompt.SetActive(false);

        if (!QuestAccepted)
            OfferPopup.Instance.Show(offerText, OnAccept, OnReject, OnClosed);
        else if (HasMaterials())
            OfferPopup.Instance.Show(readyText, OnComplete, null, OnClosed, "Finish", "Not yet");
        else
            OfferPopup.Instance.Show(waitingText, null, null, OnClosed, "Okay", null);
    }

    void OnAccept()
    {
        QuestLog.Instance.Accept(quest);
        journal.DiscoverEntry(quest);
        tracker.Pin(quest);
    }

    void OnReject() => Debug.Log($"{name}: offer rejected");

    // requirements come from the QuestTaskCollect components on this NPC
    bool HasMaterials()
    {
        foreach (QuestTaskCollect req in GetComponents<QuestTaskCollect>())
            if (req.quest == quest && inventory.CountItem(req.item) < req.amount) return false;
        return true;
    }

    void OnComplete()
    {
        foreach (QuestTaskCollect req in GetComponents<QuestTaskCollect>())
        {
            if (req.quest != quest) continue;
            inventory.RemoveItem(req.item, req.amount);
            QuestLog.Instance.CompleteTask(quest, req.taskIndex);   // in case they were gathered before accepting
        }

        inventory.AddItem(reward, 1);
        QuestLog.Instance.CompleteTask(quest, returnTaskIndex);

        followUpPending = followUpQuest != null;
    }

    void GiveFollowUp()
    {
        QuestLog.Instance.Accept(followUpQuest);
        journal.DiscoverEntry(followUpQuest);
        tracker.Pin(followUpQuest);
        if (followUpItem != null) inventory.AddItem(followUpItem, followUpAmount);
    }

    void OnClosed()
    {
        if (followUpPending)
        {
            followUpPending = false;
            OfferPopup.Instance.Show(followUpText, GiveFollowUp, null, OnClosed, "Okay", null);
            return;
        }
        if (playerInRange) prompt.SetActive(true);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.transform.root.CompareTag("Player")) return;
        playerInRange = true;
        if (!OfferPopup.Instance.IsOpen) prompt.SetActive(true);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.transform.root.CompareTag("Player")) return;
        playerInRange = false;
        prompt.SetActive(false);
    }
}