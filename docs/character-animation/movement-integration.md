# First playable Ranger test

Added 3 November 2026. This connects ground locomotion to the existing controller in a
separate scene. Unity compilation and scene/controller generation are confirmed by the
Editor log and generated files. Kartikeya reports that the Ranger movement test works.
This is a ground-movement checkpoint; it doesn't mean all character animations are finished.

## Remaining work

- Finish and check jumping, falling and landing.
- Validate the new [crouch poses and optional capsule resizing](crouch-animation.md).
- Add sideways and backwards locomotion animations.
- Integrate animations for existing combat, including weapon/hand alignment, attacks and
  guarding. New combat mechanics aren't implied by this list.
- Check rolling and repeat gameplay tests on the female character.

## Where things are

| Location | What it does |
| --- | --- |
| `Assets/Editor/PrepareRangerMovementTest.cs` | Copies the saved Prototype and sets up the character in the copy |
| `Assets/Scripts/Animation/PlayerLocomotionAnimation.cs` | Reads CharacterController velocity and sends horizontal speed to the Animator |
| `Assets/Scenes/Archives/Tests/RangerMovementTest.unity` | Generated gameplay test scene |
| `Assets/Animations/Player/RangerLocomotion.controller` | Generated copy of the preview controller, with movement-speed thresholds |
| Hierarchy: `Player → CharacterVisual → PlayerRangerMale` | Generated character placement in the test scene |

The last two asset files and the Hierarchy setup are created when the Editor helper runs.
Run the helper explicitly from
**Tools → Portaland → Prepare Ranger Movement Test** outside Play mode.
If the test scene already exists, it keeps your saved changes and doesn't rebuild it.

## Running it

1. Return to Unity and wait for compilation. Check for `Ranger movement test ready` in
   the Console. If there's an error, read it before continuing.
2. Save any scene work you want to keep, then open
   **Assets → Scenes → Tests → RangerMovementTest**.
3. Press Play and click the Game view. Close inventory with Tab if needed.
4. Use WASD and the mouse. Hold Shift while moving forwards to sprint.
5. Check starting, stopping and pushing against a wall. Speed should drop when blocked.
6. Stop Play mode when finished; record any animation or gameplay problems.

## What changed in the copy

The original Player root, collider, movement script, turning, stats, defence and combat
components stay on the same object. Existing UI, equipment and camera references are kept.
Only the capsule's MeshRenderer is hidden; its CharacterController stays enabled.
The three named standalone model previews are removed from the copied scene.

CharacterVisual sits at the controller's centre and the character is fitted to its height.
The characters were floating a bit off the ground so I added `CharacterGrounding`, it just
moves the model down at the start so the feet actually touch the floor. Enemies use it too. The movement script's
Roll Visual points to
CharacterVisual and its capsule visual fallback is disabled. This keeps the existing visual
roll without rotating the Player root or its weapon pivot.

The new driver reads actual horizontal CharacterController velocity after PlayerMovement's
Update. It doesn't read input or move the player. Root motion stays off.

The blend tree has idle, walk, jog and sprint. The animations didn't really match how fast
you were moving, so now the script picks the animation based on your actual speed. Normal
movement is walk and jog, and you only get the sprint animation when you're sprinting. If
you're going faster than the animation it just speeds it up a bit so the feet keep up. If the
feet look like they're sliding you can mess with the numbers in the Stride section on Player
Locomotion Animation.

If movement gets disabled the Animator freezes, and when you die the death animation plays.
The preview number-key script isn't added to this scene, so hotbar keys keep their gameplay
purpose.

## Still to do

- **Play mode checks:** setup generation alone doesn't prove gameplay works.
- **Foot sliding:** mostly fixed, might need a bit of tweaking.
- **Direction:** done, see [directional movement](directional-movement.md).
- **Airborne:** the next update adds jump/fall/landing states. See
  [airborne animation](airborne-animation.md); generation is confirmed, but jump quality
  and gameplay checks still need completing.
- **Crouch:** an optional collider-resizing mode and crouch poses are now implemented for
  this test. Kartikeya confirmed crouching works; detailed ceiling and regression checks
  remain. See [crouch setup](crouch-animation.md).
- **Roll:** the newer [roll setup](roll-and-female-test.md) uses the supplied clip instead
  of a full wrapper spin. Interactive timing/clipping checks remain.
- **Weapons:** they stay on the existing WeaponPivot. Check hand alignment and guard/swing
  clipping; hand-bone attachment is a separate step.
- **Respawn:** the copied scene isn't automatically added to Build Settings. Before testing
  death/reload, add `RangerMovementTest` under **File → Build Settings → Scenes In Build**.
- **Female model:** a separate `RangerMovementTestFemale` scene is now prepared. Its
  scripted state/mesh checks passed; interactive gameplay checks remain.

Prototype, the movement script and shared character prefabs aren't edited by this setup.
This setup is saved as a local movement-integration checkpoint before airborne work.
