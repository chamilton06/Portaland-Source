using UnityEngine;

// Moves PlayerCombat's WeaponPivot into the character's right hand, so the weapon follows
// the animations instead of floating beside the player. Add it to the Player beside PlayerCombat.
[RequireComponent(typeof(PlayerCombat))]
public class WeaponHandSocket : MonoBehaviour
{
    [Tooltip("The character model's Animator. It needs a Humanoid Avatar. Found automatically if left empty.")]
    public Animator characterAnimator;

    [Header("Automatic grip (needs finger bones)")]
    [Tooltip("Works out the grip from the knuckles, so the handle sits across the closed fist and the blade comes out " +
             "on the thumb side. Turn off to place the weapon with Grip Position and Grip Rotation below instead.")]
    public bool autoGrip = true;
    [Tooltip("Moves the grip in metres, along the grip's own axes: X = toward the knuckles, Y = along the blade, Z = into the palm.")]
    public Vector3 autoGripNudge = Vector3.zero;
    [Tooltip("Turns the weapon in the fist, in degrees: X tips the blade forward or back, Y twists it, Z tips it sideways.")]
    public Vector3 autoGripTilt = Vector3.zero;

    [Header("Manual grip (when Auto Grip is off or there are no finger bones)")]
    [Tooltip("Where the grip sits relative to the hand bone. Adjust in Play mode, then copy the values back.")]
    public Vector3 gripPosition = new Vector3(0f, 0.08f, 0.03f);
    [Tooltip("How the weapon is turned in the hand. Adjust in Play mode, then copy the values back.")]
    public Vector3 gripRotation = new Vector3(90f, 0f, 0f);

    [Header("Sprinting")]
    [Tooltip("The sprint animation pumps the arms up by the face, so an upright sword went through the head. " +
             "While sprinting the blade is carried trailing behind and down instead, like in Elden Ring.")]
    public bool lowerWhileSprinting = true;
    [Tooltip("How far below level the blade points while sprinting, in degrees (0 = straight back, 90 = straight down).")]
    [Range(0f, 90f)] public float sprintBladeAngle = 40f;
    [Tooltip("How fast the blade lowers and comes back up.")]
    [Min(0.1f)] public float sprintBlendSpeed = 6f;

    [Tooltip("Draws the grip in the Scene view (and the Game view with Gizmos on) to help tune it: " +
             "yellow ball = where the hand holds, green = blade direction, red = blade edge, blue = flat of the blade.")]
    public bool showGripMarker = false;

    private PlayerCombat combat;
    private Transform hand;
    private bool hasFistGrip;
    private FistGrip fist;
    private Vector3 weaponSize;   // the weapon's real size in the first hand, kept when it changes hands
    private bool hasWeaponSize;
    private PlayerMovement movement;
    private float sprintAmount;   // 0 = normal grip, 1 = fully lowered for sprinting

    private void Awake()
    {
        combat = GetComponent<PlayerCombat>();
        movement = GetComponent<PlayerMovement>();
        if (characterAnimator == null) characterAnimator = GetComponentInChildren<Animator>();
        UseAnimator(characterAnimator);
    }

