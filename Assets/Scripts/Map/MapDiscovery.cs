using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// put on a building or village next to its MapMarker
// walk close the first time = drawn on the map, card pops, lore page goes in notes
public class MapDiscovery : MonoBehaviour
{
    public string placeName = "Old Church";   // shows on the card
    public JournalEntry loreEntry;            // notes page, starts unlocked off
    public float radius = 20f;                // how close counts as found

    public bool IsDiscovered { get; private set; }
    public static event System.Action<MapDiscovery> Discovered;   // map redraws on this

    Transform player;
    JournalUI journal;

    void Start()
    {
        PlayerStats p = FindFirstObjectByType<PlayerStats>();
        if (p != null) player = p.transform;
        journal = FindFirstObjectByType<JournalUI>();
    }

    void Update()
    {
        if (IsDiscovered || player == null) return;
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < radius * radius) Discover();
    }

    public void Discover()
    {
        if (IsDiscovered) return;
        IsDiscovered = true;
        if (journal != null)
        {
            if (journal.toast != null) journal.toast.Show("Map updated", placeName);
            journal.DiscoverEntry(loreEntry);   // adds NEW! + its own journal card
        }
        Discovered?.Invoke(this);
    }

    // cyan = discover radius
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}