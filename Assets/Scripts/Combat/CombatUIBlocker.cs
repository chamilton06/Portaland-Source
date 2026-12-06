// ============================================================================
// CombatUIBlocker.cs
// Put on any UI root, when open blocks combat moves (like sword swinging)
// ============================================================================

using UnityEngine;

public class CombatUIBlocker : MonoBehaviour
{
    private void OnEnable() => MenuState.SetOpen(this, true);
    private void OnDisable() => MenuState.SetOpen(this, false);
}