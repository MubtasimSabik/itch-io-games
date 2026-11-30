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

        // (FSM/animator state, mech clip)
        private static readonly (string state, string clip)[] CommonStates =
        {
            ("Idle", "Idle"),
            ("Approach", "Walk"),
            ("Stagger", "HitRecieve_1"),
            ("KnockedDown", "HitRecieve_2"),
            ("Dead", "Death"),
        };

        /// <param name="moves">(move name, clip) pairs, e.g. ("Punch", "Punch"), ("Kick", "Kick").</param>
        public static AnimatorController Build(string mechFbxPath, string controllerPath, IList<(string move, string clip)> moves)
        {
            BuilderUtils.EnsureFolder(controllerPath.Substring(0, controllerPath.LastIndexOf('/')));
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

            bool hasParam = false;
            foreach (var p in controller.parameters) hasParam |= p.name == WindupSpeedParam;
            if (!hasParam)
                controller.AddParameter(new AnimatorControllerParameter
                    { name = WindupSpeedParam, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

            var machine = controller.layers[0].stateMachine;
            foreach (var child in machine.states) machine.RemoveState(child.state);

            var states = new List<(string state, string clip, bool windup)>();
            foreach (var (state, clip) in CommonStates) states.Add((state, clip, false));
            foreach (var (move, clip) in moves)
            {
                states.Add(("Telegraph" + move, clip, true));
                states.Add(("Attack" + move, clip, false));
            }

            for (int i = 0; i < states.Count; i++)
            {
                var (stateName, clipName, windup) = states[i];
                var clip = FindClip(mechFbxPath, clipName);
                if (clip == null)
                {
                    Debug.LogError($"[NRB] MechAnimatorBuilder: '{clipName}' not found in {mechFbxPath}.");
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
                if (stateName == "Idle") machine.defaultState = state;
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
