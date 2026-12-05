using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Editor setup for the Ranger combat controller, attacks and test scenes.
// It can also add the combat components to the open scene. The runtime scripts
// use the generated controller and scene references; this tool doesn't run in a build.
public static class PrepareCombatAnimations
{
    private const string LibraryPath = "Assets/ThirdParty/Quaternius/AnimationLibrary2/Models/UAL2_Standard.fbx";
    private const string FirstLibraryPath = "Assets/ThirdParty/Quaternius/AnimationLibrary/Models/UAL1_Standard.fbx";
    private const string ControllerPath = "Assets/Animations/Player/RangerDirectional.controller";
    private const string MaskPath = "Assets/Animations/Player/UpperBody.mask";
    private const string AttackClipName = "Sword_Regular_A";
    private const string LayerName = "Combat";

    // Clip, how far into it the blade connects, damage multiplier and stamina cost.
    // Light attacks chain in order when tapping; the heavy is a slow, strong single hit.
    private static readonly (string clip, float hitPoint, float damage, float stamina)[] LightAttacks =
    {
        ("Sword_Regular_A", 0.42f, 1f, 10f),
        ("Sword_Regular_B", 0.42f, 1f, 10f),
    };
    private static readonly (string clip, float hitPoint, float damage, float stamina) HeavyAttack =
        ("Sword_Regular_C", 0.4f, 2f, 25f);
    // Overhead swing from the first library, used when attacking in the air.
    private static readonly (string clip, float hitPoint, float damage, float stamina) JumpAttack =
        ("Sword_Attack", 0.35f, 1.5f, 15f);
    // Lunging strike while sprinting, and a quick swing while crouched (the legs stay crouched).
    private static readonly (string clip, float hitPoint, float damage, float stamina) SprintAttack =
        ("Sword_Dash", 0.35f, 1.25f, 15f);
    private static readonly (string clip, float hitPoint, float damage, float stamina) CrouchAttack =
        ("Sword_Regular_B", 0.42f, 1f, 10f);

    // Damage each attack can take without flinching (light, sprint and crouch attacks have none).
    private const float HeavyPoise = 25f;
    private const float JumpPoise = 15f;

    // Weapon art (G): a three-hit flurry. Hit points are shares of the clip; tune in the Inspector.
    private const string WeaponArtClipName = "Sword_Heavy_Combo";
    private static readonly float[] WeaponArtHitPoints = { 0.25f, 0.5f, 0.72f };
    private const float WeaponArtStamina = 35f;
    private const float WeaponArtPoise = 30f;
    // Full-body stumble when an enemy is backstabbed.
    private const string KnockbackClipName = "Hit_Knockback";
    private const float TestBackstabMultiplier = 3f;

    // Held guard, quick parry and the stagger when stamina runs out while blocking.
    private const string BlockClipName = "Sword_Block";
    private const string GuardBreakClipName = "Idle_Shield_Break";
    private const float ParrySpeed = 1.5f;
    private const float TestBlockStaminaCost = 15f;

    // The right arm holds the sword like this while you walk and run, so the walk and sprint arm
    // swings don't put the blade through the body or head.
    private const string SwordArmClipName = "Sword_Idle";
    private const string SwordArmLayerName = "Sword Arm";
    private const string SwordArmMaskPath = "Assets/Animations/Player/RightArm.mask";

