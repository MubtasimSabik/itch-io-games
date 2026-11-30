using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Generates the shared humanoid Animator Controller from the table below: one state per clip,
    /// no transitions. The FSM picks states via CrossFade, so the controller holds no logic and is
    /// safe to regenerate at any time. Never hand-edit the output.
    /// Animator state names match FSM state names, which is how AnimationDriver finds them.
    /// </summary>
    public static class AnimatorBuilder
    {
        public const string ControllerPath = "Assets/_Project/Art/Characters/Animators/Humanoid.controller";
        private const string UAL1 = "Assets/_Project/Art/Characters/Animations/UAL1_Standard.fbx";
        private const string UAL2 = "Assets/_Project/Art/Characters/Animations/UAL2_Standard.fbx";
        private const string Cyber = "Assets/_Project/Art/Characters/BaseCharacters/Models/Cyber_Character.fbx";

        // (animator state, source FBX, clip). Gaps are filled by reusing clips; procedural layers add the rest.
        private static readonly (string state, string fbx, string clip)[] States =
        {
            ("Idle", UAL1, "Idle_Loop"),
            ("Run", UAL1, "Sprint_Loop"),
            ("Jump", UAL1, "Jump_Start"),
            ("Fall", UAL1, "Jump_Loop"),
            ("Land", UAL1, "Jump_Land"),
            ("Dash", UAL1, "Sprint_Loop"),
            ("Attack1", UAL1, "Punch_Jab"),
            // Backhand → uppercut come from the same sword swing set, so they flow into each other.
            ("Attack2", UAL2, "Sword_Regular_B"),
            // No uppercut in the packs; the sword swing reads as one once the sword is hidden.
            ("Attack3", UAL2, "Sword_Regular_A"),
            ("Kick", Cyber, "Kick_Right"),
            ("AirAttack", UAL2, "Melee_Hook"),
            ("Hitstun", UAL1, "Hit_Chest"),
            ("Stagger", UAL1, "Hit_Head"),
            ("KnockedDown", UAL2, "Hit_Knockback"),
            ("GetUp", UAL2, "LayToIdle"),
            ("Dead", UAL1, "Death01"),
            ("Approach", UAL1, "Jog_Fwd_Loop"),
            ("Telegraph", UAL2, "Idle_Shield_Break"),
        };

        [MenuItem("NRB/Build Animators")]
        public static AnimatorController Build()
        {
            BuilderUtils.EnsureFolder(ControllerPath.Substring(0, ControllerPath.LastIndexOf('/')));

            // Reuse the existing asset so prefabs referencing it keep their GUID link.
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)
                             ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            // IK pass lets AnimationDriver straighten deep-crouch attack poses (stance straighten).
            var layers = controller.layers;
            if (!layers[0].iKPass)
            {
                layers[0].iKPass = true;
                controller.layers = layers;
            }

            var machine = controller.layers[0].stateMachine;
            foreach (var child in machine.states) machine.RemoveState(child.state);

            var clipCache = new Dictionary<string, AnimationClip[]>();
            var attacksByState = LoadAttacksByState();
            int built = 0;
            for (int i = 0; i < States.Length; i++)
            {
                var (stateName, fbx, clipName) = States[i];
                var clip = FindClip(clipCache, fbx, clipName);
                if (clip == null)
                {
                    Debug.LogError($"[NRB] AnimatorBuilder: clip '{clipName}' not found in {fbx}.");
                    continue;
                }

                // Lay states out in a grid so the graph is readable if someone opens it.
                var state = machine.AddState(stateName, new Vector3(300 + (i % 4) * 220, 60 + (i / 4) * 70, 0));
                state.motion = clip;
                state.writeDefaultValues = true;

                // Attack clips are stretched/squeezed to span exactly their frame data, which is what lets
                // AttackEventSync place events at normalized times.
                if (attacksByState.TryGetValue(stateName, out var attack) && attack.TotalSeconds > 0f)
                    state.speed = clip.length / attack.TotalSeconds;
                if (stateName == "Idle") machine.defaultState = state;
                built++;
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[NRB] Built {ControllerPath}: {built}/{States.Length} states.");
            return controller;
        }

        public static bool TryGetSource(string stateName, out string fbx, out string clip)
        {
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

        private static Dictionary<string, NeonRhythmBrawl.Combat.AttackData> LoadAttacksByState()
        {
            var map = new Dictionary<string, NeonRhythmBrawl.Combat.AttackData>();
            foreach (var guid in AssetDatabase.FindAssets("t:AttackData"))
            {
                var attack = AssetDatabase.LoadAssetAtPath<NeonRhythmBrawl.Combat.AttackData>(AssetDatabase.GUIDToAssetPath(guid));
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
