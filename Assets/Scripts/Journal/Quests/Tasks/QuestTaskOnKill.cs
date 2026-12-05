// ============================================================================
// QuestTaskOnKill.cs
// Quest task that is marked 'complete' upon the death of an enemy.
// ============================================================================

using UnityEngine;

public class QuestTaskKill : MonoBehaviour
{
    public Quest quest;
    public int taskIndex;
    public int requiresTask = -1;   // task that must be done first, -1 = none

    // call this from your death code instead if enemies are disabled/pooled rather than destroyed
    public void Complete()
    {
        if (QuestLog.Instance == null || !QuestLog.Instance.IsAccepted(quest)) return;
        if (requiresTask >= 0 && !QuestLog.Instance.IsTaskDone(quest, requiresTask)) return;

        QuestLog.Instance.CompleteTask(quest, taskIndex);
    }
    
    void Start()
    {
        if (TryGetComponent(out Health health)) health.onDeath.AddListener(Complete);
    }

    void OnDestroy()
    {
        // skip when the scene is unloading (quitting play mode, changing scene)
        if (!gameObject.scene.isLoaded) return;
        Complete();
    }
}
