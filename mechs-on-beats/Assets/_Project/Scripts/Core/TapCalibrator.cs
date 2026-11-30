using System;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Rolling statistics over the last N tap offsets (seconds from the nearest beat). Mean tells us the
    /// player's systematic latency; standard deviation tells us whether the clock is stable enough to judge.
    /// </summary>
    public class TapCalibrator
    {
        private readonly double[] samples;
        private int next;

        public int Count { get; private set; }
        public int Capacity => samples.Length;

        public TapCalibrator(int capacity = 16)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            samples = new double[capacity];
        }

        public void Add(double offsetSeconds)
        {
            samples[next] = offsetSeconds;
            next = (next + 1) % samples.Length;
            if (Count < samples.Length) Count++;
        }

        public void Clear()
        {
            Count = 0;
            next = 0;
        }

        public double Mean
        {
            get
            {
                if (Count == 0) return 0;
                double sum = 0;
                for (int i = 0; i < Count; i++) sum += samples[i];
                return sum / Count;
            }
        }

        /// <summary>Population standard deviation; 0 with fewer than two taps.</summary>
        public double StdDev
        {
            get
            {
                if (Count < 2) return 0;
                double mean = Mean;
                double sq = 0;
                for (int i = 0; i < Count; i++)
                {
                    double d = samples[i] - mean;
                    sq += d * d;
                }
                return Math.Sqrt(sq / Count);
            }
        }
    }
}
