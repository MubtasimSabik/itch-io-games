using System;
using UnityEngine;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// The music clock. Runs on audio time and ignores Time.timeScale, so hit-stop can't desync the beat.
    /// Desktop reads AudioSettings.dspTime; WebGL reads AudioSource.time (seconds) because the browser
    /// reports dsp time unreliably. Not timeSamples: the browser decodes audio at its own rate (often 48 kHz), so
    /// timeSamples can count at a different rate than the clip's serialized frequency and the clock would run fast
    /// (Unity's Web audio docs recommend AudioSource.time; web audit 2026-12-03). Both raw sources advance in steps,
    /// so the clock follows them with a smoothed estimate driven by unscaled frame time.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class BeatClock : MonoBehaviour
    {
        public static BeatClock Instance { get; private set; }

        [Header("Song")]
        [Tooltip("The song's analysed beats (NRB/Audio/Analyze Music Beats). When set, the clock follows the song's " +
                 "real beats and its per-song offset; bpm / first beat offset below are only the fallback grid.")]
        [SerializeField] private BeatMap beatMap;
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
        [Tooltip("Use AudioSource.time instead of dspTime. Forced on in WebGL builds; toggle in the editor to test that path.")]
        [SerializeField] private bool useSampleClock;
        [Tooltip("How strongly the smoothed clock is pulled toward the raw audio clock each frame.")]
        [SerializeField, Range(0.01f, 1f)] private float smoothing = 0.1f;
        [Tooltip("If the smoothed clock drifts further than this from audio, snap instead of easing.")]
        [SerializeField] private float snapThreshold = 0.1f;

        /// <summary>
        /// Browsers play audio later than the audio clock reports, so web builds shift every beat by this much (one
        /// value for every song and scene; desktop uses 0; per-song timing lives in each BeatMap's offset). Measured in
        /// a development web build with the F1 tap tool: +61 ms on 2026-12-02 (old sample clock), then 2026-12-03 with
        /// the time-based clock and decoded music the taps averaged -17 ms across four songs, so 60 - 17 = 43.
        /// </summary>
        public const float WebLatencyMs = 43f;

        public event Action<int> OnBeat;
        public event Action<int> OnBar;

        public bool IsPlaying { get; private set; }
        /// <summary>Current tempo: the local beat length of the beat map, or the fixed grid's bpm.</summary>
        public float Bpm => (float)CurrentBpm;
        public int BeatsPerBar => beatsPerBar;
        public float BeatDuration => (float)(60.0 / CurrentBpm);
        public BeatMap Map => UsesMap ? beatMap : null;
        public float FullWindow => fullWindow;
        public float EdgeWindow => edgeWindow;

        /// <summary>Position inside the clip, seconds, calibration applied.</summary>
        public double SongTime { get; private set; }
        /// <summary>Beats since the song started, continuing across loops.</summary>
        public double BeatPosition { get; private set; }
        public int CurrentBeat { get; private set; } = -1;
        public int CurrentBar => CurrentBeat < 0 ? -1 : CurrentBeat / beatsPerBar;
        public float BeatPhase => IsPlaying ? BeatMath.Phase(BeatPosition) : 0f;
        public float TimeToNextBeat => (float)BeatMath.TimeToNextBeat(BeatPosition, CurrentBpm);

        /// <summary>
        /// The song's own timing correction in ms (+ = beats later). Reads/writes the BeatMap's offset (the F1 tap
        /// tool saves it into the asset in the editor); without a map it moves the fallback grid's first beat.
        /// </summary>
        public float SongOffsetMs
        {
            get => UsesMap ? beatMap.OffsetMs : firstBeatOffset * 1000f;
            set
            {
                if (UsesMap) beatMap.OffsetMs = value;
                else firstBeatOffset = value * 0.001f;
            }
        }

        /// <summary>Fixed audio-output latency of this platform: web builds hear the beat late.</summary>
        public float PlatformLatencyMs
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return WebLatencyMs;
#else
                return 0f;
#endif
            }
        }

        private AudioSource source;
        private float platformLatencyMs;
        private double currentBeatDuration = 0.5;
        private bool UsesMap => beatMap != null && beatMap.IsValid;
        private double CurrentBpm => UsesMap ? 60.0 / currentBeatDuration : bpm;
        private double clipLength;
        private double beatsPerLoop;

        private double dspStart;
        private double smoothedElapsed;
        private int sampleLoops;
        private double lastSourceTime;

        // Safety net (web, 2026-12-03: a dev build's clock sat at song time 0 because the browser reported no
        // position): if AudioSource.time stops advancing while the song should be playing, time the song ourselves
        // from real time since it started (pauses excluded), carrying on from where the audio clock left off.
        private const double StallSeconds = 1.0;
        private double startRealtime;
        private double pausedRealtime;
        private double pauseStartedRealtime;
        private double lastProgressRealtime;
        private double lastRawSourceTime;
        private bool usingRealtime;
        private double realtimeOffset;

        /// <summary>The song is being timed from real time because the audio position stopped updating.</summary>
        public bool UsingRealtimeFallback => usingRealtime;

        private static double Now => Time.realtimeSinceStartupAsDouble;
        private bool paused;
        private double pausedAtDsp;

        public float OffsetFromNearestBeat() => (float)BeatMath.OffsetFromNearestBeat(BeatPosition, CurrentBpm);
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
            // Players never calibrate: every build uses the fixed platform latency plus each song's BeatMap offset,
            // which ships with the game (developer decision 2026-12-02: per-machine PlayerPrefs calibration removed).
            platformLatencyMs = PlatformLatencyMs;
            if (beatMap != null && beatMap.Clip != null && beatMap.Clip != source.clip)
                Debug.LogWarning($"[BeatClock] BeatMap '{beatMap.name}' was made for '{beatMap.Clip.name}', not " +
                                 $"'{(source.clip != null ? source.clip.name : "none")}'.", this);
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
            if (clip == null) return;
            // clip.length is in seconds whatever rate the browser decoded at; samples/frequency can disagree on the web.
            if (clip.length > 0f) clipLength = clip.length;
            else if (clip.samples > 0 && clip.frequency > 0) clipLength = clip.samples / (double)clip.frequency;
            else return;
            // The loop must restart on a beat, so round to whole beats per loop to stop
            // tiny length errors from drifting the grid every lap.
            if (UsesMap) currentBeatDuration = beatMap.BeatInterval(0);
            beatsPerLoop = UsesMap
                ? Math.Round(beatMap.BeatPosition(clipLength) - beatMap.BeatPosition(0))
                : Math.Round(clipLength / BeatMath.BeatDuration(bpm));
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
            lastSourceTime = 0;
            startRealtime = Now;
            pausedRealtime = 0;
            lastProgressRealtime = Now;
            lastRawSourceTime = 0;
            usingRealtime = false;
            realtimeOffset = 0;
            CurrentBeat = -1;
            IsPlaying = true;
        }

        private void Update()
        {
            if (!IsPlaying || paused) return;
            if (clipLength <= 0) RefreshClipInfo();

            double raw = useSampleClock ? RawElapsedWeb() : AudioSettings.dspTime - dspStart;

            // Web: the browser may still be decoding / starting the song; don't let the clock run ahead of audio
            // that isn't playing yet (it would race off and then snap back, firing a burst of wrong beats).
            if (useSampleClock && !usingRealtime && raw <= 0.0001) smoothedElapsed = raw;
            else smoothedElapsed += Time.unscaledDeltaTime;
            double error = raw - smoothedElapsed;
            if (Math.Abs(error) > snapThreshold) smoothedElapsed = raw;
            else smoothedElapsed += error * smoothing;

            double elapsed = smoothedElapsed - platformLatencyMs * 0.001;
            UpdateBeatPosition(elapsed);
            FireBeatEvents();
        }

        /// <summary>
        /// Switches to another song (e.g. the villains' theme in the tutorial): stops the current one and starts
        /// <paramref name="map"/>'s clip on its beats. A null map just stops the music.
        /// </summary>
        public void PlaySong(BeatMap map)
        {
            StopSong();
            if (map == null || map.Clip == null) return;
            beatMap = map;
            source.clip = map.Clip;
            source.clip.LoadAudioData();
            clipLength = 0;
            RefreshClipInfo();
            StartSong();
        }

        /// <summary>Stops the music; the beat stops with it (IsPlaying false).</summary>
        public void StopSong()
        {
            if (source != null) source.Stop();
            IsPlaying = false;
            paused = false;
            CurrentBeat = -1;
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
                pauseStartedRealtime = Now;
                source.Pause();
            }
            else
            {
                if (!useSampleClock) dspStart += AudioSettings.dspTime - pausedAtDsp;
                double pausedFor = Now - pauseStartedRealtime;
                pausedRealtime += pausedFor;
                lastProgressRealtime += pausedFor; // a pause isn't a stall
                source.UnPause();
            }
        }

        /// <summary>
        /// The web clock: the song's own position (AudioSource.time), or real time since the song started if that
        /// position stops moving for StallSeconds while the song should be playing.
        /// </summary>
        private double RawElapsedWeb()
        {
            // Still decoding (the browser decodes the song after the scene loads): nothing is playing yet, so neither
            // the clock nor the stall timer may run; real time starts counting once the audio is ready.
            if (!usingRealtime && lastRawSourceTime <= 0 && source.clip != null
                && source.clip.loadState != AudioDataLoadState.Loaded)
            {
                startRealtime = Now;
                pausedRealtime = 0;
                lastProgressRealtime = Now;
                return 0;
            }
            double real = Now - startRealtime - pausedRealtime;
            if (usingRealtime) return real + realtimeOffset;
            double fromSource = RawElapsedFromSourceTime();
            if (fromSource > lastRawSourceTime + 0.0001)
            {
                lastRawSourceTime = fromSource;
                lastProgressRealtime = Now;
            }
            else if (Now - lastProgressRealtime > StallSeconds)
            {
                usingRealtime = true;
                // Carry on from the last position the audio reported (0 if it never reported one).
                realtimeOffset = fromSource > 0.0001 ? fromSource - real : 0;
                Debug.LogWarning($"[BeatClock] Audio position stopped at {fromSource:0.000}s; timing the song from real time.", this);
                return real + realtimeOffset;
            }
            return fromSource;
        }

        private double RawElapsedFromSourceTime()
        {
            double time = source.time;
            // Loop wrap: position jumped backwards by more than half the clip.
            if (clipLength > 0 && time < lastSourceTime - clipLength * 0.5) sampleLoops++;
            lastSourceTime = time;
            return sampleLoops * clipLength + time;
        }

        private void UpdateBeatPosition(double elapsed)
        {
            int loop = 0;
            double local = elapsed;
            if (elapsed >= 0 && clipLength > 0)
            {
                loop = (int)Math.Floor(elapsed / clipLength);
                local = elapsed - loop * clipLength;
            }
            SongTime = local;

            if (UsesMap)
            {
                double inSong = beatMap.BeatPosition(local);
                currentBeatDuration = beatMap.BeatInterval(inSong);
                BeatPosition = loop * beatsPerLoop + inSong;
            }
            else
            {
                BeatPosition = loop * beatsPerLoop + BeatMath.BeatPosition(local, bpm, firstBeatOffset);
            }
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
