// ============================================================================
// ToolSwing.cs
// When the player swings, hits the nearest tree/rock
//
// To use, put this script on the Player
// ============================================================================

using UnityEngine;

public class ToolSwing : MonoBehaviour
{
    public ToolType currentTool = ToolType.None;
    public float range = 2.5f;
    public int damage = 1;

    public TerrainResources terrainResources;

    public Inventory inventory;

    // hit effect
    public ParticleSystem hitPrefab;
    public float hitHeight = 1f;

    void Start()
    {
        if (terrainResources == null && Terrain.activeTerrain != null)
            terrainResources = Terrain.activeTerrain.GetComponent<TerrainResources>();
        if (inventory == null)
            inventory = GetComponent<Inventory>();
    }

    public void Swing()
    {
        Debug.Log($"[Gather] Swing. tool={currentTool}, terrain={(terrainResources != null)}, inventory={(inventory != null)}");
        if (currentTool == ToolType.None || terrainResources == null) return;

        var hit = terrainResources.Hit(SwingPoint(), range * 0.6f, currentTool, damage, out bool broken);
        if (hit == null) { return; }

        if (hit.requiredTool != currentTool)
        {
            Debug.Log($"Need a {hit.requiredTool} for {hit.name}");
            return;
        }

        PlayHitEffect();

        if (broken && inventory != null)
            foreach (var (item, n) in hit.Rewards())
            {
                inventory.AddItem(item, n);
            }
    }

    void PlayHitEffect()
    {
        if (hitPrefab == null) return;

        Vector3 point = SwingPoint() + Vector3.up * hitHeight;
        Vector3 direction = -transform.forward + Vector3.up * 0.5f;
        Instantiate(hitPrefab, point, Quaternion.LookRotation(direction));
    }

    // Point in front of the player, at their feet height (where tree/rock bases are).
    Vector3 SwingPoint()
    {
        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        return transform.position + fwd.normalized * (range * 0.5f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(SwingPoint(), range * 0.6f);
    }
}