// ============================================================================
// NPCTrader.cs
// Holds an NPC's shop and stock. Opened by QuestNPC (On Accept → OpenMenu).
//
// To use, drag onto any NPC.
// ============================================================================

using UnityEngine;

public class NPCTrader : MonoBehaviour
{
    public Shop shop;
    public Inventory inventory;

    int[] stockLeft;   // runtime copy so play mode never edits the Shop asset

    void Start()
    {
        if (inventory == null)
            inventory = FindFirstObjectByType<Inventory>();

        stockLeft = new int[shop.offers.Count];
        for (int i = 0; i < stockLeft.Length; i++)
            stockLeft[i] = shop.offers[i].stock;
    }

    public void OpenMenu() => TradeMenu.Instance.Open(this);

    public int StockLeft(int offerIndex) => stockLeft[offerIndex];

    public void UseStock(int offerIndex)
    {
        if (stockLeft[offerIndex] > 0) stockLeft[offerIndex]--;
    }

    // close the menu if the player walks away mid-trade
    void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerStats>() == null) return;
        if (TradeMenu.Instance.IsOpen && TradeMenu.Instance.Trader == this)
            TradeMenu.Instance.Close();
    }
}