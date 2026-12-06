// ============================================================================
// CombatUIBlocker.cs
// Put on any UI root, when open blocks combat moves (like sword swinging)
// ============================================================================

using UnityEngine;

public class CombatUIBlocker : MonoBehaviour
{
    public static int OpenCount { get; private set; }
    public static bool AnyOpen => OpenCount > 0;

    private void OnEnable() => OpenCount++;
    private void OnDisable() => OpenCount--;
}