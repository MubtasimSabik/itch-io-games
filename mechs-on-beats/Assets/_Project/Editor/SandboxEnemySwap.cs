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
