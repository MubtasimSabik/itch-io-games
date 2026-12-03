using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// F1 overlay: beat readout plus per-song beat tuning. Tap T on the beat; the HUD shows your average offset and
    /// spread. C adds the average to the song's BeatMap offset (in the editor it is saved into the asset, so it ships
    /// with every build; in a dev build it only applies live and is logged). R clears the taps.
    /// Debug-only code, so IMGUI allocations are acceptable here.
    /// </summary>
    public class BeatDebugHUD : MonoBehaviour
    {
        [SerializeField] private BeatClock beatClock;
        [Tooltip("Spread (std dev) below this counts as a good clock. The Day 1 target is 30 ms.")]
        [SerializeField] private float goodSpreadMs = 30f;

        private readonly TapCalibrator taps = new TapCalibrator(16);
        private float lastTapMs;
        private float beatFlash;
        private GUIStyle label;
        private Texture2D white;

        private void Awake()
        {
            // Developer tool only: release builds have no calibration and no debug overlays (players read the
            // beat from the HUD's beat ring).
            if (!Debug.isDebugBuild)
            {
                DebugOverlay.Visible = false;
                enabled = false;
            }
        }

        private void Reset()
        {
            beatClock = GetComponent<BeatClock>();
        }

        private void OnEnable()
        {
            if (beatClock != null) beatClock.OnBeat += HandleBeat;
        }

        private void OnDisable()
        {
            if (beatClock != null) beatClock.OnBeat -= HandleBeat;
        }

        private void HandleBeat(int beat) => beatFlash = 1f;

        private void Update()
        {
            beatFlash = Mathf.Max(0f, beatFlash - Time.unscaledDeltaTime * 6f);

            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f1Key.wasPressedThisFrame) DebugOverlay.Visible = !DebugOverlay.Visible;
            if (!DebugOverlay.Visible || beatClock == null || !beatClock.IsPlaying) return;

            // T rather than Space: Space is jump once the player exists.
            if (kb.tKey.wasPressedThisFrame)
            {
                float offset = beatClock.OffsetFromNearestBeat();
                taps.Add(offset);
                lastTapMs = offset * 1000f;
            }
            if (kb.cKey.wasPressedThisFrame && taps.Count >= 4)
            {
                // Taps were measured with the current offset applied, so the correction is additive.
                beatClock.SongOffsetMs = Mathf.Round(beatClock.SongOffsetMs + (float)(taps.Mean * 1000.0));
                SaveSongOffset();
                taps.Clear();
            }
            if (kb.rKey.wasPressedThisFrame) taps.Clear();
        }

        private void SaveSongOffset()
        {
            var map = beatClock.Map;
            if (map == null)
            {
                Debug.LogWarning("[BeatDebugHUD] No BeatMap on the BeatClock: the offset only applies until Play mode " +
                                 "ends. Run NRB/Audio/Analyze Music Beats and assign the song's map.", beatClock);
                return;
            }
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(map);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(map);
            Debug.Log($"[BeatDebugHUD] Saved {map.name} offset = {map.OffsetMs:+0;-0} ms.", map);
#else
            Debug.Log($"[BeatDebugHUD] {map.name} offset now {map.OffsetMs:+0;-0} ms (live only; enter it in the asset).");
#endif
        }

        private void OnGUI()
        {
            if (!DebugOverlay.Visible || beatClock == null) return;
            EnsureStyles();

            const float w = 320f;
            // Sits below the player health bar (HUD top-left).
            const float top = 110f;
            var box = new Rect(10, top, 420, 210);
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(box, white);
            GUI.color = Color.white;

            float y = top + 6f;
            Line(ref y, $"<b>BEAT CLOCK</b>   {beatClock.Bpm:0} bpm   {(beatClock.IsPlaying ? "playing" : "waiting")}{(beatClock.UsingRealtimeFallback ? "   (realtime fallback)" : "")}");
            Line(ref y, $"Bar {beatClock.CurrentBar}   Beat {beatClock.CurrentBeat}   ({beatClock.CurrentBeat % beatClock.BeatsPerBar + 1}/{beatClock.BeatsPerBar})");
            Line(ref y, $"Song {beatClock.SongTime:0.000}s   Next {beatClock.TimeToNextBeat * 1000f:0} ms");

            // Phase bar with a flash on each beat: you should see it hit the left edge as you hear the kick.
            var bar = new Rect(16, y + 2, w - 60, 12);
            GUI.color = new Color(1f, 1f, 1f, 0.15f);
            GUI.DrawTexture(bar, white);
            GUI.color = new Color(0.54f, 0.36f, 1f);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * beatClock.BeatPhase, bar.height), white);
            GUI.color = Color.Lerp(new Color(1f, 1f, 1f, 0.1f), new Color(0f, 0.94f, 1f), beatFlash);
            GUI.DrawTexture(new Rect(bar.xMax + 10, bar.y - 4, 20, 20), white);
            GUI.color = Color.white;
            y += 22;

            double meanMs = taps.Mean * 1000.0;
            double spreadMs = taps.StdDev * 1000.0;
            string spreadColor = taps.Count < 4 ? "white" : spreadMs <= goodSpreadMs ? "#00F0FF" : "#FF2BD6";
            Line(ref y, $"Taps {taps.Count}/{taps.Capacity}   last {lastTapMs:+0;-0} ms");
            Line(ref y, $"Mean {meanMs:+0;-0} ms   Spread <color={spreadColor}>±{spreadMs:0} ms</color>");
            var map = beatClock.Map;
            Line(ref y, $"Song offset {beatClock.SongOffsetMs:+0;-0} ms   {(map != null ? map.name : "<color=#FF2BD6>no beat map</color>")}   platform {beatClock.PlatformLatencyMs:+0;-0}");
            Line(ref y, "<size=11>T tap on beat · C save to song · R clear taps · F1 hide</size>");
        }

        private void Line(ref float y, string text)
        {
            GUI.Label(new Rect(16, y, 400, 22), text, label);
            y += 22;
        }

        private void EnsureStyles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 14 };
            label.normal.textColor = Color.white;
            white = Texture2D.whiteTexture;
        }
    }
}
