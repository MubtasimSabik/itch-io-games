using System.Text;
using UnityEditor;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Enforces import rules for everything under Art/Characters so dropping in a new CC0 model or
    /// animation pack needs no manual Inspector setup:
    /// - Base models: Humanoid rig, avatar created from the model, no animation import.
    /// - Animation packs: Humanoid rig with an avatar built from the pack's own skeleton, clips renamed
    ///   (Blender's "Armature|" prefix stripped), *_Loop clips loop, root motion baked into the pose.
    /// - Hair: left alone (rigged to the head bone only, so a Humanoid avatar can't be built from it).
    /// Changes are logged so the import step is visible in the console.
    /// </summary>
    public class AnimationImportPostprocessor : AssetPostprocessor
    {
        private const string CharactersRoot = "Assets/_Project/Art/Characters/";
        private const string ModelsFolder = CharactersRoot + "BaseCharacters/Models/";
        private const string AnimationsFolder = CharactersRoot + "Animations/";
        public const string MechsFolder = CharactersRoot + "Mechs/";
        // Friendly robots (Cyberpunk Game Kit Enemy_2Legs / Enemy_Flying): Generic with their own clips, like the
        // non-humanoid mechs.
        public const string FriendsFolder = CharactersRoot + "Friends/";

        // Mech clips don't use the _Loop suffix, so their looping clips are listed by name.
        private static readonly System.Collections.Generic.HashSet<string> MechLoops =
            new System.Collections.Generic.HashSet<string>
            { "Idle", "Walk", "Run", "Walk_Tall", "Run_Tall", "Walk_Holding", "Run_Holding", "Dance" };
        public const string ReferenceModelPath = ModelsFolder + "Superhero_Male_FullBody.fbx";

        // Bump when the rules change so Unity reimports affected assets.
        public override uint GetVersion() => 13;

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(CharactersRoot)) return;
            var importer = (ModelImporter)assetImporter;
            var log = new StringBuilder();

            if (assetPath.StartsWith(ModelsFolder))
            {
                Set(log, "rig", importer.animationType, ModelImporterAnimationType.Human, v => importer.animationType = v);
                Set(log, "avatar", importer.avatarSetup, ModelImporterAvatarSetup.CreateFromThisModel, v => importer.avatarSetup = v);
                // The cyber character ships its own clips (kicks, punches); import them as extra humanoid clips.
                bool cyber = IsCyber(assetPath);
                Set(log, "importAnimation", importer.importAnimation, cyber, v => importer.importAnimation = v);
                if (cyber) ApplyBoneMap(importer, log, CyberBoneMap);
            }
            else if (assetPath.StartsWith(AnimationsFolder))
            {
                Set(log, "rig", importer.animationType, ModelImporterAnimationType.Human, v => importer.animationType = v);
                Set(log, "importAnimation", importer.importAnimation, true, v => importer.importAnimation = v);

                // Each pack builds its avatar from its own skeleton. Copying the base model's avatar looked tidier
                // but the pack skeleton's leg lengths differ from the Superhero body ("Copied Avatar Rig
                // Configuration mis-match", up to 5 cm), which corrupts the clips. Humanoid retargeting maps
                // pack avatar -> character avatar at runtime anyway.
                Set(log, "avatar", importer.avatarSetup, ModelImporterAvatarSetup.CreateFromThisModel, v => importer.avatarSetup = v);
                if (importer.sourceAvatar != null)
                {
                    importer.sourceAvatar = null;
                    log.Append(" sourceAvatar=none");
                }

                Set(log, "compression", importer.animationCompression, ModelImporterAnimationCompression.Optimal,
                    v => importer.animationCompression = v);
            }
            else if (assetPath.StartsWith(MechsFolder) || assetPath.StartsWith(FriendsFolder))
            {
                // Enemies (Animated Mech Pack). Stan and Mike share the cyber character's rig family, so they
                // become Humanoid with an explicit bone map and can play every player clip (block, hit
                // reactions, knockdown/get-up) as well as their own. George (3-segment legs) and Leela (no
                // arms) can't map to a humanoid and stay Generic with their own clips.
                bool humanoid = IsHumanoidMech(assetPath);
                Set(log, "rig", importer.animationType,
                    humanoid ? ModelImporterAnimationType.Human : ModelImporterAnimationType.Generic,
                    v => importer.animationType = v);
                if (humanoid) ApplyBoneMap(importer, log, MechBoneMap);
                Set(log, "avatar", importer.avatarSetup, ModelImporterAvatarSetup.CreateFromThisModel, v => importer.avatarSetup = v);
                Set(log, "importAnimation", importer.importAnimation, true, v => importer.importAnimation = v);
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
            bool mech = assetPath.StartsWith(MechsFolder) || assetPath.StartsWith(FriendsFolder);
            if (!assetPath.StartsWith(AnimationsFolder) && !IsCyber(assetPath) && !mech) return;
            var importer = (ModelImporter)assetImporter;

            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;

            // The cyber kit's and the humanoid mechs' own clips were authored facing the opposite way to the UAL
            // packs, so they'd play back turned around on the same character. Rotate their baked root to match.
            float yawOffset = IsCyber(assetPath) || IsHumanoidMech(assetPath) ? 180f : 0f;

            int looped = 0;
            foreach (var clip in clips)
            {
                clip.name = CleanName(clip.name);
                clip.loopTime = clip.name.EndsWith("_Loop") || (mech && MechLoops.Contains(clip.name)) || IsLoopingAlias(clip.name);
                if (clip.loopTime) looped++;

                // Physics owns movement: bake every root channel into the pose so clips play in place.
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalPositionXZ = true;
                clip.rotationOffset = yawOffset;
            }
            clips = AddAliases(clips);
            importer.clipAnimations = clips;
            Debug.Log($"[NRB Import] {assetPath}: {clips.Length} clips, {looped} looping, root motion baked into pose.");
        }

        /// <summary>
        /// The Cyberpunk Game Kit character's feet are IK control bones parented to Root, not to the shins,
        /// so Unity can't auto-map a Humanoid. Map the shin end bones as feet instead; FootFollower makes the
        /// real foot bones track them at runtime.
        /// </summary>
        private static readonly (string human, string bone)[] CyberBoneMap =
        {
            ("Hips", "Body"), ("Spine", "Abdomen"), ("Chest", "Torso"), ("UpperChest", "Chest"),
            ("Neck", "Neck"), ("Head", "Head"),
            ("LeftShoulder", "Shoulder.L"), ("LeftUpperArm", "UpperArm.L"), ("LeftLowerArm", "LowerArm.L"), ("LeftHand", "Hand.L"),
            ("RightShoulder", "Shoulder.R"), ("RightUpperArm", "UpperArm.R"), ("RightLowerArm", "LowerArm.R"), ("RightHand", "Hand.R"),
            ("LeftUpperLeg", "UpperLeg.L"), ("LeftLowerLeg", "LowerLeg.L"), ("LeftFoot", "LowerLeg.L_end"),
            ("RightUpperLeg", "UpperLeg.R"), ("RightLowerLeg", "LowerLeg.R"), ("RightFoot", "LowerLeg.R_end"),
        };

        /// <summary>
        /// Stan / Mike: same layout as the cyber rig (IK feet under the armature root, no Hips bone between
        /// Body and Torso, four palm bones instead of one hand). Shin end bones stand in for feet (FootFollower
        /// moves the real ones) and the index palm stands in for the hand.
        /// </summary>
        private static readonly (string human, string bone)[] MechBoneMap =
        {
            ("Hips", "Body"), ("Spine", "Torso"), ("Chest", "Chest"),
            ("Neck", "Neck"), ("Head", "Head"),
            ("LeftShoulder", "Shoulder.L"), ("LeftUpperArm", "UpperArm.L"), ("LeftLowerArm", "LowerArm.L"), ("LeftHand", "PalmI.L"),
            ("RightShoulder", "Shoulder.R"), ("RightUpperArm", "UpperArm.R"), ("RightLowerArm", "LowerArm.R"), ("RightHand", "PalmI.R"),
            ("LeftUpperLeg", "UpperLeg.L"), ("LeftLowerLeg", "LowerLeg.L"), ("LeftFoot", "LowerLeg.L_end"),
            ("RightUpperLeg", "UpperLeg.R"), ("RightLowerLeg", "LowerLeg.R"), ("RightFoot", "LowerLeg.R_end"),
        };

        // Only the flat-colour exports: the textured ones (Mechs/Bosses/Boss_*.fbx) were exported without the
        // *_end leaf bones the feet map to, so they stay Generic and only lend their textured mesh (see
        // BossPrefabBuilder, which reskins the humanoid flat rig with it).
        private static readonly string[] HumanoidMechs = { "Mech_Stan.fbx", "Mech_Mike.fbx" };

        public static bool IsHumanoidMech(string path) =>
            path.StartsWith(MechsFolder) && System.Array.IndexOf(HumanoidMechs, System.IO.Path.GetFileName(path)) >= 0;

        private const string CyberPrefix = "Cyber_";

        private static bool IsCyber(string path) =>
            path.StartsWith(ModelsFolder) && System.IO.Path.GetFileName(path).StartsWith(CyberPrefix);

        private static void ApplyBoneMap(ModelImporter importer, StringBuilder log, (string human, string bone)[] map)
        {
            var description = importer.humanDescription;
            // The skeleton list comes from a previous import; on the very first import there isn't one yet.
            if (description.skeleton == null || description.skeleton.Length == 0)
            {
                Debug.LogWarning("[NRB Import] Bone map needs the skeleton from a previous import; run NRB/Reimport Characters.");
                return;
            }

            if (description.human != null && description.human.Length == map.Length)
            {
                bool same = true;
                for (int i = 0; i < map.Length && same; i++)
                    same = description.human[i].humanName == map[i].human && description.human[i].boneName == map[i].bone;
                if (same) return;
            }

            var human = new HumanBone[map.Length];
            for (int i = 0; i < map.Length; i++)
            {
                human[i] = new HumanBone { humanName = map[i].human, boneName = map[i].bone };
                human[i].limit.useDefaultValues = true;
            }
            description.human = human;
            importer.humanDescription = description;
            log.Append(" boneMap=explicit(feet->shin ends)");
        }

        /// <summary>
        /// Duplicate clips cut from the same take under a new name. Lets one animation serve two attacks
        /// (e.g. ground and air uppercut) with different frame data, since events live on the clip.
        /// Optionally a slice (normalized start/end of the source) and looping, e.g. a held pose cut from the
        /// first frames of a clip.
        /// </summary>
        private static readonly (string file, string source, string alias, float start, float end, bool loop)[] ClipAliases =
        {
            ("UAL2_Standard.fbx", "Sword_Regular_A", "Sword_Regular_A_Air", 0f, 1f, false),
            ("Cyber_Character.fbx", "Kick_Right", "Kick_Right_Air", 0f, 1f, false),
        };

        private static bool IsLoopingAlias(string clipName)
        {
            foreach (var entry in ClipAliases)
                if (entry.alias == clipName) return entry.loop;
            return false;
        }

        private ModelImporterClipAnimation[] AddAliases(ModelImporterClipAnimation[] clips)
        {
            string file = System.IO.Path.GetFileName(assetPath);
            var list = new System.Collections.Generic.List<ModelImporterClipAnimation>(clips);
            foreach (var (aliasFile, source, alias, start, end, loop) in ClipAliases)
            {
                if (aliasFile != file || list.Exists(c => c.name == alias)) continue;
                var src = list.Find(c => c.name == source);
                if (src == null) continue;
                list.Add(new ModelImporterClipAnimation
                {
                    name = alias,
                    takeName = src.takeName,
                    firstFrame = Mathf.Lerp(src.firstFrame, src.lastFrame, start),
                    lastFrame = Mathf.Max(Mathf.Lerp(src.firstFrame, src.lastFrame, end), Mathf.Lerp(src.firstFrame, src.lastFrame, start) + 2f),
                    loopTime = loop || src.loopTime,
                    loopPose = src.loopPose,
                    lockRootRotation = src.lockRootRotation,
                    lockRootHeightY = src.lockRootHeightY,
                    lockRootPositionXZ = src.lockRootPositionXZ,
                    keepOriginalOrientation = src.keepOriginalOrientation,
                    keepOriginalPositionY = src.keepOriginalPositionY,
                    keepOriginalPositionXZ = src.keepOriginalPositionXZ,
                    heightFromFeet = src.heightFromFeet,
                    rotationOffset = src.rotationOffset,
                    heightOffset = src.heightOffset,
                    mirror = src.mirror,
                });
                Debug.Log($"[NRB Import] {file}: alias clip {alias} ← {source}");
            }
            return list.ToArray();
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
            // Models twice: the explicit bone maps need the skeleton recorded by a previous import.
            for (int pass = 0; pass < 2; pass++)
                foreach (var folder in new[] { ModelsFolder, MechsFolder })
                    foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { folder.TrimEnd('/') }))
                        AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { AnimationsFolder.TrimEnd('/') }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
        }
    }
}
