using System;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Pure beat-grid math, separated from <see cref="BeatClock"/> so judgment rules are unit-testable
    /// without an AudioSource. All times in seconds; beat positions in beats (fractional).
    /// </summary>
    public static class BeatMath
    {
        public static double BeatDuration(double bpm) => 60.0 / bpm;

        public static double BeatPosition(double songTime, double bpm, double firstBeatOffset)
            => (songTime - firstBeatOffset) / BeatDuration(bpm);

        public static int BeatIndex(double beatPosition) => (int)Math.Floor(beatPosition);

        /// <summary>0 exactly on a beat, rising toward 1 just before the next.</summary>
        public static float Phase(double beatPosition) => (float)(beatPosition - Math.Floor(beatPosition));

        /// <summary>
        /// A full beat (not zero) when exactly on a beat, so a telegraph started on the beat waits for the
        /// following one instead of firing instantly.
        /// </summary>
        public static double TimeToNextBeat(double beatPosition, double bpm)
            => (1.0 - (beatPosition - Math.Floor(beatPosition))) * BeatDuration(bpm);

        /// <summary>Signed distance to the nearest beat: negative = early, positive = late.</summary>
        public static double OffsetFromNearestBeat(double beatPosition, double bpm)
        {
            double nearest = Math.Floor(beatPosition + 0.5);
            return (beatPosition - nearest) * BeatDuration(bpm);
        }

        /// <summary>
        /// 1 inside ±<paramref name="fullWindow"/>, falling linearly to 0 at ±<paramref name="edgeWindow"/>.
        /// Hits just outside the sweet spot still earn a partial bonus instead of a hard cliff.
        /// </summary>
        public static float Accuracy(double offset, double fullWindow, double edgeWindow)
        {
            double abs = Math.Abs(offset);
            if (abs <= fullWindow) return 1f;
            if (abs >= edgeWindow || edgeWindow <= fullWindow) return 0f;
            return (float)(1.0 - (abs - fullWindow) / (edgeWindow - fullWindow));
        }
    }
}
