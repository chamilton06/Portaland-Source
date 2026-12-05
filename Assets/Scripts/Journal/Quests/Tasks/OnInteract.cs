// ============================================================================
// OnInteract.cs
// Triggers when a player interacts with an NPC
// ============================================================================

using UnityEngine;

public class DeliveryTarget : MonoBehaviour
{
    public GameObject prompt;
    public Inventory inventory;

    [Header("Delivery")]
    public Quest quest;
    public int taskIndex = 0;
    public Item item;
    [Min(1)] public int amount = 1;

    [TextArea] public string deliverText = "Is that the iron? Perfect, hand it over.";
    [TextArea] public string idleText = "Fine weather for the crops.";

    [Header("Reward task (optional)")]
    public Quest rewardQuest;
    public int rewardTaskIndex;
    public int rewardRequiresTask = -1;   // task that must be done first, -1 = none
    public Item rewardItem;
    [Min(1)] public int rewardAmount = 1;
    [TextArea] public string rewardText = "You made it back! Here, take this for your trouble.";

    bool playerInRange;

    public bool CanDeliver =>
        QuestLog.Instance.IsAccepted(quest) &&
        !quest.IsComplete &&
        inventory.CountItem(item) >= amount;

    bool CanReward =>
        rewardQuest != null &&
        QuestLog.Instance.IsAccepted(rewardQuest) &&
        !QuestLog.Instance.IsTaskDone(rewardQuest, rewardTaskIndex) &&
        (rewardRequiresTask < 0 || QuestLog.Instance.IsTaskDone(rewardQuest, rewardRequiresTask));

    void Update()
    {
        if (!playerInRange || OfferPopup.Instance.IsOpen) return;
        if (!Input.GetKeyDown(KeyCode.E)) return;

        prompt.SetActive(false);

        if (CanDeliver)
            OfferPopup.Instance.Show(deliverText, Deliver, null, OnClosed, "Hand Over", "Not yet");
        else if (CanReward)
            GiveReward();
        else
            OfferPopup.Instance.Show(idleText, null, null, OnClosed, "Okay", null);
    }

    void Deliver()
    {
        inventory.RemoveItem(item, amount);
        QuestLog.Instance.CompleteTask(quest, taskIndex);
    }

        void GiveReward()
    {
        if (rewardItem != null) inventory.AddItem(rewardItem, rewardAmount);
        QuestLog.Instance.CompleteTask(rewardQuest, rewardTaskIndex);
        OfferPopup.Instance.Show(rewardText, null, null, OnClosed, "Thanks", null);
    }

    void OnClosed()
    {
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