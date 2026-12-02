using UnityEngine;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// One song's beats, shipped with the build so every platform plays the same timing.
    /// <see cref="beats"/> come from audio analysis (<c>NRB/Audio/Analyze Music Beats</c>, see BeatTracker);
    /// <see cref="offsetMs"/> is the developer's per-song fine-tune, written by the F1 tap tool (T taps, C applies
    /// and saves into this asset). Re-analysing keeps the offset, the bpm hint and the downbeat shift.
    /// </summary>
    [CreateAssetMenu(menuName = "NRB/Beat Map", fileName = "BeatMap")]
    public class BeatMap : ScriptableObject
    {
        [SerializeField] private AudioClip clip;

        [Header("Developer tuning (kept when re-analysed)")]
        [Tooltip("Shifts every beat later (+) or earlier (-) in milliseconds. Set it by tapping in the editor (F1: T on " +
                 "the beat, C saves the average here).")]
        [SerializeField] private float offsetMs;
        [Tooltip("Rough tempo to look for (stops half/double-speed mistakes). 0 = let the analysis decide.")]
        [SerializeField] private float bpmHint;
        [Tooltip("Moves the bar's first beat by this many beats if the analysis picked the wrong one.")]
        [SerializeField] private int downbeatShift;
        [Tooltip("How strongly the analysis keeps an even tempo (beat-tracking tightness). High suits steady " +
                 "electronic tracks; lower it for songs that really speed up or slow down.")]
        [SerializeField] private float steadiness = 400f;
        [SerializeField] private int beatsPerBar = 4;
        [Tooltip("A calm track with nothing to fight to (Stage 4's opening on the tense villain music, developer " +
                 "2026-12-02): the HUD beat ring fades out while it plays.")]
        [SerializeField] private bool hideBeatHud;

        [Header("Analysis (generated)")]
        [SerializeField] private double[] beats = new double[0];
        [SerializeField] private int detectedDownbeat;
        [SerializeField] private float detectedBpm;
        [Tooltip("How steady the tempo is: standard deviation of the beat intervals in ms.")]
        [SerializeField] private float intervalSpreadMs;

        public AudioClip Clip => clip;
        public bool IsValid => beats != null && beats.Length >= 2;
        public double[] Beats => beats;
        public int BeatsPerBar => beatsPerBar;
        public bool HideBeatHud => hideBeatHud;
        public float BpmHint => bpmHint;
        public float Steadiness => steadiness;
        public float DetectedBpm => detectedBpm;

        public float OffsetMs
        {
            get => offsetMs;
            set => offsetMs = value;
        }

        /// <summary>Index of the beat that counts as beat 0 of bar 0.</summary>
        public int Downbeat => detectedDownbeat + downbeatShift;

        /// <summary>
        /// Beat position at <paramref name="time"/> seconds into the clip (offset applied), with beat 0 on the first
        /// downbeat. Fractional; negative before it.
        /// </summary>
        public double BeatPosition(double time) =>
            BeatMapMath.Position(beats, time - offsetMs * 0.001) - Downbeat;

        /// <summary>Length in seconds of the beat at <paramref name="beatPosition"/> (same numbering as BeatPosition).</summary>
        public double BeatInterval(double beatPosition) => BeatMapMath.Interval(beats, beatPosition + Downbeat);

        public void SetAnalysis(AudioClip source, double[] beatTimes, int downbeat, float bpm, float spreadMs)
        {
            clip = source;
            beats = beatTimes;
            detectedDownbeat = downbeat;
            detectedBpm = bpm;
            intervalSpreadMs = spreadMs;
        }
    }
}
