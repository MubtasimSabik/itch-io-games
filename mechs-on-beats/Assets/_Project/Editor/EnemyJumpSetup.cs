using NeonRhythmBrawl.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Enemy jumping (developer 2026-12-02): adds a "Jump" state (the mech's own Jump clip) to the existing grunt and
    /// boss animator controllers without rebuilding them (MechAnimatorBuilder adds it on future builds), and switches
    /// jumping off for the tutorial's dummy Leela (she must hold her spot).
    /// </summary>
    public static class EnemyJumpSetup
    {
        private const string AnimatorFolder = "Assets/_Project/Art/Characters/Animators";
        private const string TutorialLeelaTuning = "Assets/_Project/Data/Enemies/Tutorial_Leela_Tuning.asset";

        [MenuItem("NRB/Enemies/Add Jump To Mech Animators")]
        public static void Run()
        {
            int added = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:AnimatorController", new[] { AnimatorFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!file.StartsWith("Boss_") && !file.StartsWith("Grunts_") && !file.StartsWith("Mech_")) continue;
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                if (AddJump(controller)) added++;
            }

            var leela = AssetDatabase.LoadAssetAtPath<EnemyTuning>(TutorialLeelaTuning);
            if (leela != null)
            {
                var so = new SerializedObject(leela);
                so.FindProperty("canJump").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(leela);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[NRB] Added a Jump state to {added} mech animator(s); tutorial Leela can't jump.");
        }

        /// <summary>Adds "Jump" with the clip from the same FBX the Idle state uses. False if already there / no clip.</summary>
        private static bool AddJump(AnimatorController controller)
        {
            var machine = controller.layers[0].stateMachine;
            AnimatorState idle = null;
            foreach (var child in machine.states)
            {
                if (child.state.name == "Jump") return false;
                if (child.state.name == "Idle") idle = child.state;
            }
            if (idle == null || idle.motion == null) return false;
            string fbx = AssetDatabase.GetAssetPath(idle.motion);
            var clip = MechAnimatorBuilder.FindClip(fbx, "Jump");
            if (clip == null)
            {
                Debug.LogWarning($"[NRB] No 'Jump' clip in {fbx}; {controller.name} jumps in its idle pose.");
                clip = idle.motion as AnimationClip;
            }
            var state = machine.AddState("Jump", new Vector3(80, 520, 0));
            state.motion = clip;
            state.writeDefaultValues = true;
            EditorUtility.SetDirty(controller);
            return true;
        }
    }
}
