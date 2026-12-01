using System.Collections.Generic;
using NeonRhythmBrawl.Friends;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// NRB/Build Friend Bots: Prefabs/Friends/FriendBot_Legs (Enemy_2Legs) and FriendBot_Arms (Enemy_Flying), the
    /// kidnapped friends. Generic rigs with their own clips in a generated controller (state = clip name, Idle default),
    /// scaled to ~1.1 m, red enemy eyes swapped for glowing cyan. Existing prefabs keep their scale and materials.
    /// </summary>
    public static class FriendBotBuilder
    {
        private const string Folder = AnimationImportPostprocessor.FriendsFolder;
        private const string PrefabFolder = "Assets/_Project/Prefabs/Friends";
        private const float TargetHeight = 1.1f;

        private static readonly (string name, string display, string fbx, string eyeMaterial)[] Bots =
        {
            ("FriendBot_Legs", "LEGS", "Enemy_2Legs", "Eye"),
            ("FriendBot_Arms", "ARMS", "Enemy_Flying", "Material"),
        };

        [MenuItem("NRB/Build Friend Bots")]
        public static void BuildAll()
        {
            foreach (var bot in Bots) Build(bot.name, bot.display, Folder + bot.fbx + ".fbx", bot.eyeMaterial);
        }

        private static void Build(string name, string display, string fbxPath, string eyeMaterial)
        {
            string prefabPath = PrefabFolder + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var existingModel = existing != null ? existing.transform.Find("Visual/Model") : null;

            var controller = BuildController(fbxPath, "Assets/_Project/Art/Characters/Animators/" + name + ".controller");

            var root = new GameObject(name);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath));
            model.name = "Model";
            model.transform.SetParent(visual, false);

            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            if (existingModel != null)
            {
                model.transform.localScale = existingModel.localScale;
                model.transform.localPosition = existingModel.localPosition;
                var keep = existingModel.GetComponentInChildren<SkinnedMeshRenderer>();
                var renderer = model.GetComponentInChildren<SkinnedMeshRenderer>();
                if (keep != null && renderer != null) renderer.sharedMaterials = keep.sharedMaterials;
                root.transform.localScale = existing.transform.localScale;
            }
            else
            {
                // Measure the idle pose and scale to the target height, feet on y = 0.
                var idle = MechAnimatorBuilder.FindClip(fbxPath, "Idle");
                if (idle != null) idle.SampleAnimation(model, 0f);
                var renderers = model.GetComponentsInChildren<Renderer>();
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                float scale = TargetHeight / bounds.size.y;
                model.transform.localScale *= scale;
                model.transform.localPosition = new Vector3(0f, -(bounds.min.y - root.transform.position.y) * scale, 0f);
                FriendlyEyes(model, name, eyeMaterial);
            }

            var bot = root.AddComponent<FriendBot>();
            BuilderUtils.SetRef(bot, "visual", visual);
            BuilderUtils.SetRef(bot, "animator", animator);
            var so = new SerializedObject(bot);
            so.FindProperty("displayName").stringValue = display;
            so.ApplyModifiedPropertiesWithoutUndo();

            BuilderUtils.EnsureFolder(PrefabFolder);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[NRB] Built " + prefabPath);
        }

        /// <summary>The kit made these as enemies with red eyes; friends get the player's glowing cyan.</summary>
        private static void FriendlyEyes(GameObject model, string name, string eyeMaterial)
        {
            string folder = BuilderUtils.MaterialFolder + "/Friends";
            BuilderUtils.EnsureFolder(folder);
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].name != eyeMaterial) continue;
                    string path = folder + "/M_" + name + "_Eye.mat";
                    var eye = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (eye == null)
                    {
                        eye = new Material(mats[i]);
                        var cyan = BuilderUtils.Hex("#00F0FF");
                        eye.SetColor("_BaseColor", cyan);
                        eye.SetColor("_EmissionColor", cyan * 2f);
                        eye.EnableKeyword("_EMISSION");
                        AssetDatabase.CreateAsset(eye, path);
                    }
                    mats[i] = eye;
                }
                r.sharedMaterials = mats;
            }
        }

        /// <summary>One state per clip (state name = clip name), Idle as default. Regenerated output.</summary>
        private static AnimatorController BuildController(string fbxPath, string controllerPath)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;
            foreach (var child in machine.states) machine.RemoveState(child.state);

            var clips = new List<AnimationClip>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                if (asset is AnimationClip c && !c.name.StartsWith("__preview")) clips.Add(c);
            for (int i = 0; i < clips.Count; i++)
            {
                var state = machine.AddState(clips[i].name, new Vector3(300 + (i % 3) * 220, 60 + (i / 3) * 70, 0));
                state.motion = clips[i];
                state.writeDefaultValues = true;
                if (clips[i].name == "Idle") machine.defaultState = state;
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }
    }
}
