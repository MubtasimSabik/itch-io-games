using System;
using UnityEngine;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// The music clock. Runs on audio time and ignores Time.timeScale, so hit-stop can't desync the beat.
    /// Desktop reads AudioSettings.dspTime; WebGL reads AudioSource.timeSamples because the browser
    /// reports dsp time unreliably. Both raw sources advance in audio-buffer-sized steps, so the
    /// clock follows them with a smoothed estimate driven by unscaled frame time.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class BeatClock : MonoBehaviour
    {
        public static BeatClock Instance { get; private set; }

        private const string CalibrationKey = "NRB.BeatCalibrationMs";

        [Header("Song")]
        [SerializeField] private float bpm = 130f;
        [Tooltip("Seconds from the start of the clip to the first downbeat.")]
        [SerializeField] private float firstBeatOffset = 0f;
        [SerializeField] private int beatsPerBar = 4;

        [Header("Judgment")]
        [Tooltip("Hits within ±this many seconds of a beat get the full on-beat bonus.")]
        [SerializeField] private float fullWindow = 0.08f;
        [Tooltip("Bonus fades linearly to zero at ±this many seconds.")]
        [SerializeField] private float edgeWindow = 0.16f;

        [Header("Clock source")]
        [Tooltip("Use AudioSource.timeSamples instead of dspTime. Forced on in WebGL builds; toggle in the editor to test that path.")]
        [SerializeField] private bool useSampleClock;
        [Tooltip("How strongly the smoothed clock is pulled toward the raw audio clock each frame.")]
        [SerializeField, Range(0.01f, 1f)] private float smoothing = 0.1f;
        [Tooltip("If the smoothed clock drifts further than this from audio, snap instead of easing.")]
        [SerializeField] private float snapThreshold = 0.1f;

        [Header("Calibration")]
        [Tooltip("Starting calibration on the web when the player hasn't calibrated: browsers play audio later than " +
                 "the sample clock reports (measured +61 ms mean in Chrome, 2026-12-02). Desktop starts at 0.")]
#pragma warning disable CS0414 // only read in web builds
        [SerializeField] private float webDefaultCalibrationMs = 60f;
#pragma warning restore CS0414

        public event Action<int> OnBeat;
        public event Action<int> OnBar;

        public bool IsPlaying { get; private set; }
        public float Bpm => bpm;
        public int BeatsPerBar => beatsPerBar;
        public float BeatDuration => (float)BeatMath.BeatDuration(bpm);
        public float FullWindow => fullWindow;
        public float EdgeWindow => edgeWindow;

        /// <summary>Position inside the clip, seconds, calibration applied.</summary>
        public double SongTime { get; private set; }
        /// <summary>Beats since the song started, continuing across loops.</summary>
        public double BeatPosition { get; private set; }
        public int CurrentBeat { get; private set; } = -1;
        public int CurrentBar => CurrentBeat < 0 ? -1 : CurrentBeat / beatsPerBar;
        public float BeatPhase => IsPlaying ? BeatMath.Phase(BeatPosition) : 0f;
        public float TimeToNextBeat => (float)BeatMath.TimeToNextBeat(BeatPosition, bpm);

        public float CalibrationMs
        {
            get => calibrationMs;
            set
            {
                calibrationMs = value;
                PlayerPrefs.SetFloat(CalibrationKey, value);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Calibration before the player has tapped one in: web builds start late-shifted.</summary>
        public float DefaultCalibrationMs
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return webDefaultCalibrationMs;
#else
                return 0f;
#endif
            }
        }

        public void ResetCalibration()
        {
            PlayerPrefs.DeleteKey(CalibrationKey);
            PlayerPrefs.Save();
            calibrationMs = DefaultCalibrationMs;
        }

        private AudioSource source;
        private float calibrationMs;
        private double clipLength;
        private double beatsPerLoop;

        private double dspStart;
        private double smoothedElapsed;
        private int sampleLoops;
        private int lastTimeSamples;
        private bool paused;
        private double pausedAtDsp;

        public float OffsetFromNearestBeat() => (float)BeatMath.OffsetFromNearestBeat(BeatPosition, bpm);
        public bool IsOnBeat() => IsOnBeat(fullWindow);
        public bool IsOnBeat(float window) => IsPlaying && Mathf.Abs(OffsetFromNearestBeat()) <= window;
        public float BeatAccuracy() => BeatAccuracy(edgeWindow);
        public float BeatAccuracy(float window) =>
            IsPlaying ? BeatMath.Accuracy(OffsetFromNearestBeat(), fullWindow, window) : 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[BeatClock] Second instance destroyed.", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;

            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            useSampleClock = true;
#endif
            // Players never calibrate: release builds use the fixed platform offset. Taps saved through the F1
            // tool only apply in the editor and development builds (for measuring that offset).
            calibrationMs = Debug.isDebugBuild ? PlayerPrefs.GetFloat(CalibrationKey, DefaultCalibrationMs) : DefaultCalibrationMs;
            if (source.clip != null)
            {
                // Preload so PlayScheduled starts on time instead of waiting on decompression.
                source.clip.LoadAudioData();
                RefreshClipInfo();
            }
        }

        /// <summary>
        /// Reads the clip length. On the web the browser decodes audio asynchronously, so in Awake the clip can
        /// still report 0 samples; a 0 length made the loop maths divide by zero and the whole clock NaN.
        /// Retried every frame until the length is known.
        /// </summary>
        private void RefreshClipInfo()
        {
            var clip = source.clip;
            if (clip == null || clip.samples <= 0 || clip.frequency <= 0) return;
            clipLength = clip.samples / (double)clip.frequency;
            // The loop must restart on a beat, so round to whole beats per loop to stop
            // tiny length errors from drifting the grid every lap.
            beatsPerLoop = Math.Round(clipLength / BeatMath.BeatDuration(bpm));
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Starts the song. Must be called from a user gesture on WebGL (see SongStarter).</summary>
        public void StartSong()
        {
            if (IsPlaying || source.clip == null) return;

            const double scheduleLead = 0.1;
            if (useSampleClock)
            {
                source.Play();
                smoothedElapsed = 0;
            }
            else
            {
                dspStart = AudioSettings.dspTime + scheduleLead;
                source.PlayScheduled(dspStart);
                smoothedElapsed = -scheduleLead;
            }

            sampleLoops = 0;
            lastTimeSamples = 0;
            CurrentBeat = -1;
            IsPlaying = true;
        }

        private void Update()
        {
            if (!IsPlaying || paused) return;
            if (clipLength <= 0) RefreshClipInfo();

            double raw = useSampleClock ? RawElapsedFromSamples() : AudioSettings.dspTime - dspStart;

            smoothedElapsed += Time.unscaledDeltaTime;
            double error = raw - smoothedElapsed;
            if (Math.Abs(error) > snapThreshold) smoothedElapsed = raw;
            else smoothedElapsed += error * smoothing;

            double elapsed = smoothedElapsed - calibrationMs * 0.001;
            UpdateBeatPosition(elapsed);
            FireBeatEvents();
        }

        /// <summary>
        /// Pause menu: stops the song and freezes the clock with it. On resume the dsp start is pushed back by the
        /// paused time (the sample clock simply continues from where the song stopped), so beats stay on the music.
        /// </summary>
        public void SetPaused(bool value)
        {
            if (paused == value || !IsPlaying) { paused = value && IsPlaying; return; }
            paused = value;
            if (paused)
            {
                pausedAtDsp = AudioSettings.dspTime;
                source.Pause();
            }
            else
            {
                if (!useSampleClock) dspStart += AudioSettings.dspTime - pausedAtDsp;
                source.UnPause();
            }
        }

        private double RawElapsedFromSamples()
        {
            int samples = source.timeSamples;
            // Loop wrap: position jumped backwards by more than half the clip.
            if (clipLength > 0 && samples < lastTimeSamples - source.clip.samples / 2) sampleLoops++;
            lastTimeSamples = samples;
            int frequency = source.clip.frequency;
            return frequency > 0 ? sampleLoops * clipLength + samples / (double)frequency : 0;
        }

        private void UpdateBeatPosition(double elapsed)
        {
            if (elapsed < 0 || clipLength <= 0)
            {
                SongTime = elapsed;
                BeatPosition = BeatMath.BeatPosition(elapsed, bpm, firstBeatOffset);
                return;
            }

            int loop = (int)Math.Floor(elapsed / clipLength);
            double local = elapsed - loop * clipLength;
            SongTime = local;
            BeatPosition = loop * beatsPerLoop + BeatMath.BeatPosition(local, bpm, firstBeatOffset);
        }

        private void FireBeatEvents()
        {
            int beat = BeatMath.BeatIndex(BeatPosition);
            // Raise every crossed beat so listeners never miss one on a long frame.
            while (CurrentBeat < beat)
            {
                CurrentBeat++;
                if (CurrentBeat < 0) continue;
                OnBeat?.Invoke(CurrentBeat);
                if (CurrentBeat % beatsPerBar == 0) OnBar?.Invoke(CurrentBeat / beatsPerBar);
            }
        }
    }
}
