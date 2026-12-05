// ============================================================================
// CageDoor.cs
// Opens the door of the cage, provided the creature is vanquished.
// ============================================================================

using UnityEngine;

public class CageDoorTrigger : MonoBehaviour
{
    public Transform hinge;
    public float openAngle = 100f;
    public float speed = 120f;

    public Quest quest;
    public int requiredTask = 0;   // task that must be complete, 0 = first task

    private bool open;

    void Update()
    {
        if (open)
            hinge.localRotation = Quaternion.RotateTowards(hinge.localRotation, Quaternion.Euler(0, openAngle, 0), speed * Time.deltaTime);
    }

    void OnTriggerStay(Collider other)
    {
        if (open || !other.CompareTag("Player")) return;    // only the player can open it
        if (QuestLog.Instance == null || !QuestLog.Instance.IsTaskDone(quest, requiredTask)) return;    // quest task has to be complete first.
        open = true;
    }
}