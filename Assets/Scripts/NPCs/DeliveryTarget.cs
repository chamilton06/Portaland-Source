// ============================================================================
// DeliverTarget.cs
// Place on an NPC who is the target of a delivery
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

    bool playerInRange;

    public bool CanDeliver =>
        QuestLog.Instance.IsAccepted(quest) &&
        !quest.IsComplete &&
        inventory.CountItem(item) >= amount;

    void Update()
    {
        if (!playerInRange || OfferPopup.Instance.IsOpen) return;
        if (!Input.GetKeyDown(KeyCode.E)) return;

        prompt.SetActive(false);

        if (CanDeliver)
            OfferPopup.Instance.Show(deliverText, Deliver, null, OnClosed, "Hand Over", "Not yet");
        else
            OfferPopup.Instance.Show(idleText, null, null, OnClosed, "Okay", null);
    }

    void Deliver()
    {
        inventory.RemoveItem(item, amount);
        QuestLog.Instance.CompleteTask(quest, taskIndex);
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