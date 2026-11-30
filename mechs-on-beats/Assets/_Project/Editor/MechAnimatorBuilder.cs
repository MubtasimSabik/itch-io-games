using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Generates an Animator Controller for one Animated Mech Pack robot from its own clips (Generic rig,
    /// so each mech needs its own controller). State names match the enemy FSM. The Telegraph state plays
    /// the punch with a "WindupSpeed" multiplier so the wind-up can be stretched to land on the beat.
    /// </summary>
    public static class MechAnimatorBuilder
    {
        public const string WindupSpeedParam = "WindupSpeed";
        public const string PunchClip = "Punch";

        // (FSM/animator state, mech clip)
        private static readonly (string state, string clip)[] States =
        {
            ("Idle", "Idle"),
            ("Approach", "Walk"),
            ("Telegraph", PunchClip),
            ("Attack", PunchClip),
            ("Stagger", "HitRecieve_1"),
            ("KnockedDown", "HitRecieve_2"),
            ("Dead", "Death"),
        };

        public static AnimatorController Build(string mechFbxPath, string controllerPath)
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

            for (int i = 0; i < States.Length; i++)
            {
                var (stateName, clipName) = States[i];
                var clip = FindClip(mechFbxPath, clipName);
                if (clip == null)
                {
                    Debug.LogError($"[NRB] MechAnimatorBuilder: '{clipName}' not found in {mechFbxPath}.");
                    continue;
                }
                var state = machine.AddState(stateName, new Vector3(300 + (i % 3) * 220, 60 + (i / 3) * 70, 0));
                state.motion = clip;
                state.writeDefaultValues = true;
                if (stateName == "Telegraph")
                {
                    state.speedParameterActive = true;
                    state.speedParameter = WindupSpeedParam;
                }
                if (stateName == "Idle") machine.defaultState = state;
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[NRB] Built {controllerPath} from {System.IO.Path.GetFileName(mechFbxPath)}.");
            return controller;
        }

        public static AnimationClip FindClip(string fbxPath, string clipName)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                if (asset is AnimationClip c && c.name == clipName) return c;
            return null;
        }

        /// <summary>
        /// Finds where in a punch clip (0..1) a hand is furthest forward from the body, i.e. the impact frame.
        /// Samples the clip on a temporary instance; the mech faces +Z.
        /// </summary>
        public static float DetectImpactNormalized(string mechFbxPath, AnimationClip clip)
        {
            var instance = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(mechFbxPath));
            try
            {
                Transform body = null, left = null, right = null;
                foreach (var t in instance.GetComponentsInChildren<Transform>())
                {
                    if (t.name == "Body") body = t;
                    else if (t.name == "LowerArm.L") left = t;
                    else if (t.name == "LowerArm.R") right = t;
                }
                if (body == null || (left == null && right == null)) return 0.45f;

                const int samples = 60;
                float best = float.MinValue, bestT = 0.45f;
                for (int i = 0; i <= samples; i++)
                {
                    float n = i / (float)samples;
                    clip.SampleAnimation(instance, n * clip.length);
                    float reach = Mathf.Max(left ? left.position.z - body.position.z : float.MinValue,
                                            right ? right.position.z - body.position.z : float.MinValue);
                    if (reach > best)
                    {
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
    }
}
