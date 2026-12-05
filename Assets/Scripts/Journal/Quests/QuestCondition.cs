// ============================================================================
// QuestCondition.cs
// Checks that a condition is met according to QuestLog. Leave Quest empty
// and the check always passes.
// ============================================================================

using UnityEngine;

[System.Serializable]
public struct QuestCondition
{
    public enum State { Accepted, NotAccepted, TaskDone, TaskNotDone, Complete, NotComplete }

    public Quest quest;
    public State state;
    public int taskIndex;   // only used by TaskDone / TaskNotDone

    public bool IsMet()
    {
        if (quest == null) return true;

        QuestLog log = QuestLog.Instance;
        if (log == null) return false;

        switch (state)
        {
            case State.Accepted:    return log.IsAccepted(quest);
            case State.NotAccepted: return !log.IsAccepted(quest);
            case State.TaskDone:    return log.IsTaskDone(quest, taskIndex);
            case State.TaskNotDone: return !log.IsTaskDone(quest, taskIndex);
            case State.Complete:    return log.IsComplete(quest);
            case State.NotComplete: return !log.IsComplete(quest);
        }
        return false;
    }

    // true if every condition in the list passes (an empty list passes)
    public static bool AllMet(QuestCondition[] conditions)
    {
        if (conditions == null) return true;
        foreach (QuestCondition c in conditions)
            if (!c.IsMet()) return false;
        return true;
    }
}