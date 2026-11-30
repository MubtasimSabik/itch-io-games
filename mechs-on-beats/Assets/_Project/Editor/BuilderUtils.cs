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

        /// <summary>
        /// Parry states play the ParryClipStart..ParryClipEnd slice of their attack clip over ParryAnimDuration
        /// (the state starts at ParryClipStart and leaves when the duration is up).
        /// </summary>
        public static void ApplyParrySpeeds(UnityEditor.Animations.AnimatorStateMachine machine)
        {
            var feel = AssetDatabase.LoadAssetAtPath<NeonRhythmBrawl.Combat.FeelTuning>(CombatDataBuilder.FeelPath);
            if (feel == null) return;
            foreach (var child in machine.states)
            {
                var state = child.state;
                if (!state.name.StartsWith("Parry") || !(state.motion is AnimationClip clip)) continue;
                float portion = Mathf.Max(0.05f, feel.ParryClipEnd - feel.ParryClipStart);
                state.speed = clip.length * portion / Mathf.Max(0.05f, feel.ParryAnimDuration);
            }
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
