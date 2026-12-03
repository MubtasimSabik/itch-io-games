using NeonRhythmBrawl.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// The prompt box for the stages and the Gauntlet (developer 2026-12-03: they reused the tutorial's prompt, which the
    /// developer widened for the tutorial's long instructions). Same TutorialPrompt component (fades in and out), its own
    /// prefab: a box sized for short call-outs (GO! >>, WAVE 12, STAGE CLEAR, GAUNTLET CLEAR) with a magenta border, so
    /// combat call-outs read differently from the tutorial's cyan instructions. Edit Prefabs/StagePrompt freely; the
    /// builder only makes it if it's missing (the "Rebuild" item starts it over).
    /// </summary>
    public static class StagePromptBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/StagePrompt.prefab";
        private static readonly Color Plate = new Color(0.04f, 0.04f, 0.11f, 0.92f);
        private static readonly Color Border = new Color(1f, 0.17f, 0.84f);

        /// <summary>The stage prompt prefab, built if missing.</summary>
        public static GameObject Ensure()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            return prefab != null ? prefab : Build();
        }

        [MenuItem("NRB/Stages/Rebuild Stage Prompt")]
        public static GameObject Build()
        {
            var canvasGo = new GameObject("StagePrompt", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 55; // above the HUD, below the dialogue box
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var plate = (RectTransform)new GameObject("Plate", typeof(RectTransform)).transform;
            plate.SetParent(canvasGo.transform, false);
            plate.anchorMin = plate.anchorMax = new Vector2(0.5f, 1f);
            plate.pivot = new Vector2(0.5f, 1f);
            plate.sizeDelta = new Vector2(620f, 84f);
            plate.anchoredPosition = new Vector2(0f, -130f);
            plate.gameObject.AddComponent<Image>().color = Plate;
            var outline = plate.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3f, 3f);
            outline.effectColor = Border;
            var group = plate.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            var labelGo = new GameObject("Text", typeof(RectTransform));
            labelGo.transform.SetParent(plate, false);
            var label = labelGo.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 44;
            label.fontStyle = FontStyle.Bold;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Overflow; // short call-outs never wrap mid-word
            label.raycastTarget = false;
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            label.text = "WAVE 12";

            var prompt = canvasGo.AddComponent<TutorialPrompt>();
            BuilderUtils.SetRef(prompt, "group", group);
            BuilderUtils.SetRef(prompt, "label", label);

            var prefab = PrefabUtility.SaveAsPrefabAsset(canvasGo, PrefabPath);
            Object.DestroyImmediate(canvasGo);
            Debug.Log("[NRB] Built " + PrefabPath);
            return prefab;
        }

        /// <summary>Swaps the open scene's tutorial prompt for the stage prompt (rewiring everything that used it).</summary>
        [MenuItem("NRB/Stages/Use Stage Prompt In Open Scene")]
        public static void UseInOpenSceneMenu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (UseIn(scene)) EditorSceneManager.MarkSceneDirty(scene);
        }

        /// <summary>
        /// Replaces every TutorialPrompt made from the tutorial's prefab in <paramref name="scene"/> with a StagePrompt
        /// instance, pointing every reference to the old one (StageDirector, GauntletDirector...) at the new one.
        /// </summary>
        public static bool UseIn(UnityEngine.SceneManagement.Scene scene)
        {
            var tutorialPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StoryBuilder.PromptPrefabPath);
            TutorialPrompt old = null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var p in root.GetComponentsInChildren<TutorialPrompt>(true))
                    if (PrefabUtility.GetCorrespondingObjectFromSource(p.gameObject) == tutorialPrefab) old = p;
            if (old == null) return false;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(Ensure(), scene);
            var fresh = instance.GetComponent<TutorialPrompt>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour == null || behaviour == old) continue;
                    var so = new SerializedObject(behaviour);
                    var it = so.GetIterator();
                    bool changed = false;
                    while (it.Next(true))
                        if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == old)
                        {
                            it.objectReferenceValue = fresh;
                            changed = true;
                        }
                    if (changed) so.ApplyModifiedPropertiesWithoutUndo();
                }
            Object.DestroyImmediate(old.gameObject);
            return true;
        }

        /// <summary>Stages 1-4 and the Gauntlet switch to the stage prompt (opened additively, saved, closed).</summary>
        [MenuItem("NRB/Stages/Use Stage Prompt In All Stages")]
        public static void UseInAllStages()
        {
            string[] scenes =
            {
                "Assets/_Project/Scenes/Stage1.unity", "Assets/_Project/Scenes/Stage2.unity",
                "Assets/_Project/Scenes/Stage3.unity", "Assets/_Project/Scenes/Stage4.unity",
                "Assets/_Project/Scenes/Gauntlet.unity",
            };
            foreach (var path in scenes)
            {
                var scene = EditorSceneManager.GetSceneByPath(path);
                bool opened = false;
                if (!scene.isLoaded)
                {
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    opened = true;
                }
                bool changed = UseIn(scene);
                if (changed) EditorSceneManager.SaveScene(scene);
                Debug.Log("[NRB] " + path + (changed ? ": stage prompt in" : ": no tutorial prompt to swap"));
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