    // Moves the weapon into this model's right hand. Called again by PlayerArmour when a full
    // armour set swaps the character model, so the weapon goes into the armour's hand.
    public void UseAnimator(Animator animator)
    {
        characterAnimator = animator;
        hand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;

        if (hand == null || combat.weaponPivot == null)
        {
            Debug.LogWarning("Weapon Hand Socket needs a Humanoid character Animator and PlayerCombat's Weapon Pivot. The weapon stays on the old pivot.", this);
            enabled = false;
            return;
        }

        hasFistGrip = FistGrip.TryMeasure(characterAnimator, hand, out fist);
        if (autoGrip && !hasFistGrip)
            Debug.LogWarning("Auto Grip needs the right hand's index, middle and little finger bones. Using Grip Position and Grip Rotation instead.", this);

        // Combat stops posing the pivot by code once the hand carries it.
        combat.weaponFollowsHand = true;
        combat.weaponPivot.SetParent(hand, false);
        // Armour models have hand bones at different scales, which would shrink or blow up the
        // weapon (the sword was huge in the Solus armour). So the weapon keeps the size it had in
        // the player's own hand.
        if (!hasWeaponSize)
        {
            weaponSize = combat.weaponPivot.lossyScale;
            hasWeaponSize = true;
        }
        else
        {
            Vector3 handScale = hand.lossyScale;
            combat.weaponPivot.localScale = new Vector3(
                weaponSize.x / Mathf.Max(0.0001f, Mathf.Abs(handScale.x)),
                weaponSize.y / Mathf.Max(0.0001f, Mathf.Abs(handScale.y)),
                weaponSize.z / Mathf.Max(0.0001f, Mathf.Abs(handScale.z)));
        }
        enabled = true;
        ApplyGrip();
    }

    // Applied every frame so the grip can be tuned live in the Inspector.
    private void LateUpdate()
    {
        ApplyGrip();
        LowerForSprint();
    }

    // Turns the blade to trail behind and down while sprinting. It's worked out from the player's
    // facing rather than the hand, so it looks the same whatever the arms are doing.
    private void LowerForSprint()
    {
        bool sprinting = lowerWhileSprinting && movement != null && movement.IsSprinting && !combat.IsAttacking;
        sprintAmount = Mathf.MoveTowards(sprintAmount, sprinting ? 1f : 0f, sprintBlendSpeed * Time.deltaTime);
        if (sprintAmount <= 0f) return;

        // The model turns to face the way you run (the Player object itself doesn't), so use its facing.
        Transform body = characterAnimator != null ? characterAnimator.transform : transform;
        float angle = sprintBladeAngle * Mathf.Deg2Rad;
        Vector3 trailing = -body.forward * Mathf.Cos(angle) - body.up * Mathf.Sin(angle);
        Transform pivot = combat.weaponPivot;
        Quaternion held = pivot.rotation;
        Quaternion lowered = Quaternion.FromToRotation(held * Vector3.up, trailing) * held;   // the blade runs along the pivot's up
        pivot.rotation = Quaternion.Slerp(held, lowered, sprintAmount);
    }

    private void ApplyGrip()
    {
        Vector3 scale = hand.lossyScale;
        Vector3 metresToLocal = new Vector3(
            1f / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
            1f / Mathf.Max(0.0001f, Mathf.Abs(scale.y)),
            1f / Mathf.Max(0.0001f, Mathf.Abs(scale.z)));

        if (autoGrip && hasFistGrip)
        {
            Vector3 nudge = fist.knuckleAxis * autoGripNudge.x + fist.bladeAxis * autoGripNudge.y + fist.palmAxis * autoGripNudge.z;
            combat.weaponPivot.localPosition = fist.centre + Vector3.Scale(nudge, metresToLocal);
            combat.weaponPivot.localRotation = fist.rotation * Quaternion.Euler(autoGripTilt);
            return;
        }

        // Grip Position is in metres, so divide out any scale the hand bone carries.
        combat.weaponPivot.localPosition = Vector3.Scale(gripPosition, metresToLocal);
        combat.weaponPivot.localRotation = Quaternion.Euler(gripRotation);
    }

    private void OnDrawGizmos()
    {
        if (!showGripMarker || combat == null || combat.weaponPivot == null) return;
        Transform pivot = combat.weaponPivot;
        Vector3 grip = pivot.position;

        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(grip, 0.025f);
        Gizmos.color = Color.green;
        Gizmos.DrawLine(grip, grip + pivot.up * 0.6f);
        Gizmos.color = Color.red;
        Gizmos.DrawLine(grip, grip + pivot.right * 0.2f);
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(grip, grip + pivot.forward * 0.2f);

        // The hand bone itself, to compare against the grip.
        if (hand != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(hand.position, 0.035f);
        }
    }
}