    // Flinch when a hit lands (upper body), and a full-body death on its own layer.
    private const string HitClipName = "Hit_Chest";
    private const string DeathClipName = "Death01";
    private const string DeathLayerName = "Death";
    private const float TestHitStunDuration = 0.4f;
    private const float TestStaggerDuration = 1.5f;
    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/Archives/Tests/RangerMovementTest.unity",
        "Assets/Scenes/Archives/Tests/RangerMovementTestFemale.unity",
    };

    [MenuItem("Tools/Portaland/Prepare Combat Animations")]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        try
        {
            Clips clips = BuildAnimations();
            GameObject enemy = GetOrCreateDarkRanger(clips.light[0], clips.light[1], clips.jump, clips.heavy);
            foreach (string path in ScenePaths)
            {
                Scene scene = SceneManager.GetSceneByPath(path);
                bool wasOpen = scene.isLoaded;
                if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                SetUpPlayer(scene, clips, enemy, true);
                EditorSceneManager.SaveScene(scene);
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
            Debug.Log("Combat animations ready. Open a Ranger movement test scene, press Play, tap left click for light attacks or hold it for heavy. Click while jumping, sprinting or crouched for those attacks.");
        }
        catch (Exception error)
        {
            Debug.LogError("Combat animation setup stopped: " + error.Message);
        }
    }

    // Gives the Player in whichever scene is open the same combat setup as the test scenes:
    // sword in hand, combat animations, attacks, lock-on and health bars, plus one Dark Ranger
    // if the scene has none. Nothing else in the scene is changed. The Player needs the Ranger already.
    [MenuItem("Tools/Portaland/Add Combat Player To Open Scene")]
    public static void AddCombatPlayerToOpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Scene scene = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path))
        {
            Debug.LogError("Save the scene first, then run this again.");
            return;
        }

        try
        {
            PlayerLocomotionAnimation[] rangers = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PlayerLocomotionAnimation>(true)).ToArray();
            if (rangers.Length != 1 || rangers[0].characterAnimator == null)
                throw new InvalidOperationException("The Player in " + scene.name + " needs the Ranger character (PlayerLocomotionAnimation with its Animator set) first.");

            Clips clips = BuildAnimations();
            GameObject enemy = GetOrCreateDarkRanger(clips.light[0], clips.light[1], clips.jump, clips.heavy);
            PrepareWeaponHandTest.SetUpScene(scene);
            SetUpPlayer(scene, clips, enemy, false);
            PrepareCombatAudio.AddToScene(scene); // Sounds, and music for any boss.
            AddCharacterLook(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Combat player ready in " + scene.name + ". If there wasn't an enemy already, a Dark Ranger is " + EnemyStartDistance + " m in front of the Player. Move it wherever you like.");
        }
        catch (Exception error)
        {
            Debug.LogError("Adding the combat player stopped: " + error.Message);
        }
    }

    // Lets the Player be built from the look saved in the character creator.
    private static void AddCharacterLook(Scene scene)
    {
        GameObject male = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/Player/PlayerCharacterMale.prefab");
        GameObject female = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/Player/PlayerCharacterFemale.prefab");
        if (male == null || female == null) return;
        foreach (PlayerCombat player in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PlayerCombat>(true)))
        {
            PlayerCharacterLook look = player.GetComponent<PlayerCharacterLook>();
            if (look == null) look = player.gameObject.AddComponent<PlayerCharacterLook>();
            if (look.malePrefab == null) look.malePrefab = male;
            if (look.femalePrefab == null) look.femalePrefab = female;
            // Starting items, found by asset ID so moving the item files doesn't break them.
            if (look.sword == null) look.sword = ItemById("58a5350011127374587b1082d2c31e48");
            if (look.axe == null) look.axe = ItemById("546ec4cb451a8294a899facb99725251");
            if (look.healingPotion == null) look.healingPotion = ItemById("74f429f27220ac441a99e97a5ffe761e");
            if (look.apple == null) look.apple = ItemById("198940768c4d6d24186dcc12b187cd42");
            if (look.duskroot == null) look.duskroot = ItemById("3e1789c9451872c45a73332d3338cd21");
            if (look.moonpetal == null) look.moonpetal = ItemById("dfe32c07396ee0348bb912913ce4bb9c");
            if (look.wardleaf == null) look.wardleaf = ItemById("6d3f966569f8ba942875ba2ef119eadb");
            EditorUtility.SetDirty(look);
        }
    }

    private static Item ItemById(string guid) => AssetDatabase.LoadAssetAtPath<Item>(AssetDatabase.GUIDToAssetPath(guid));

    private class Clips
    {
        public AnimationClip attack, heavy, jump, sprint, crouch, weaponArt;
        public AnimationClip[] light;
    }

    // Makes sure the controller has every combat state. Safe to run again.
    private static Clips BuildAnimations()
    {
        ImportAsHumanoid();
        Clips clips = new Clips();
        clips.attack = FindClip(AttackClipName);
        AvatarMask mask = GetOrCreateUpperBodyMask();
        AddCombatLayer(clips.attack, mask);
        AddSwordArmLayer(FindClip(SwordArmClipName, FirstLibraryPath));
        clips.light = LightAttacks.Select(hit => FindClip(hit.clip)).ToArray();
        clips.heavy = FindClip(HeavyAttack.clip);
        clips.jump = FindClip(JumpAttack.clip, FirstLibraryPath);
        clips.sprint = FindClip(SprintAttack.clip);
        clips.crouch = FindClip(CrouchAttack.clip);
        AnimationClip guardBreakClip = FindClip(GuardBreakClipName);
        AnimationClip hitClip = FindClip(HitClipName, FirstLibraryPath);
        clips.weaponArt = FindClip(WeaponArtClipName);
        AddAttackStates(clips.light.Concat(new[] { clips.heavy, clips.jump, clips.sprint, clips.crouch, guardBreakClip, hitClip, clips.weaponArt }).Distinct().ToArray());
        AddGuardStates(FindClip(BlockClipName));
        AddDeathLayer(FindClip(DeathClipName, FirstLibraryPath));
        AddFullBodyReaction(FindClip(KnockbackClipName));
        AssetDatabase.SaveAssets();
        return clips;
    }

    // Same import style as the first library: Humanoid, in place, keeping the original height.
    private static void ImportAsHumanoid()
    {
        ModelImporter importer = AssetImporter.GetAtPath(LibraryPath) as ModelImporter;
        if (importer == null) throw new InvalidOperationException("Missing " + LibraryPath);

        if (importer.animationType != ModelImporterAnimationType.Human || importer.clipAnimations.Length == 0)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.SaveAndReimport();

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.loopTime = clip.name.Contains("_Loop");
                clip.lockRootRotation = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalPositionY = true;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(LibraryPath).OfType<Avatar>().FirstOrDefault();
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
            throw new InvalidOperationException("UAL2 didn't import as a valid Humanoid. Check its Rig tab in the Inspector.");
    }

    private static AnimationClip FindClip(string clipName, string path = LibraryPath)
    {
        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__") && (c.name == clipName || c.name.EndsWith("|" + clipName)));
        if (clip == null) throw new InvalidOperationException("Couldn't find the " + clipName + " clip in " + path);
        return clip;
    }

    // Arms, head and body only, so the legs keep walking while the arms attack.
    private static AvatarMask GetOrCreateUpperBodyMask()
    {
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
        if (mask != null) return mask;

        mask = new AvatarMask();
        for (AvatarMaskBodyPart part = 0; part < AvatarMaskBodyPart.LastBodyPart; part++)
        {
            bool lowerBody = part == AvatarMaskBodyPart.Root || part == AvatarMaskBodyPart.LeftLeg
                || part == AvatarMaskBodyPart.RightLeg || part == AvatarMaskBodyPart.LeftFootIK
                || part == AvatarMaskBodyPart.RightFootIK;
            mask.SetHumanoidBodyPartActive(part, !lowerBody);
        }
        AssetDatabase.CreateAsset(mask, MaskPath);
        return mask;
    }

    // A Combat layer on top of movement: it sits empty until the Attack trigger fires.
    private static void AddCombatLayer(AnimationClip attack, AvatarMask mask)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) throw new InvalidOperationException("Missing " + ControllerPath);

        if (!controller.parameters.Any(p => p.name == "Attack"))
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorControllerLayer[] layers = controller.layers;
        int index = Array.FindIndex(layers, layer => layer.name == LayerName);
        if (index < 0)
        {
            controller.AddLayer(LayerName);
            layers = controller.layers;
            index = layers.Length - 1;

            AnimatorStateMachine machine = layers[index].stateMachine;
            AnimatorState empty = machine.AddState("Empty");
            machine.defaultState = empty;
            AnimatorState attackState = machine.AddState("Attack");
            attackState.motion = attack;

            AnimatorStateTransition start = empty.AddTransition(attackState);
            start.hasExitTime = false;
            start.duration = 0.05f;
            start.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

            AnimatorStateTransition finish = attackState.AddTransition(empty);
            finish.hasExitTime = true;
            finish.exitTime = 0.85f;
            finish.duration = 0.15f;
        }

        layers[index].avatarMask = mask;
        layers[index].defaultWeight = 1f;
        layers[index].blendingMode = AnimatorLayerBlendingMode.Override;
        controller.layers = layers;
        EditorUtility.SetDirty(controller);
    }

    // A right-arm-only layer under Combat that holds one frame of the sword idle, picked by
    // SwordArmPose. PlayerCombatAnimation fades it in while a weapon is out. Attacks, guards and
    // hits are on the Combat layer above it, so they still play over the top.
    public static void AddSwordArmLayer() => AddSwordArmLayer(FindClip(SwordArmClipName, FirstLibraryPath));

    private static void AddSwordArmLayer(AnimationClip hold)
    {
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(SwordArmMaskPath);
        if (mask == null)
        {
            mask = new AvatarMask();
            for (AvatarMaskBodyPart part = 0; part < AvatarMaskBodyPart.LastBodyPart; part++)
                mask.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.RightArm || part == AvatarMaskBodyPart.RightFingers);
            AssetDatabase.CreateAsset(mask, SwordArmMaskPath);
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (!controller.parameters.Any(p => p.name == "SwordArmPose"))
            controller.AddParameter("SwordArmPose", AnimatorControllerParameterType.Float);
        if (controller.layers.Any(layer => layer.name == SwordArmLayerName)) return;

        controller.AddLayer(SwordArmLayerName);
        var layers = controller.layers.ToList();
        AnimatorControllerLayer swordArm = layers.Last();
        layers.RemoveAt(layers.Count - 1);
        // Just under Combat, so attacks still win.
        int combat = layers.FindIndex(layer => layer.name == LayerName);
        layers.Insert(combat < 0 ? layers.Count : combat, swordArm);

        AnimatorState pose = swordArm.stateMachine.AddState("Hold");
        pose.motion = hold;
        pose.timeParameterActive = true;
        pose.timeParameter = "SwordArmPose";
        swordArm.stateMachine.defaultState = pose;
        swordArm.avatarMask = mask;
        swordArm.defaultWeight = 0f;
        swordArm.blendingMode = AnimatorLayerBlendingMode.Override;
        controller.layers = layers.ToArray();
        EditorUtility.SetDirty(controller);
    }

    // One Combat layer state per attack clip, named after the clip, which blends back to Empty.
    private static void AddAttackStates(AnimationClip[] clips)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        AnimatorStateMachine machine = controller.layers.First(layer => layer.name == LayerName).stateMachine;
        AnimatorState empty = machine.states.Select(child => child.state).First(state => state.name == "Empty");

        foreach (AnimationClip clip in clips)
        {
            string stateName = ShortName(clip);
            if (machine.states.Any(child => child.state.name == stateName)) continue;

            AnimatorState state = machine.AddState(stateName);
            state.motion = clip;
            AnimatorStateTransition finish = state.AddTransition(empty);
            finish.hasExitTime = true;
            finish.exitTime = 0.85f;
            finish.duration = 0.15f;
        }
        EditorUtility.SetDirty(controller);
    }

    // Guard holds one frame of the block clip, picked by GuardTime, so the sword stays raised.
    // Parry plays the whole block clip quickly, then blends back to Empty.
    private static void AddGuardStates(AnimationClip block)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (!controller.parameters.Any(p => p.name == "GuardTime"))
            controller.AddParameter("GuardTime", AnimatorControllerParameterType.Float);

        AnimatorStateMachine machine = controller.layers.First(layer => layer.name == LayerName).stateMachine;
        AnimatorState empty = machine.states.Select(child => child.state).First(state => state.name == "Empty");

        if (!machine.states.Any(child => child.state.name == "Guard"))
        {
            AnimatorState guard = machine.AddState("Guard");
            guard.motion = block;
            guard.timeParameterActive = true;
            guard.timeParameter = "GuardTime";
        }

        if (!machine.states.Any(child => child.state.name == "Parry"))
        {
            AnimatorState parry = machine.AddState("Parry");
            parry.motion = block;
            parry.speed = ParrySpeed;
            AnimatorStateTransition finish = parry.AddTransition(empty);
            finish.hasExitTime = true;
            finish.exitTime = 0.85f;
            finish.duration = 0.15f;
        }
        EditorUtility.SetDirty(controller);
    }

    // A full-body layer above everything else. It stays empty until death, then holds the last frame.
    private static void AddDeathLayer(AnimationClip death)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        AnimatorControllerLayer[] layers = controller.layers;
        int index = Array.FindIndex(layers, layer => layer.name == DeathLayerName);
        if (index >= 0) return;

        controller.AddLayer(DeathLayerName);
        layers = controller.layers;
        index = layers.Length - 1;

        AnimatorStateMachine machine = layers[index].stateMachine;
        machine.defaultState = machine.AddState("Empty");
        machine.AddState(ShortName(death)).motion = death;

        layers[index].defaultWeight = 1f;
        layers[index].blendingMode = AnimatorLayerBlendingMode.Override;
        controller.layers = layers;
        EditorUtility.SetDirty(controller);
    }

    // A whole-body reaction on the Death layer (which has no mask) that returns to Empty when done.
    private static void AddFullBodyReaction(AnimationClip clip)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        AnimatorStateMachine machine = controller.layers.First(layer => layer.name == DeathLayerName).stateMachine;
        string stateName = ShortName(clip);
        if (machine.states.Any(child => child.state.name == stateName)) return;

        AnimatorState empty = machine.states.Select(child => child.state).First(state => state.name == "Empty");
        AnimatorState reaction = machine.AddState(stateName);
        reaction.motion = clip;
        AnimatorStateTransition finish = reaction.AddTransition(empty);
        finish.hasExitTime = true;
        finish.exitTime = 0.9f;
        finish.duration = 0.2f;
        EditorUtility.SetDirty(controller);
    }

    private static string ShortName(AnimationClip clip) => clip.name.Split('|').Last();

    private static HandAttack MakeAttack(AnimationClip clip, (string clip, float hitPoint, float damage, float stamina) settings)
    {
        return new HandAttack
        {
            name = ShortName(clip),
            duration = clip.length * 0.85f,
            hitDelay = clip.length * settings.hitPoint,
            damageMultiplier = settings.damage,
            staminaCost = settings.stamina,
        };
    }

    // Sets up the Player in one open scene and places a Dark Ranger if there's no enemy yet.
    // In the test scenes it also makes the training dummies stagger on a parry.
    private static void SetUpPlayer(Scene scene, Clips clips, GameObject enemyPrefab, bool testScene)
    {
        AnimationClip attack = clips.attack, heavyClip = clips.heavy, jumpClip = clips.jump,
            sprintClip = clips.sprint, crouchClip = clips.crouch, weaponArtClip = clips.weaponArt;
        AnimationClip[] lightClips = clips.light;
        string path = scene.path;
        PlayerCombat[] players = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<PlayerCombat>(true)).ToArray();
        if (players.Length != 1)
            throw new InvalidOperationException("Expected one Player with PlayerCombat in " + path + "; found " + players.Length);
        PlayerCombat combat = players[0];

        PlayerCombatAnimation animation = combat.GetComponent<PlayerCombatAnimation>();
        if (animation == null) animation = combat.gameObject.AddComponent<PlayerCombatAnimation>();
        PlayerLocomotionAnimation locomotion = combat.GetComponent<PlayerLocomotionAnimation>();
        if (animation.characterAnimator == null && locomotion != null)
            animation.characterAnimator = locomotion.characterAnimator;

        // Attacks last about as long as the animation, until it starts blending back out.
        combat.handAttackDuration = attack.length * 0.85f;

        // Filled once; after that, tweaks made in the Inspector are kept.
        if (combat.lightAttacks == null || combat.lightAttacks.Length == 0)
            combat.lightAttacks = lightClips.Select((clip, i) => MakeAttack(clip, LightAttacks[i])).ToArray();
        if (combat.heavyAttack == null || string.IsNullOrEmpty(combat.heavyAttack.name))
            combat.heavyAttack = MakeAttack(heavyClip, HeavyAttack);
        if (combat.jumpAttack == null || string.IsNullOrEmpty(combat.jumpAttack.name))
            combat.jumpAttack = MakeAttack(jumpClip, JumpAttack);
        if (combat.sprintAttack == null || string.IsNullOrEmpty(combat.sprintAttack.name))
            combat.sprintAttack = MakeAttack(sprintClip, SprintAttack);
        if (combat.crouchAttack == null || string.IsNullOrEmpty(combat.crouchAttack.name))
            combat.crouchAttack = MakeAttack(crouchClip, CrouchAttack);

        // Poise: the heavy carries on through two dummy hits, the jump attack through one.
        // Only set while 0, so values tuned in the Inspector are kept.
        if (combat.heavyAttack.poise <= 0f) combat.heavyAttack.poise = HeavyPoise;
        if (combat.jumpAttack.poise <= 0f) combat.jumpAttack.poise = JumpPoise;

        // Weapon art on G, plus backstabs and Elden Ring style stamina. Prototype keeps them off.
        if (combat.weaponArt == null || string.IsNullOrEmpty(combat.weaponArt.name))
        {
            float length = weaponArtClip.length;
            combat.weaponArt = new HandAttack
            {
                name = ShortName(weaponArtClip),
                duration = length * 0.9f,
                hitDelay = length * WeaponArtHitPoints[0],
                extraHitTimes = WeaponArtHitPoints.Skip(1).Select(point => length * point).ToArray(),
                damageMultiplier = 1f,
                staminaCost = WeaponArtStamina,
                poise = WeaponArtPoise,
            };
        }
        if (combat.backstabMultiplier <= 1f) combat.backstabMultiplier = TestBackstabMultiplier;
        combat.pauseStaminaRegenInCombat = true;

        // Blocking costs stamina. Prototype isn't set up by this tool, so it keeps the unlimited guard.
        PlayerDefence defence = combat.GetComponent<PlayerDefence>();
        if (defence != null && defence.blockStaminaCost <= 0f)
        {
            defence.blockStaminaCost = TestBlockStaminaCost;
            EditorUtility.SetDirty(defence);
        }
        // Same for hit stun: a hit that lands interrupts the player.
        if (defence != null && defence.hitStunDuration <= 0f)
        {
            defence.hitStunDuration = TestHitStunDuration;
            EditorUtility.SetDirty(defence);
        }

        // Test scenes only: parries stagger the training dummies so the player can riposte.
        // Other scenes' dummies belong to whoever built the scene, so they're left alone.
        if (testScene)
        {
            foreach (DummyAttacker dummy in scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<DummyAttacker>(true)))
            {
                if (dummy.staggerDuration > 0f) continue;
                dummy.staggerDuration = TestStaggerDuration;
                EditorUtility.SetDirty(dummy);
            }
        }

        // Lock-on.
        if (combat.GetComponent<PlayerLockOn>() == null)
            combat.gameObject.AddComponent<PlayerLockOn>();
        // Souls-style enemy health bars.
        if (combat.GetComponent<EnemyHealthBars>() == null)
            combat.gameObject.AddComponent<EnemyHealthBars>();

        // One Dark Ranger a little way in front of the player, if there's none yet.
        bool hasEnemy = scene.GetRootGameObjects().Any(root => root.GetComponentInChildren<EnemyMelee>(true) != null);
        if (!hasEnemy && enemyPrefab != null)
        {
            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab, scene);
            Transform player = combat.transform;
            enemy.transform.position = GroundPoint(scene, player.position + player.forward * EnemyStartDistance);
            enemy.transform.rotation = Quaternion.LookRotation(-player.forward, Vector3.up);
            EnemyMelee melee = enemy.GetComponent<EnemyMelee>();
            melee.player = combat.GetComponent<PlayerStats>();
            EditorUtility.SetDirty(melee);
        }

        EditorUtility.SetDirty(combat);
        EditorUtility.SetDirty(animation);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    // Stands the enemy on whatever is under the spot, so it works on hills too. The prefab's
    // pivot is the middle of its 2 m capsule, hence the 1 m lift.
    private static Vector3 GroundPoint(Scene scene, Vector3 spot)
    {
        Physics.SyncTransforms();
        PhysicsScene physics = scene.GetPhysicsScene();
        Vector3 from = spot + Vector3.up * 100f;
        if (physics.Raycast(from, Vector3.down, out RaycastHit hit, 300f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point + Vector3.up * 1f;
        return spot;
    }

    // ------------------------------------------------------------------------
    // Dark Ranger enemy
    // ------------------------------------------------------------------------

    private const string EnemyPrefabPath = "Assets/Prefabs/Combat/DarkRanger.prefab";
    private const string EnemyModelPath = "Assets/Art/Characters/Player/PlayerRangerMale.prefab";
    private const string EnemyWeaponPath = "Assets/ThirdParty/Quaternius/MedievalWeapons/Models/Sword.fbx";
    private const float EnemyStartDistance = 14f;

    // The player's Ranger, darkened, with the player's controller and a sword. Built once;
    // after that, changes made to the prefab are kept. Delete the prefab to rebuild it.
    private static GameObject GetOrCreateDarkRanger(AnimationClip quick, AnimationClip followUp,
        AnimationClip overhead, AnimationClip delayed)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
        if (existing != null) return existing;

        GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyModelPath);
        if (modelPrefab == null) throw new InvalidOperationException("Missing " + EnemyModelPath);
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);

        GameObject root = new GameObject("DarkRanger");
        try
        {
            // Same capsule and model placement as the Player in the test scenes.
            CharacterController capsule = root.AddComponent<CharacterController>();
            capsule.height = 2f;
            capsule.radius = 0.5f;
            capsule.center = Vector3.zero;
            root.AddComponent<Health>().maxHealth = 250;
            root.AddComponent<DamageFlash>();

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, root.transform);
            model.name = "DarkRangerModel";
            model.transform.localPosition = new Vector3(0f, -0.892421f, 0f);
            model.transform.localScale = Vector3.one * 1.0124681f;
            Animator animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            EnemyMelee enemy = root.AddComponent<EnemyMelee>();
            enemy.characterAnimator = animator;
            enemy.weaponModel = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyWeaponPath);
            enemy.attacks = new[]
            {
                // 0: quick slash that may carry on into a second slash.
                EnemyMove("Quick slash", quick, 0.42f, 12f, 2.3f, 0.6f, 0.5f, followUp: 1),
                // 1: the follow-up, also used on its own.
                EnemyMove("Backhand slash", followUp, 0.42f, 12f, 2.3f, 0.4f, 0.7f),
                // 2: slow, hard-hitting overhead that lunges in.
                EnemyMove("Overhead smash", overhead, 0.35f, 22f, 2.6f, 1.2f, 1f, track: 0.7f),
                // 3: holds its wind-up, so rolling on reflex gets punished.
                EnemyMove("Delayed slash", delayed, 0.4f, 18f, 2.5f, 0.8f, 0.9f, track: 1f, hold: 0.6f),
            };

            return PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    // hitPoint is how far through the clip the blade connects; track is the share of the
    // wind-up the enemy keeps turning; hold is how long a delayed swing freezes at the top.
    private static EnemyAttack EnemyMove(string label, AnimationClip clip, float hitPoint, float damage, float reach,
        float lunge, float recovery, float track = 0.6f, float hold = 0f, int followUp = -1)
    {
        float hitTime = clip.length * hitPoint;
        return new EnemyAttack
        {
            label = label,
            state = ShortName(clip),
            damage = damage,
            reach = reach,
            hitTime = hitTime,
            duration = clip.length * 0.85f,
            trackUntil = hitTime * track,
            lunge = lunge,
            holdAt = hold > 0f ? hitTime * 0.6f : 0f,
            holdFor = hold,
            recovery = recovery,
            followUp = followUp,
            followUpChance = 0.5f,
        };
    }
}
