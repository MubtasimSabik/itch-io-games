using UnityEditor;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>Shared helpers for the NRB/… builders.</summary>
    internal static class BuilderUtils
    {
        public const string MaterialFolder = "Assets/_Project/Art/Materials";

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        // Placeholder URP/Lit materials until the NeonLit shader lands on Day 4.
        public static Material GetOrCreateMaterial(string name, Color baseColor, Color emission)
        {
            EnsureFolder(MaterialFolder);
            string path = MaterialFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", 0.2f);
            bool emissive = emission.maxColorComponent > 0f;
            mat.SetColor("_EmissionColor", emission);
            if (emissive) mat.EnableKeyword("_EMISSION");
            else mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = emissive ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetRefArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetLayerMask(Object target, string field, params string[] layers)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).intValue = LayerMask.GetMask(layers);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("NRB/Rebuild Everything", priority = 0)]
        public static void RebuildEverything()
        {
            // Order matters: data → events in clips → state speeds → prefab → scene.
            CombatDataBuilder.Build();
            AttackEventSync.Sync();
            AnimatorBuilder.Build();
            PlayerPrefabBuilder.Build();
            EnemyPrefabBuilder.Build();
            SandboxSceneBuilder.Build();
        }

        public const string ParryArmsLayer = "ParryArms";
        private const string ArmsMaskPath = "Assets/_Project/Art/Characters/Animators/ArmsOnly.mask";
        private const string UAL1Path = "Assets/_Project/Art/Characters/Animations/UAL1_Standard.fbx";
        private const string UAL2Path = "Assets/_Project/Art/Characters/Animations/UAL2_Standard.fbx";
        // Parry variant → attack clip (A = Attack 3 uppercut, B = Attack 2 backhand).
        private static readonly (string state, string clip)[] ParryClips =
            { ("ParryA", "Sword_Regular_A"), ("ParryB", "Sword_Regular_B") };

        /// <summary>
        /// Parry swings play on an arms-only overlay layer (head + arms, no hips or legs) over idle legs on the
        /// base layer, so the attack clips' crouch never reaches the legs. Each variant plays its FeelTuning
        /// slice over its own duration (start offset in code, speed here). Base-layer states ParryA/ParryB
        /// must exist too (idle) so the FSM has somewhere to cross-fade.
        /// </summary>
        public static void AddParryArmsLayer(UnityEditor.Animations.AnimatorController controller)
        {
            var layers = controller.layers;
            int index = System.Array.FindIndex(layers, l => l.name == ParryArmsLayer);
            if (index < 0)
            {
                controller.AddLayer(ParryArmsLayer);
                layers = controller.layers;
                index = layers.Length - 1;
            }
            layers[index].avatarMask = GetOrCreateArmsMask();
            layers[index].blendingMode = UnityEditor.Animations.AnimatorLayerBlendingMode.Override;
            layers[index].defaultWeight = 0f;
            controller.layers = layers;

            var machine = controller.layers[index].stateMachine;
            foreach (var child in machine.states) machine.RemoveState(child.state);
            machine.defaultState = machine.AddState("Empty", new Vector3(300, -20, 0));

            var feel = AssetDatabase.LoadAssetAtPath<NeonRhythmBrawl.Combat.FeelTuning>(CombatDataBuilder.FeelPath);
            for (int i = 0; i < ParryClips.Length; i++)
            {
                var clip = FindClip(UAL2Path, ParryClips[i].clip);
                if (clip == null) continue;
                var state = machine.AddState(ParryClips[i].state, new Vector3(300 + i * 220, 60, 0));
                state.motion = clip;
                state.writeDefaultValues = true;
                if (feel != null)
                {
                    feel.GetParrySlice(i, out float start, out float end);
                    state.speed = clip.length * Mathf.Max(0.05f, end - start) / Mathf.Max(0.05f, feel.GetParryDuration(i));
                }
            }
        }

        /// <summary>Base-layer parry states: plain idle, so the legs never bend during a parry.</summary>
        public static void AddParryBaseStates(UnityEditor.Animations.AnimatorStateMachine machine)
        {
            var idle = FindClip(UAL1Path, "Idle_Loop");
            for (int i = 0; i < ParryClips.Length; i++)
            {
                var state = machine.AddState(ParryClips[i].state, new Vector3(300 + i * 220, 600, 0));
                state.motion = idle;
                state.writeDefaultValues = true;
            }
        }

        private static AvatarMask GetOrCreateArmsMask()
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(ArmsMaskPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, ArmsMaskPath);
            }
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                bool arms = part == AvatarMaskBodyPart.Head
                            || part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                            || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers
                            || part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK;
                mask.SetHumanoidBodyPartActive(part, arms);
            }
            EditorUtility.SetDirty(mask);
            return mask;
        }

        private static AnimationClip FindClip(string fbx, string name)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (asset is AnimationClip c && c.name == name) return c;
            return null;
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
