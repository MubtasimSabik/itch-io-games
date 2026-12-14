using System;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Pure lookups on a list of beat timestamps (seconds, ascending), so a song's real beats can drive the clock
    /// instead of a fixed bpm grid. Positions are in beats: 0 at <c>beats[0]</c>, 1 at <c>beats[1]</c>, linear in
    /// between, and extrapolated with the nearest interval before the first and after the last beat.
    /// </summary>
    public static class BeatMapMath
    {
        public static double Position(double[] beats, double time)
        {
            int n = beats.Length;
            if (time <= beats[0]) return (time - beats[0]) / (beats[1] - beats[0]);
            if (time >= beats[n - 1]) return n - 1 + (time - beats[n - 1]) / (beats[n - 1] - beats[n - 2]);
            int i = FloorIndex(beats, time);
            return i + (time - beats[i]) / (beats[i + 1] - beats[i]);
        }

        /// <summary>Seconds of the beat that contains <paramref name="position"/>.</summary>
        public static double Interval(double[] beats, double position)
        {
            int n = beats.Length;
            int i = (int)Math.Floor(position);
            if (i < 0) i = 0;
            if (i > n - 2) i = n - 2;
            return beats[i + 1] - beats[i];
        }

        /// <summary>Time of a (fractional) beat position: the inverse of <see cref="Position"/>.</summary>
        public static double Time(double[] beats, double position)
        {
            int n = beats.Length;
            int i = (int)Math.Floor(position);
            if (i < 0) i = 0;
            if (i > n - 2) i = n - 2;
            return beats[i] + (position - i) * (beats[i + 1] - beats[i]);
        }

        /// <summary>Last index whose beat is at or before <paramref name="time"/> (binary search, no allocation).</summary>
        private static int FloorIndex(double[] beats, double time)
        {
            int lo = 0, hi = beats.Length - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (beats[mid] <= time) lo = mid;
                else hi = mid;
            }
            return lo;
        }
    }
}
