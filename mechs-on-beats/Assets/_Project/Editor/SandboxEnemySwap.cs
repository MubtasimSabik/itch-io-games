using NeonRhythmBrawl.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Test helper: NRB/Sandbox Enemy/… replaces the enemies under "Enemies" in the open scene with one instance
    /// of the chosen prefab (same spot, wired into the respawner) and saves. For fighting each boss before the
    /// story sections exist.
    /// </summary>
    public static class SandboxEnemySwap
    {
        [MenuItem("NRB/Sandbox Enemy/Grunt")] private static void Grunt() => Swap("Grunt");
        [MenuItem("NRB/Sandbox Enemy/Boss Stan")] private static void Stan() => Swap("Boss_Stan");
        [MenuItem("NRB/Sandbox Enemy/Boss Mike")] private static void Mike() => Swap("Boss_Mike");
        [MenuItem("NRB/Sandbox Enemy/Boss George")] private static void George() => Swap("Boss_George");
        [MenuItem("NRB/Sandbox Enemy/Boss Leela")] private static void Leela() => Swap("Boss_Leela");

        private static readonly (string prefab, string label)[] SwapButtons =
        {
            ("Grunt", "GRUNT"), ("Boss_Stan", "STAN"), ("Boss_Mike", "MIKE"), ("Boss_George", "GEORGE"), ("Boss_Leela", "LEELA"),
        };

        /// <summary>Adds/refreshes the in-game enemy swap buttons (DebugEnemySwapper) on the open scene's respawner.</summary>
        [MenuItem("NRB/Add Enemy Swap Buttons")]
        private static void AddSwapButtonsMenu()
        {
            if (!AddSwapButtons()) return;
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Adds/refreshes the swapper on the open scene's respawner (no save). False if there's none.</summary>
        public static bool AddSwapButtons()
        {
            var respawner = Object.FindAnyObjectByType<EnemyRespawner>();
            if (respawner == null)
            {
                Debug.LogWarning("[NRB] No EnemyRespawner in the open scene.");
                return false;
            }
            var swapper = respawner.GetComponent<DebugEnemySwapper>();
            if (swapper == null) swapper = respawner.gameObject.AddComponent<DebugEnemySwapper>();
            var prefabs = new System.Collections.Generic.List<Object>();
            var labels = new System.Collections.Generic.List<string>();
            foreach (var (prefab, label) in SwapButtons)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + prefab + ".prefab");
                if (go == null) continue;
                prefabs.Add(go.GetComponent<EnemyController>());
                labels.Add(label);
            }
            // Then every grunt variant, labelled e.g. "STAN G3".
            foreach (var spec in EnemyPrefabBuilder.GruntVariantSpecs())
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(spec.PrefabPath);
                if (go == null) continue;
                prefabs.Add(go.GetComponent<EnemyController>());
                labels.Add(spec.Name.Replace("'s Grunt ", " G").ToUpperInvariant());
            }
            BuilderUtils.SetRefArray(swapper, "prefabs", prefabs.ToArray());
            var so = new SerializedObject(swapper);
            var arr = so.FindProperty("labels");
            arr.arraySize = labels.Count;
            for (int i = 0; i < labels.Count; i++) arr.GetArrayElementAtIndex(i).stringValue = labels[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        private static void Swap(string prefabName)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[NRB] Stop Play mode before swapping the Sandbox enemy.");
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + prefabName + ".prefab");
            var respawner = Object.FindAnyObjectByType<EnemyRespawner>();
            if (prefab == null || respawner == null)
            {
                Debug.LogWarning("[NRB] Need Prefabs/" + prefabName + " and an EnemyRespawner in the open scene.");
                return;
            }

            var group = respawner.transform;
            Vector3 position = new Vector3(6f, 0f, 0f);
            foreach (var old in group.GetComponentsInChildren<EnemyController>(true))
            {
                position = old.transform.position;
                Object.DestroyImmediate(old.gameObject);
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            go.name = prefabName + "_1";
            go.transform.position = position;
            BuilderUtils.SetRefArray(respawner, "enemies", new Object[] { go.GetComponent<EnemyController>() });

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[NRB] Sandbox enemy is now " + prefabName + ".");
        }
    }
}
