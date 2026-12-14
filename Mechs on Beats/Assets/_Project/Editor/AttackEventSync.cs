using System.Collections.Generic;
using NeonRhythmBrawl.Animation;
using NeonRhythmBrawl.Combat;
using UnityEditor;
using UnityEngine;

namespace NeonRhythmBrawl.Editor
{
    /// <summary>
    /// Writes HitboxOn / HitboxOff / ComboWindowOpen events into each attack clip from its AttackData.
    /// Events go into the FBX importer's clip settings (imported clips are read-only), placed at normalized
    /// times. AnimatorBuilder sets each attack state's speed so the whole clip spans exactly the attack's
    /// frame count, which makes normalized clip time equal normalized attack time.
    /// Change frame data → run this → done.
    /// </summary>
    public static class AttackEventSync
    {
        private static readonly HashSet<string> OurEvents = new HashSet<string>
        {
            AnimationEventRelay.HitboxOnEvent,
            AnimationEventRelay.HitboxOffEvent,
            AnimationEventRelay.ComboWindowOpenEvent,
        };

        [MenuItem("NRB/Sync Attack Events")]
        public static void Sync()
        {
            // fbx path -> (clip name -> attack)
            var plan = new Dictionary<string, Dictionary<string, AttackData>>();
            foreach (var guid in AssetDatabase.FindAssets("t:AttackData"))
            {
                var attack = AssetDatabase.LoadAssetAtPath<AttackData>(AssetDatabase.GUIDToAssetPath(guid));
                if (!attack.UseAnimationEvents) continue; // timed in code (dive stomp)
                if (!AnimatorBuilder.TryGetSource(attack.AnimatorState, out var fbx, out var clip))
                {
                    Debug.LogError($"[NRB] {attack.name}: animator state '{attack.AnimatorState}' isn't in AnimatorBuilder's table.", attack);
                    continue;
                }
                if (!plan.TryGetValue(fbx, out var clips)) plan[fbx] = clips = new Dictionary<string, AttackData>();
                if (clips.TryGetValue(clip, out var other))
                {
                    Debug.LogError($"[NRB] {attack.name} and {other.name} both use clip '{clip}'; events would collide. Give one its own clip.", attack);
                    continue;
                }
                clips[clip] = attack;
            }

            int written = 0;
            foreach (var pair in plan)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(pair.Key);
                var clipSettings = importer.clipAnimations;
                if (clipSettings == null || clipSettings.Length == 0) clipSettings = importer.defaultClipAnimations;

                foreach (var clip in clipSettings)
                {
                    var kept = new List<AnimationEvent>();
                    if (clip.events != null)
                        foreach (var e in clip.events)
                            if (!OurEvents.Contains(e.functionName)) kept.Add(e);

                    if (pair.Value.TryGetValue(AnimationImportPostprocessor.CleanName(clip.name), out var attack))
                    {
                        int total = attack.TotalFrames;
                        kept.Add(Event(AnimationEventRelay.HitboxOnEvent, FrameTime.Normalized(attack.ActiveStartFrame, total)));
                        kept.Add(Event(AnimationEventRelay.HitboxOffEvent, FrameTime.Normalized(attack.ActiveEndFrame, total)));
                        if (attack.CanChain)
                            kept.Add(Event(AnimationEventRelay.ComboWindowOpenEvent, FrameTime.Normalized(attack.ComboWindowFrame, total)));
                        written++;
                        Debug.Log($"[NRB] Events → {clip.name}: on {attack.ActiveStartFrame}f, off {attack.ActiveEndFrame}f, " +
                                  $"window {(attack.CanChain ? attack.ComboWindowFrame + "f" : "none")} of {total}f.");
                    }
                    kept.Sort((a, b) => a.time.CompareTo(b.time));
                    clip.events = kept.ToArray();
                }

                importer.clipAnimations = clipSettings;
                importer.SaveAndReimport();
            }
            Debug.Log($"[NRB] Synced attack events into {written} clips. Run NRB/Build Animators to update state speeds.");
        }

        private static AnimationEvent Event(string function, float normalizedTime)
        {
            return new AnimationEvent { functionName = function, time = normalizedTime };
        }
    }
}
