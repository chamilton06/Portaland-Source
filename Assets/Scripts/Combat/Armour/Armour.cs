using UnityEngine;

public enum ArmourSlot { FullSet, Helmet }

// An armour item. Wear it by hovering over it in the inventory and pressing 7 (see PlayerArmour).
// A full set swaps the whole character for the armoured model, a helmet goes on the head.
// You can wear one full set and one helmet at the same time.
[CreateAssetMenu(fileName = "Armour", menuName = "New Armour")]
public class Armour : Equipment
{
    public ArmourSlot slot = ArmourSlot.FullSet;

    [Tooltip("Percent of enemy damage this blocks. A set and a helmet add together (capped in PlayerArmour).")]
    [Range(0f, 60f)] public float damageReduction = 20f;

    [Tooltip("The armoured character model for a full set, or the helmet model for a helmet.")]
    public GameObject armourModel;

    [Tooltip("Full sets only: parts of the armour model to hide, by the start of their name. A mesh part is " +
             "switched off. A bone is shrunk to nothing, which hides everything attached to it. For example the " +
             "Crusader's mace hangs off the bone 'stick_of_a_club1', so 'stick_of_a_club' hides the mace.")]
    public string[] hiddenParts = new string[0];

    [Tooltip("Percent extra damage your attacks do while it's worn, for armour with weapons built in, like the " +
             "Juggernaut's mace fists. A set and a helmet add together.")]
    [Range(0f, 100f)] public float damageBonus = 0f;

    [Header("Helmets only")]
    [Tooltip("Hide the hair and beard while it's on.")]
    public bool hidesHair = true;
    [Tooltip("Where the helmet sits on the head bone, in metres. Tune it in Play mode, it saves on the asset.")]
    public Vector3 helmetOffset = new Vector3(0f, 0.1f, 0f);
    public Vector3 helmetRotation = Vector3.zero;
    [Min(0.01f)] public float helmetScale = 1f;

    // Hides the Hidden Parts on a copy of the armour model (used when it's worn and for the icon).
    public void HideParts(GameObject model)
    {
        foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
        {
            if (!IsHidden(part.name)) continue;
            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null) renderer.enabled = false;
            else part.localScale = Vector3.zero;
        }
    }

    private bool IsHidden(string name)
    {
        foreach (string part in hiddenParts)
            if (!string.IsNullOrEmpty(part) && name.StartsWith(part)) return true;
        return false;
    }

    public override string GetStatsText()
    {
        string text = StatLine("Damage reduction", damageReduction.ToString("0") + "%", "#1565C0");
        if (damageBonus > 0f) text += StatLine("Damage bonus", "+" + damageBonus.ToString("0") + "%", "#C62828");
        text += StatLine("Slot", slot == ArmourSlot.FullSet ? "Full set" : "Helmet");
        return text + base.GetStatsText();
    }
}
