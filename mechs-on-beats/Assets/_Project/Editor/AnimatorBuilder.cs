using System.Collections.Generic;
using NeonRhythmBrawl.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Generates the shared humanoid Animator Controller from the tables below: one state per clip,
    /// no transitions. The FSM picks states via CrossFade, so the controller holds no logic and is
    /// safe to regenerate at any time. Never hand-edit the output.
    /// Animator state names match FSM state names, which is how AnimationDriver finds them.
    ///
    /// Two layers: Base (full body) and UpperBody (masked to spine, head and arms). A state listed in both
    /// tables plays its legs from Base and its arms from UpperBody, which is how air punches reuse ground
    /// punch clips over a tucked jump pose. Attack events and speed-stretching go on the UpperBody clip then.
    /// </summary>
    public static class AnimatorBuilder
    {
        public const string ControllerPath = "Assets/_Project/Art/Characters/Animators/Humanoid.controller";
        private const string UpperMaskPath = "Assets/_Project/Art/Characters/Animators/UpperBody.mask";
        public const string UpperLayerName = "UpperBody";
        // Air punches: false = arms + head only (jump pose untouched, flatter swing); true = also spine/hips
        // for torso twist (but the ground clips' hip dip leaks into the jump pose). Rebuild animators after.
        private const bool AirPunchIncludesTorso = true;
        private const string UAL1 = "Assets/_Project/Art/Characters/Animations/UAL1_Standard.fbx";
        private const string UAL2 = "Assets/_Project/Art/Characters/Animations/UAL2_Standard.fbx";
        private const string Cyber = "Assets/_Project/Art/Characters/BaseCharacters/Models/Cyber_Character.fbx";

        // (animator state, source FBX, clip). Gaps are filled by reusing clips; procedural layers add the rest.
        private static readonly (string state, string fbx, string clip)[] States =
        {
            ("Idle", UAL1, "Idle_Loop"),
            ("Walk", UAL1, "Walk_Loop"),
            ("Run", UAL1, "Sprint_Loop"),
            ("Jump", UAL1, "Jump_Start"),
            ("Fall", UAL1, "Jump_Loop"),
            ("Land", UAL1, "Jump_Land"),
            ("Attack1", UAL1, "Punch_Jab"),
            // Backhand → uppercut come from the same sword swing set, so they flow into each other.
            ("Attack2", UAL2, "Sword_Regular_B"),
            // No uppercut in the packs; the sword swing reads as one once the sword is hidden.
            ("Attack3", UAL2, "Sword_Regular_A"),
            ("Kick", Cyber, "Kick_Right"),
            // Air punches: tucked legs here, arms from the UpperBody table.
            ("AirPunch", UAL2, "NinjaJump_Idle_Loop"),
            ("AirUppercut", UAL2, "NinjaJump_Idle_Loop"),
            // Flying kick is all legs, so it plays full body (an alias so its events don't collide with Kick).
            ("AirKick", Cyber, "Kick_Right_Air"),
            // EXPERIMENTAL dive stomp: timed in code, this is just the pose.
            ("DiveStomp", UAL1, "Jump_Loop"),
            // Block: idle breathing underneath (subtle motion); the fists come from IK guard hands.
            ("Block", UAL1, "Idle_Loop"),
            ("Hitstun", UAL1, "Hit_Chest"),
            ("Stagger", UAL1, "Hit_Head"),
            ("KnockedDown", UAL2, "Hit_Knockback"),
            ("GetUp", UAL2, "LayToIdle"),
            ("Dead", UAL1, "Death01"),
            ("Approach", UAL1, "Jog_Fwd_Loop"),
            // Cutscene poses (played by PlayerCutsceneState): the game opens with the player seated in his chair.
            ("SitDown", UAL1, "Sitting_Enter"),
            ("Sit", UAL1, "Sitting_Idle_Loop"),
            ("SitTalk", UAL1, "Sitting_Talking_Loop"),
            ("StandUp", UAL1, "Sitting_Exit"),
            ("Talk", UAL1, "Idle_Talking_Loop"),
            // Kidnapping cutscene: Kruft throws himself back from the breaking floor.
            ("Slide", UAL2, "Slide_Loop"),
            ("SlideEnd", UAL2, "Slide_Exit"),
            ("Telegraph", UAL2, "Idle_Shield_Break"),
        };

        // Upper-body overrides. Aliases (…_Air) are duplicate clips made by the import postprocessor so the
        // air version can carry its own event timings.
        private static readonly (string state, string fbx, string clip)[] UpperStates =
        {
            ("AirPunch", UAL1, "Punch_Cross"),
            ("AirUppercut", UAL2, "Sword_Regular_A_Air"),
        };

        [MenuItem("NRB/Build Animators")]
        public static AnimatorController Build()
        {
            BuilderUtils.EnsureFolder(ControllerPath.Substring(0, ControllerPath.LastIndexOf('/')));

            // Reuse the existing asset so prefabs referencing it keep their GUID link.
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            EnsureLayers(controller);

            var clipCache = new Dictionary<string, AnimationClip[]>();
            var attacksByState = LoadAttacksByState();
            var upperStateNames = new HashSet<string>();
            foreach (var u in UpperStates) upperStateNames.Add(u.state);

            int built = FillLayer(controller.layers[0].stateMachine, States, clipCache, attacksByState,
                stretch: s => !upperStateNames.Contains(s), defaultState: "Idle");
            int builtUpper = FillLayer(controller.layers[1].stateMachine, UpperStates, clipCache, attacksByState,
                stretch: s => true, defaultState: null);

            // Parry: idle legs on the base layer, the swing on an arms-only layer.
            BuilderUtils.AddParryBaseStates(controller.layers[0].stateMachine);
            BuilderUtils.AddParryArmsLayer(controller);

            // Upper layer needs an idle state to sit in while its weight is 0.
            var upperMachine = controller.layers[1].stateMachine;
            var empty = upperMachine.AddState("Empty", new Vector3(300, -20, 0));
            upperMachine.defaultState = empty;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[NRB] Built {ControllerPath}: {built}/{States.Length} base states, {builtUpper}/{UpperStates.Length} upper-body states.");
            return controller;
        }

        private static void EnsureLayers(AnimatorController controller)
        {
            // IK pass lets AnimationDriver straighten deep-crouch attack poses (stance straighten).
            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;

            if (controller.layers.Length < 2) controller.AddLayer(UpperLayerName);
            layers = controller.layers;
            layers[1].name = UpperLayerName;
            layers[1].avatarMask = GetOrCreateUpperMask();
            layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            layers[1].defaultWeight = 0f; // AnimationDriver raises it only while an upper-body state plays
            controller.layers = layers;

            foreach (var layer in controller.layers)
            {
                var machine = layer.stateMachine;
                foreach (var child in machine.states) machine.RemoveState(child.state);
            }
        }

        private static int FillLayer(AnimatorStateMachine machine, (string state, string fbx, string clip)[] table,
            Dictionary<string, AnimationClip[]> clipCache, Dictionary<string, AttackData> attacksByState,
            System.Func<string, bool> stretch, string defaultState)
        {
            int built = 0;
            for (int i = 0; i < table.Length; i++)
            {
                var (stateName, fbx, clipName) = table[i];
                var clip = FindClip(clipCache, fbx, clipName);
                if (clip == null)
                {
                    Debug.LogError($"[NRB] AnimatorBuilder: clip '{clipName}' not found in {fbx}. Run NRB/Reimport Characters?");
                    continue;
                }

                // Lay states out in a grid so the graph is readable if someone opens it.
                var state = machine.AddState(stateName, new Vector3(300 + (i % 4) * 220, 60 + (i / 4) * 70, 0));
                state.motion = clip;
                state.writeDefaultValues = true;

                // Attack clips are stretched/squeezed to span exactly their frame data, which is what lets
                // AttackEventSync place events at normalized times.
                if (stretch(stateName) && attacksByState.TryGetValue(stateName, out var attack)
                    && attack.UseAnimationEvents && attack.TotalSeconds > 0f)
                    state.speed = clip.length / attack.TotalSeconds;
                if (stateName == defaultState) machine.defaultState = state;
                built++;
            }
            return built;
        }

        private static AvatarMask GetOrCreateUpperMask()
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(UpperMaskPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, UpperMaskPath);
            }
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                bool upper = (part == AvatarMaskBodyPart.Body && AirPunchIncludesTorso) || part == AvatarMaskBodyPart.Head
                             || part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                             || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers
                             || part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK;
                mask.SetHumanoidBodyPartActive(part, upper);
            }
            EditorUtility.SetDirty(mask);
            return mask;
        }

        /// <summary>The clip that carries a state's attack events: the upper-body clip if it has one.</summary>
        public static bool TryGetSource(string stateName, out string fbx, out string clip)
        {
            foreach (var entry in UpperStates)
            {
                if (entry.state != stateName) continue;
                fbx = entry.fbx;
                clip = entry.clip;
                return true;
            }
            foreach (var entry in States)
            {
                if (entry.state != stateName) continue;
                fbx = entry.fbx;
                clip = entry.clip;
                return true;
            }
            fbx = clip = null;
            return false;
        }

        private static Dictionary<string, AttackData> LoadAttacksByState()
        {
            var map = new Dictionary<string, AttackData>();
            foreach (var guid in AssetDatabase.FindAssets("t:AttackData"))
            {
                var attack = AssetDatabase.LoadAssetAtPath<AttackData>(AssetDatabase.GUIDToAssetPath(guid));
                if (attack != null) map[attack.AnimatorState] = attack;
            }
            return map;
        }

        public static RuntimeAnimatorController LoadOrBuild()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            return existing != null && existing.layers[0].stateMachine.states.Length > 0 ? existing : Build();
        }

        private static AnimationClip FindClip(Dictionary<string, AnimationClip[]> cache, string fbx, string clipName)
        {
            if (!cache.TryGetValue(fbx, out var clips))
            {
                var list = new List<AnimationClip>();
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
                    if (asset is AnimationClip c && !c.name.StartsWith("__preview")) list.Add(c);
                clips = list.ToArray();
                cache[fbx] = clips;
            }
            foreach (var c in clips)
                if (c.name == clipName) return c;
            return null;
        }
    }
}
