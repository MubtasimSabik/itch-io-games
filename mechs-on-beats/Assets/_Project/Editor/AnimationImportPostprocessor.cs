using System.Text;
using UnityEditor;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Enforces import rules for everything under Art/Characters so dropping in a new CC0 model or
    /// animation pack needs no manual Inspector setup:
    /// - Base models: Humanoid rig, avatar created from the model, no animation import.
    /// - Animation packs: Humanoid rig with the avatar copied from the reference base model, clips renamed
    ///   (Blender's "Armature|" prefix stripped), *_Loop clips loop, root motion baked into the pose.
    /// - Hair: left alone (rigged to the head bone only, so a Humanoid avatar can't be built from it).
    /// Changes are logged so the import step is visible in the console.
    /// </summary>
    public class AnimationImportPostprocessor : AssetPostprocessor
    {
        private const string CharactersRoot = "Assets/_Project/Art/Characters/";
        private const string ModelsFolder = CharactersRoot + "BaseCharacters/Models/";
        private const string AnimationsFolder = CharactersRoot + "Animations/";
        public const string ReferenceModelPath = ModelsFolder + "Superhero_Male_FullBody.fbx";

        // Bump when the rules change so Unity reimports affected assets.
        public override uint GetVersion() => 3;

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(CharactersRoot)) return;
            var importer = (ModelImporter)assetImporter;
            var log = new StringBuilder();

            if (assetPath.StartsWith(ModelsFolder))
            {
                Set(log, "rig", importer.animationType, ModelImporterAnimationType.Human, v => importer.animationType = v);
                Set(log, "avatar", importer.avatarSetup, ModelImporterAvatarSetup.CreateFromThisModel, v => importer.avatarSetup = v);
                Set(log, "importAnimation", importer.importAnimation, false, v => importer.importAnimation = v);
            }
            else if (assetPath.StartsWith(AnimationsFolder))
            {
                Set(log, "rig", importer.animationType, ModelImporterAnimationType.Human, v => importer.animationType = v);
                Set(log, "importAnimation", importer.importAnimation, true, v => importer.importAnimation = v);

                // Sharing one avatar keeps retargeting exact; fall back to the pack's own skeleton
                // (same Quaternius rig) if the reference model hasn't imported yet.
                var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(ReferenceModelPath);
                if (avatar != null && avatar.isHuman)
                {
                    Set(log, "avatar", importer.avatarSetup, ModelImporterAvatarSetup.CopyFromOther, v => importer.avatarSetup = v);
                    if (importer.sourceAvatar != avatar)
                    {
                        importer.sourceAvatar = avatar;
                        log.Append(" sourceAvatar=").Append(avatar.name);
                    }
                }
                else
                {
                    Set(log, "avatar", importer.avatarSetup, ModelImporterAvatarSetup.CreateFromThisModel, v => importer.avatarSetup = v);
                    Debug.LogWarning($"[NRB Import] Reference avatar not ready; {assetPath} builds its own. Run NRB/Reimport Characters.");
                }

                Set(log, "compression", importer.animationCompression, ModelImporterAnimationCompression.Optimal,
                    v => importer.animationCompression = v);
            }
            else
            {
                return; // Hair and anything else: untouched.
            }

            if (log.Length > 0) Debug.Log($"[NRB Import] {assetPath}:{log}");
        }

        private void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(AnimationsFolder)) return;
            var importer = (ModelImporter)assetImporter;

            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;

            int looped = 0;
            foreach (var clip in clips)
            {
                clip.name = CleanName(clip.name);
                clip.loopTime = clip.name.EndsWith("_Loop");
                if (clip.loopTime) looped++;

                // Physics owns movement: bake every root channel into the pose so clips play in place.
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
            Debug.Log($"[NRB Import] {assetPath}: {clips.Length} clips, {looped} looping, root motion baked into pose.");
        }

        public static string CleanName(string name)
        {
            int bar = name.LastIndexOf('|');
            return bar >= 0 ? name.Substring(bar + 1) : name;
        }

        private static void Set<T>(StringBuilder log, string label, T current, T wanted, System.Action<T> apply)
        {
            if (Equals(current, wanted)) return;
            apply(wanted);
            log.Append(' ').Append(label).Append('=').Append(wanted);
        }

        [MenuItem("NRB/Reimport Characters")]
        public static void ReimportCharacters()
        {
            // Models first so the animation packs can copy their avatar.
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelsFolder.TrimEnd('/') }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { AnimationsFolder.TrimEnd('/') }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
        }
    }
}
