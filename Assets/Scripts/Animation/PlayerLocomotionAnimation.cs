using UnityEngine;

// Reads movement after PlayerMovement has moved the controller. No movement input lives here.
[RequireComponent(typeof(CharacterController), typeof(PlayerMovement))]
public class PlayerLocomotionAnimation : MonoBehaviour
{
    public Animator characterAnimator;
    [Min(0f)] public float blendTime = 0.12f;
    [Min(0f)] public float groundGraceTime = 0.08f;
    public Transform rollFacing;

    [Header("Stride")]
    // How fast each movement clip actually travels when it plays at normal speed, in metres per
    // second. The legs only look right when the character moves at about this speed. Normal
    // movement uses the walk and jog (like Elden Ring, where the default move is a jog) and only
    // sprinting uses the sprint clip. Each clip is sped up or slowed down so its stride covers
    // the distance actually moved. If the feet look like they're sliding forwards, lower the
    // number for that gait. If the legs look too fast, raise it.
    [Min(0.1f)] public float walkClipSpeed = 1.6f;
    [Min(0.1f)] public float jogClipSpeed = 4.5f;
    [Min(0.1f)] public float sprintClipSpeed = 6.2f;
    [Tooltip("The most a clip is sped up to keep up with the player.")]
    [Min(1f)] public float maxPlayback = 1.8f;
    [Tooltip("How fast the body turns to face the way it's moving (when not locked on).")]
    [Min(0f)] public float moveTurnSpeed = 720f;

