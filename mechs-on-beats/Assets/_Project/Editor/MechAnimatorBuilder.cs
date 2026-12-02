using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Generates an Animator Controller for one Animated Mech Pack robot from its own clips (Generic rig,
    /// so each mech needs its own controller). State names match the enemy FSM. Every move in the moveset
    /// gets a "Telegraph{Move}" state (driven by the "WindupSpeed" multiplier so the wind-up can be stretched
    /// to land on the beat) and an "Attack{Move}" state.
    /// </summary>
    public static class MechAnimatorBuilder
    {
        public const string WindupSpeedParam = "WindupSpeed";
        // Scales the chase walk/run so faster chasers' feet keep up with their speed.
        public const string LocomotionSpeedParam = "LocomotionSpeed";

        private const string UAL2 = "Assets/_Project/Art/Characters/Animations/UAL2_Standard.fbx";
        private const string UAL1 = "Assets/_Project/Art/Characters/Animations/UAL1_Standard.fbx";

        // (FSM/animator state, source FBX or null for the mech's own, clip)
        private static readonly (string state, string fbx, string clip)[] CommonStates =
        {
            ("Idle", null, "Idle"),
            ("Approach", null, "Walk"),
            ("Patrol", null, "Walk"),
            ("Chase", null, "Run"),
            ("Stagger", null, "HitRecieve_1"),
            ("KnockedDown", null, "HitRecieve_2"),
            ("Dead", null, "Death"),
            ("Jump", null, "Jump"), // enemy jumping (developer 2026-12-02)
            // Humanoid mechs borrow the player's guard (no block clip in the mech pack).
            ("Block", UAL1, "Idle_Loop"),
        };

        /// <param name="moves">(move name, clip) pairs, e.g. ("Punch", "Punch"), ("Kick", "Kick").</param>
        /// <param name="genericParryClip">Generic mechs can't borrow the player's parry swing; this own clip plays as
        /// "Parry" instead (used by the shove), e.g. Leela's kick.</param>
        public static AnimatorController Build(string mechFbxPath, string controllerPath, IList<(string move, string clip)> moves,
            string genericParryClip = null)
        {
            BuilderUtils.EnsureFolder(controllerPath.Substring(0, controllerPath.LastIndexOf('/')));
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

            foreach (var param in new[] { WindupSpeedParam, LocomotionSpeedParam })
            {
                bool hasParam = false;
                foreach (var p in controller.parameters) hasParam |= p.name == param;
                if (!hasParam)
                    controller.AddParameter(new AnimatorControllerParameter
                        { name = param, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            }

            // IK pass so AnimationDriver's stance straighten can lift a crouched guard.
            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;

            var machine = controller.layers[0].stateMachine;
            foreach (var child in machine.states) machine.RemoveState(child.state);

            bool humanoid = AnimationImportPostprocessor.IsHumanoidMech(mechFbxPath);
            var states = new List<(string state, string fbx, string clip, bool windup)>();
            foreach (var (state, fbx, clip) in CommonStates)
            {
                if (fbx != null && !humanoid) continue; // borrowed humanoid clips can't drive a Generic rig
                states.Add((state, fbx ?? mechFbxPath, clip, false));
            }
            foreach (var (move, clip) in moves)
            {
                states.Add(("Telegraph" + move, mechFbxPath, clip, true));
                states.Add(("Attack" + move, mechFbxPath, clip, false));
            }

            for (int i = 0; i < states.Count; i++)
            {
                var (stateName, fbxPath, clipName, windup) = states[i];
                var clip = FindClip(fbxPath, clipName);
                if (clip == null)
                {
                    Debug.LogError($"[NRB] MechAnimatorBuilder: '{clipName}' not found in {fbxPath}.");
                    continue;
                }
                var state = machine.AddState(stateName, new Vector3(300 + (i % 3) * 220, 60 + (i / 3) * 70, 0));
                state.motion = clip;
                state.writeDefaultValues = true;
                if (windup)
                {
                    state.speedParameterActive = true;
                    state.speedParameter = WindupSpeedParam;
                }
                else if (stateName == "Approach" || stateName == "Chase")
                {
                    state.speedParameterActive = true;
                    state.speedParameter = LocomotionSpeedParam;
                }
                if (stateName == "Idle") machine.defaultState = state;
            }

            if (humanoid)
            {
                // Parry: idle legs on the base layer, the swing on an arms-only layer (same as the player).
                BuilderUtils.AddParryBaseStates(machine);
                BuilderUtils.AddParryArmsLayer(controller);
            }
            else if (genericParryClip != null)
            {
                var clip = FindClip(mechFbxPath, genericParryClip);
                if (clip != null)
                {
                    var parry = machine.AddState("Parry", new Vector3(300, 600, 0));
                    parry.motion = clip;
                    parry.writeDefaultValues = true;
                }
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[NRB] Built {controllerPath} from {System.IO.Path.GetFileName(mechFbxPath)} ({moves.Count} moves).");
            return controller;
        }

        public static AnimationClip FindClip(string fbxPath, string clipName)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                if (asset is AnimationClip c && c.name == clipName) return c;
            return null;
        }

        /// <summary>
        /// Finds where in an attack clip (0..1) a limb reaches furthest forward from the body, i.e. the impact
        /// frame. Pass the hands' bones for punches and the feet's for kicks. Humanoid clips are posed through an
        /// Animator (they can't be sampled directly) and "forward" comes from the hips; Generic ones use +Z.
        /// </summary>
        public static float DetectImpactNormalized(string mechFbxPath, AnimationClip clip, params string[] limbBones)
        {
            var instance = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(mechFbxPath));
            try
            {
                var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(mechFbxPath);
                Animator animator = null;
                if (avatar != null && avatar.isHuman)
                {
                    animator = instance.GetComponent<Animator>();
                    if (animator == null) animator = instance.AddComponent<Animator>();
                    animator.avatar = avatar;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    animator.applyRootMotion = false;
                    animator.runtimeAnimatorController = SingleClipController(clip);
                }

                Transform body = null;
                var limbs = new List<Transform>();
                foreach (var t in instance.GetComponentsInChildren<Transform>())
                {
                    if (t.name == "Body") body = t;
                    else if (System.Array.IndexOf(limbBones, t.name) >= 0) limbs.Add(t);
                }
                if (body == null || limbs.Count == 0) return 0.5f;

                const int samples = 60;
                float best = float.MinValue, bestT = 0.5f;
                for (int i = 0; i <= samples; i++)
                {
                    float n = i / (float)samples;
                    Vector3 forward = Vector3.forward;
                    if (animator != null)
                    {
                        animator.Rebind();
                        animator.Play("Clip", 0, n);
                        animator.Update(0f);
                        var l = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                        var r = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                        forward = Vector3.Cross((r.position - l.position).normalized, Vector3.up);
                    }
                    else
                    {
                        clip.SampleAnimation(instance, n * clip.length);
                    }
                    foreach (var limb in limbs)
                    {
                        float reach = Vector3.Dot(limb.position - body.position, forward);
                        if (reach <= best) continue;
                        best = reach;
                        bestT = n;
                    }
                }
                return bestT;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        /// <summary>
        /// For jump clips (Generic mechs): where (0..1) the body comes back down after the peak of the jump,
        /// i.e. the landing frame a leap attack should strike on.
        /// </summary>
        public static float DetectLandingNormalized(string mechFbxPath, AnimationClip clip)
        {
            var instance = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(mechFbxPath));
            try
            {
                Transform body = null;
                foreach (var t in instance.GetComponentsInChildren<Transform>()) if (t.name == "Body") body = t;
                if (body == null) return 0.7f;
                const int samples = 60;
                var heights = new float[samples + 1];
                int peak = 0;
                for (int i = 0; i <= samples; i++)
                {
                    clip.SampleAnimation(instance, i / (float)samples * clip.length);
                    heights[i] = body.position.y;
                    if (heights[i] > heights[peak]) peak = i;
                }
                float ground = Mathf.Min(heights[0], heights[samples]);
                float threshold = ground + (heights[peak] - ground) * 0.1f;
                for (int i = peak; i <= samples; i++)
                    if (heights[i] <= threshold) return Mathf.Clamp(i / (float)samples, 0.05f, 0.95f);
                return 0.7f;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        // Throwaway in-memory controller with one state, used only to pose a clip for measuring.
        private static RuntimeAnimatorController SingleClipController(AnimationClip clip)
        {
            var controller = new AnimatorController();
            controller.AddLayer("Base");
            var state = controller.layers[0].stateMachine.AddState("Clip");
            state.motion = clip;
            return controller;
        }
    }
}
