// ============================================================================
// Teleport.cs
// Loads a scene when the player enters the collider.
// ============================================================================

using UnityEngine;
using UnityEngine.SceneManagement;

// On the arch. Shows the portal and gem and allows teleporting once the conditions pass.
public class SceneTeleporter : MonoBehaviour
{
    public string sceneName;
    public GameObject portal;
    public GameObject gem;
    public QuestCondition[] conditions;     // e.g. GemQuest = Completed

    bool used;

    void Update()
    {
        bool open = QuestCondition.AllMet(conditions);
        SetVisible(portal, open);
        SetVisible(gem, open);
    }

    void SetVisible(GameObject go, bool show)
    {
        if (go != null && go.activeSelf != show) go.SetActive(show);
    }

    void OnTriggerEnter(Collider other)
    {
        if (used || other.GetComponentInParent<PlayerStats>() == null) return;
        if (!QuestCondition.AllMet(conditions)) return;

        used = true;
        SceneManager.LoadScene(sceneName);
    }
}