    private CharacterController controller;
    private PlayerMovement movement;
    private PlayerStats stats;
    private PlayerLockOn lockOn;
    private PlayerCombat combat;
    private PlayerDefence defence;
    private static readonly int Speed = Animator.StringToHash("Speed");
    private static readonly int Grounded = Animator.StringToHash("Grounded");
    private static readonly int VerticalSpeed = Animator.StringToHash("VerticalSpeed");
    private static readonly int Crouching = Animator.StringToHash("Crouching");
    private static readonly int CrouchSpeed = Animator.StringToHash("CrouchSpeed");
    private static readonly int MoveX = Animator.StringToHash("MoveX");
    private static readonly int MoveZ = Animator.StringToHash("MoveZ");
    private static readonly int CrouchX = Animator.StringToHash("CrouchX");
    private static readonly int CrouchZ = Animator.StringToHash("CrouchZ");
    private static readonly int Rolling = Animator.StringToHash("Rolling");
    private static readonly int RollRate = Animator.StringToHash("RollRate");
    private static readonly int LocomotionRate = Animator.StringToHash("LocomotionRate");
    // Where the walk, jog and sprint clips sit on the Speed blend tree in RangerDirectional.
    private const float WalkThreshold = 5f, JogThreshold = 7f, SprintThreshold = 9f;
    private float timeInAir;
    private bool hasCrouchParameters;
    private bool hasDirectionalParameters;
    private bool hasCrouchDirections;
    private bool hasRollParameters;
    private bool hasLocomotionRate;
    private bool hasDeathLayer;
    private Quaternion restingVisualRotation;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<PlayerMovement>();
        stats = GetComponent<PlayerStats>();
        lockOn = GetComponent<PlayerLockOn>();
        combat = GetComponent<PlayerCombat>();
        defence = GetComponent<PlayerDefence>();
        if (rollFacing != null) restingVisualRotation = rollFacing.localRotation;
        if (characterAnimator != null)
        {
            characterAnimator.applyRootMotion = false;
            // Stand the model on the ground instead of floating (see CharacterGrounding).
            CharacterGrounding.PutFeetOnGround(characterAnimator.transform, controller);
            bool hasCrouching = false;
            bool hasCrouchSpeed = false;
            bool hasMoveX = false, hasMoveZ = false, hasCrouchX = false, hasCrouchZ = false;
            bool hasRolling = false, hasRollRate = false;
            foreach (AnimatorControllerParameter parameter in characterAnimator.parameters)
            {
                if (parameter.nameHash == Crouching && parameter.type == AnimatorControllerParameterType.Bool) hasCrouching = true;
                if (parameter.nameHash == CrouchSpeed && parameter.type == AnimatorControllerParameterType.Float) hasCrouchSpeed = true;
                if (parameter.nameHash == Rolling && parameter.type == AnimatorControllerParameterType.Bool) hasRolling = true;
                if (parameter.nameHash == RollRate && parameter.type == AnimatorControllerParameterType.Float) hasRollRate = true;
                if (parameter.type != AnimatorControllerParameterType.Float) continue;
                if (parameter.nameHash == MoveX) hasMoveX = true;
                if (parameter.nameHash == MoveZ) hasMoveZ = true;
                if (parameter.nameHash == CrouchX) hasCrouchX = true;
                if (parameter.nameHash == CrouchZ) hasCrouchZ = true;
                if (parameter.nameHash == LocomotionRate) hasLocomotionRate = true;
            }
            hasCrouchParameters = hasCrouching && hasCrouchSpeed;
            hasDirectionalParameters = hasMoveX && hasMoveZ;
            hasCrouchDirections = hasCrouchX && hasCrouchZ;
            hasRollParameters = hasRolling && hasRollRate;
            hasDeathLayer = characterAnimator.GetLayerIndex("Death") >= 0;
            if (!hasCrouchParameters)
                Debug.LogWarning("Ranger crouch setup is missing. Stop Play mode and run Tools > Portaland > Prepare Ranger Movement Test, then save the test scene.", this);
        }
    }

    void Update()
    {
        if (characterAnimator == null) return;
        bool canAnimate = movement.isActiveAndEnabled && (stats == null || !stats.IsDead());
        // Freeze on death, unless the controller has a Death layer to play the death animation.
        bool dead = stats != null && stats.IsDead();
        characterAnimator.speed = canAnimate || (dead && hasDeathLayer) ? 1f : 0f;
        float verticalSpeed = canAnimate ? controller.velocity.y : 0f;
        timeInAir = controller.isGrounded ? 0f : timeInAir + Time.deltaTime;
        // Tiny drops on slopes shouldn't flicker into the falling pose. Jumps respond straight away.
        bool grounded = controller.isGrounded || (verticalSpeed <= 0f && timeInAir < groundGraceTime);
        characterAnimator.SetBool(Grounded, grounded);
        characterAnimator.SetFloat(VerticalSpeed, verticalSpeed);
        if (hasRollParameters)
        {
            characterAnimator.SetBool(Rolling, canAnimate && movement.IsRolling);
            // The roll state uses clip.length as its base speed, so this matches gameplay duration.
            characterAnimator.SetFloat(RollRate, 1f / Mathf.Max(0.1f, movement.rollDuration));
        }
        // Wall collisions reduce actual speed, so pushing a wall won't play a full sprint.
        float speed = canAnimate ? Vector3.ProjectOnPlane(controller.velocity, Vector3.up).magnitude : 0f;
        // Speed picks the gait on the blend tree and LocomotionRate speeds the clip up when the
        // player is faster than even the sprint clip, so the stride always matches the movement.
        bool sprinting = movement.IsSprinting;
        characterAnimator.SetFloat(Speed, GaitFor(speed, sprinting), blendTime, Time.deltaTime);
        if (hasLocomotionRate)
            characterAnimator.SetFloat(LocomotionRate, PlaybackFor(speed, sprinting), blendTime, Time.deltaTime);
        Vector3 localVelocity = canAnimate ? transform.InverseTransformDirection(
            Vector3.ProjectOnPlane(controller.velocity, Vector3.up)) : Vector3.zero;
        // Like Elden Ring: when not locked on, the body turns to face the way it's moving (see
        // LateUpdate) and the legs play a straight walk, jog or sprint. Strafing and walking
        // backwards are only used while locked on. Mixing the forward jog with the sideways
        // strafe clip (from a different animation pack) looked twisted.
        if (FacesMovement()) localVelocity = Vector3.forward * localVelocity.magnitude;
        // These directions follow Player facing, including when the camera turns.
        // Clamp sprint to the forward edge; the forward speed tree still selects the sprint clip.
        if (hasDirectionalParameters)
            SetDirection(MoveX, MoveZ, localVelocity, Mathf.Max(0.01f, movement.walkSpeed));
        if (hasCrouchDirections)
            SetDirection(CrouchX, CrouchZ, localVelocity, Mathf.Max(0.01f, movement.crouchSpeed));
        if (hasCrouchParameters)
        {
            characterAnimator.SetBool(Crouching, movement.IsCrouching);
            characterAnimator.SetFloat(CrouchSpeed, speed / Mathf.Max(0.01f, movement.crouchSpeed), blendTime, Time.deltaTime);
        }
    }

    // Turns a real speed in m/s into a spot on the Speed blend tree. Below walking pace it
    // blends from idle into the walk, then into the jog. Without sprinting it stops at the jog,
    // so normal movement never looks like a slowed-down sprint. Sprinting blends on into the
    // sprint clip.
    private float GaitFor(float speed, bool sprinting)
    {
        if (speed <= walkClipSpeed) return WalkThreshold * speed / walkClipSpeed;
        if (speed <= jogClipSpeed || !sprinting)
            return Mathf.Lerp(WalkThreshold, JogThreshold, Mathf.InverseLerp(walkClipSpeed, jogClipSpeed, speed));
        return Mathf.Lerp(JogThreshold, SprintThreshold, Mathf.InverseLerp(jogClipSpeed, sprintClipSpeed, speed));
    }

    // Normal playback until the player is faster than the top clip for what they're doing (jog
    // normally, sprint when sprinting), then the legs speed up to keep up.
    private float PlaybackFor(float speed, bool sprinting) =>
        Mathf.Clamp(speed / (sprinting ? sprintClipSpeed : jogClipSpeed), 1f, maxPlayback);

    // True when the body should face the way the player moves instead of where the camera looks.
    private bool FacesMovement() =>
        rollFacing != null && !movement.IsRolling && (lockOn == null || !lockOn.IsLockedOn) && !IsFighting();

    // Attacking or blocking always faces where the camera looks, so hits go where you aim.
    private bool IsFighting() =>
        (combat != null && combat.IsAttacking) || (defence != null && defence.IsBlocking);

    private void SetDirection(int xParameter, int zParameter, Vector3 velocity, float referenceSpeed)
    {
        Vector2 direction = Vector2.ClampMagnitude(new Vector2(velocity.x, velocity.z) / referenceSpeed, 1f);
        characterAnimator.SetFloat(xParameter, direction.x, blendTime, Time.deltaTime);
        characterAnimator.SetFloat(zParameter, direction.y, blendTime, Time.deltaTime);
    }

    void LateUpdate()
    {
        if (rollFacing == null) return;
        Quaternion target = restingVisualRotation;
        float turnSpeed = 1080f;
        Vector3 flatVelocity = Vector3.ProjectOnPlane(controller.velocity, Vector3.up);
        if (hasRollParameters && movement.IsRolling && movement.RollDirection.sqrMagnitude > 0.001f)
        {
            Vector3 direction = transform.InverseTransformDirection(movement.RollDirection);
            target = Quaternion.LookRotation(direction, Vector3.up) * restingVisualRotation;
        }
        else if (FacesMovement())
        {
            // Face the way we're moving. When we stop, keep facing that way instead of snapping
            // back to the camera, until the player attacks, blocks or locks on.
            if (flatVelocity.sqrMagnitude > 0.04f)
            {
                Vector3 direction = transform.InverseTransformDirection(flatVelocity);
                target = Quaternion.LookRotation(direction, Vector3.up) * restingVisualRotation;
            }
            else target = rollFacing.localRotation;
            turnSpeed = moveTurnSpeed;
        }
        // Turn only the model, keeping camera and weapon pivot upright.
        rollFacing.localRotation = Quaternion.RotateTowards(rollFacing.localRotation, target, turnSpeed * Time.deltaTime);
    }

    void OnDisable()
    {
        if (characterAnimator == null) return;
        characterAnimator.SetFloat(Speed, 0f);
        characterAnimator.SetFloat(VerticalSpeed, 0f);
        if (hasDirectionalParameters) { characterAnimator.SetFloat(MoveX, 0f); characterAnimator.SetFloat(MoveZ, 0f); }
        if (hasCrouchDirections) { characterAnimator.SetFloat(CrouchX, 0f); characterAnimator.SetFloat(CrouchZ, 0f); }
        if (hasRollParameters) characterAnimator.SetBool(Rolling, false);
        if (hasLocomotionRate) characterAnimator.SetFloat(LocomotionRate, 1f);
        if (rollFacing != null) rollFacing.localRotation = restingVisualRotation;
        characterAnimator.speed = 0f;
    }
}
