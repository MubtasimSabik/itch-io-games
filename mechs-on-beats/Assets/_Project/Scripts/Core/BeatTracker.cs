using System;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Finds the beats of a song from its samples (run offline by the editor's beat-map builder, never at runtime).
    /// 1. Onset envelope: log-magnitude spectral flux (how much new energy each ~6 ms frame brings), averaged per
    ///    log-spaced band so a kick (a few low bins) weighs as much as hi-hats (hundreds of high bins).
    /// 2. Tempo: autocorrelation of the envelope, weighted towards a bpm hint (or 120 bpm without one).
    /// 3. Beats: dynamic programming (Ellis 2007, the method behind librosa's beat_track): choose the chain of
    ///    beats that lands on strong onsets while keeping intervals close to the tempo, so off-grid intros and
    ///    slight tempo drift are followed instead of forced onto a fixed grid.
    /// 4. Smoothing: each beat is re-fitted on a line through its neighbours, removing frame-size jitter.
    /// Pure C# (no Unity types) so it's unit-testable on synthetic click tracks.
    /// </summary>
    public static class BeatTracker
    {
        public struct Result
        {
            /// <summary>Beat times in seconds from the start of the audio, ascending.</summary>
            public double[] Beats;
            /// <summary>Median tempo.</summary>
            public double Bpm;
            /// <summary>Index into <see cref="Beats"/> of the first bar's downbeat (heaviest low end).</summary>
            public int Downbeat;
            /// <summary>Standard deviation of the beat intervals, in milliseconds (0 = perfectly steady).</summary>
            public double IntervalSpreadMs;
        }

        private const int FftSize = 1024;
        private const int Hop = 128;
        private const float LowBandHz = 150f;
        /// <summary>
        /// Spectral flux with a centred Hann window peaks a little before the attack itself (the attack starts
        /// counting as it enters the window): -7.0 ms on steady clicks, -8.2 ms with a tempo change
        /// (BeatMapTests, 2026-12-02). Added back here.
        /// </summary>
        public const double DetectionLatency = 0.0075;

        public static Result Analyze(float[] mono, int sampleRate, double bpmHint = 0, int beatsPerBar = 4,
            double tightness = 100)
        {
            int factor = sampleRate >= 32000 ? 2 : 1;
            float[] x = factor == 1 ? mono : Decimate(mono, factor);
            int sr = sampleRate / factor;
            double frameRate = (double)sr / Hop;

            float[] env = OnsetEnvelope(x, sr, out float[] low);
            double period = EstimatePeriod(env, frameRate, bpmHint);
            int[] frames = TrackBeats(env, period, tightness);
            // The autocorrelation peak can sit a fraction of a frame off, and a strict tracker then runs at the
            // wrong speed and catches up in bursts. Refine the period from the beats it found and track again.
            for (int pass = 0; pass < 3 && frames.Length >= 8; pass++)
            {
                double refined = (frames[frames.Length - 1] - frames[0]) / (double)(frames.Length - 1);
                if (Math.Abs(refined - period) < 0.01 || Math.Abs(refined - period) > period * 0.1) break;
                period = refined;
                frames = TrackBeats(env, period, tightness);
            }

            var beats = new double[frames.Length];
            for (int i = 0; i < frames.Length; i++) beats[i] = frames[i] / frameRate + DetectionLatency;
            beats = SmoothBeats(beats, 4, 2.0 / frameRate);

            var result = new Result
            {
                Beats = beats,
                Downbeat = PickDownbeat(frames, low, beatsPerBar),
            };
            if (beats.Length > 1)
            {
                var intervals = new double[beats.Length - 1];
                double mean = 0;
                for (int i = 0; i < intervals.Length; i++) { intervals[i] = beats[i + 1] - beats[i]; mean += intervals[i]; }
                mean /= intervals.Length;
                double var = 0;
                for (int i = 0; i < intervals.Length; i++) var += (intervals[i] - mean) * (intervals[i] - mean);
                result.IntervalSpreadMs = Math.Sqrt(var / intervals.Length) * 1000.0;
                Array.Sort(intervals);
                result.Bpm = 60.0 / intervals[intervals.Length / 2];
            }
            return result;
        }

        // ---------- 1. Onset envelope ----------

        public static float[] OnsetEnvelope(float[] x, int sampleRate, out float[] lowBand)
        {
            int frames = x.Length / Hop + 1;
            var env = new float[frames];
            lowBand = new float[frames];
            var window = new double[FftSize];
            for (int i = 0; i < FftSize; i++) window[i] = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * i / FftSize);

            int bins = FftSize / 2;
            int lowBin = Math.Max(1, (int)(LowBandHz * FftSize / sampleRate));
            var re = new double[FftSize];
            var im = new double[FftSize];
            var prev = new double[bins + 1];
            var cur = new double[bins + 1];

            // Log-spaced bands (30 Hz .. Nyquist), mel-style: each band's flux is averaged over its bins.
            const int bandCount = 36;
            var bandOf = new int[bins + 1];
            var bandSize = new int[bandCount];
            double lo = Math.Log(30.0), hi = Math.Log(sampleRate * 0.5);
            for (int b = 1; b <= bins; b++)
            {
                double hz = (double)b * sampleRate / FftSize;
                int band = (int)((Math.Log(Math.Max(30.0, hz)) - lo) / (hi - lo) * bandCount);
                bandOf[b] = Math.Min(bandCount - 1, Math.Max(0, band));
                bandSize[bandOf[b]]++;
            }
            var bandWeight = new double[bandCount];
            for (int k = 0; k < bandCount; k++) bandWeight[k] = bandSize[k] > 0 ? 1.0 / bandSize[k] : 0;

            for (int f = 0; f < frames; f++)
            {
                // Frame f is centred on sample f * Hop.
                int start = f * Hop - FftSize / 2;
                for (int k = 0; k < FftSize; k++)
                {
                    int idx = start + k;
                    re[k] = idx >= 0 && idx < x.Length ? x[idx] * window[k] : 0.0;
                    im[k] = 0.0;
                }
                Fft(re, im);

                double flux = 0, lowFlux = 0;
                for (int b = 1; b <= bins; b++)
                {
                    double mag = Math.Sqrt(re[b] * re[b] + im[b] * im[b]);
                    cur[b] = Math.Log(1.0 + 10.0 * mag);
                    double d = cur[b] - prev[b];
                    if (f > 0 && d > 0)
                    {
                        flux += d * bandWeight[bandOf[b]];
                        if (b <= lowBin) lowFlux += d;
                    }
                }
                env[f] = (float)flux;
                lowBand[f] = (float)lowFlux;
                var swap = prev; prev = cur; cur = swap;
            }

            // High-pass (remove the slow loudness trend), rectify, normalise.
            int half = Math.Max(1, (int)(sampleRate / (double)Hop * 0.5));
            var trend = MovingAverage(env, half);
            double sum = 0, sq = 0;
            for (int i = 0; i < frames; i++)
            {
                float v = env[i] - trend[i];
                env[i] = v > 0 ? v : 0;
                sum += env[i];
                sq += env[i] * env[i];
            }
            double mean = sum / frames;
            double std = Math.Sqrt(Math.Max(1e-12, sq / frames - mean * mean));
            for (int i = 0; i < frames; i++) env[i] = (float)(env[i] / std);
            return env;
        }

        // ---------- 2. Tempo ----------

        /// <summary>Beat period in envelope frames (fractional).</summary>
        public static double EstimatePeriod(float[] env, double frameRate, double bpmHint)
        {
            const double minBpm = 60, maxBpm = 220;
            int minLag = (int)Math.Floor(frameRate * 60.0 / maxBpm);
            int maxLag = (int)Math.Ceiling(frameRate * 60.0 / minBpm);
            double centre = bpmHint > 0 ? bpmHint : 120.0;
            double sigma = bpmHint > 0 ? 0.08 : 1.0; // octaves

            var weighted = new double[maxLag + 2];
            int best = minLag;
            for (int lag = minLag; lag <= maxLag && lag < env.Length; lag++)
            {
                double ac = 0;
                for (int t = lag; t < env.Length; t++) ac += env[t] * env[t - lag];
                ac /= env.Length - lag;
                double bpm = 60.0 * frameRate / lag;
                double octaves = Math.Log(bpm / centre, 2.0) / sigma;
                weighted[lag] = ac * Math.Exp(-0.5 * octaves * octaves);
                if (weighted[lag] > weighted[best]) best = lag;
            }

            // Parabolic refinement between neighbouring lags.
            double y0 = weighted[Math.Max(minLag, best - 1)], y1 = weighted[best], y2 = weighted[best + 1];
            double denom = y0 - 2 * y1 + y2;
            double shift = Math.Abs(denom) > 1e-12 ? 0.5 * (y0 - y2) / denom : 0;
            return best + Math.Max(-0.5, Math.Min(0.5, shift));
        }

        // ---------- 3. Beats ----------

        public static int[] TrackBeats(float[] env, double period, double tightness)
        {
            int n = env.Length;
            // Local score: the envelope smoothed by a narrow gaussian (beats can sit a frame or two off a peak).
            int radius = (int)Math.Round(period);
            var kernel = new double[2 * radius + 1];
            for (int k = -radius; k <= radius; k++)
            {
                double z = k * 32.0 / period;
                kernel[k + radius] = Math.Exp(-0.5 * z * z);
            }
            var local = new double[n];
            for (int i = 0; i < n; i++)
            {
                double s = 0;
                for (int k = -radius; k <= radius; k++)
                {
                    int j = i + k;
                    if (j >= 0 && j < n) s += env[j] * kernel[k + radius];
                }
                local[i] = s;
            }

            var score = new double[n];
            var back = new int[n];
            int minStep = Math.Max(1, (int)Math.Round(period / 2));
            int maxStep = (int)Math.Round(period * 2);
            for (int i = 0; i < n; i++)
            {
                double best = double.NegativeInfinity;
                int from = -1;
                for (int j = i - maxStep; j <= i - minStep; j++)
                {
                    if (j < 0) continue;
                    double ratio = Math.Log((i - j) / period);
                    double c = score[j] - tightness * ratio * ratio;
                    if (c > best) { best = c; from = j; }
                }
                if (from < 0 || best < 0) { score[i] = local[i]; back[i] = -1; }
                else { score[i] = local[i] + best; back[i] = from; }
            }

            // The chain ends at the best-scoring frame within the last two periods.
            int last = Math.Max(0, n - maxStep);
            for (int i = last; i < n; i++) if (score[i] > score[last]) last = i;

            int count = 0;
            for (int i = last; i >= 0; i = back[i]) count++;
            var beats = new int[count];
            for (int i = last, k = count - 1; i >= 0; i = back[i], k--) beats[k] = i;
            return beats;
        }

        /// <summary>
        /// Re-fits each beat on a least-squares line through its ±<paramref name="radius"/> neighbours, which removes
        /// frame-size jitter. A fit that would move a beat by more than <paramref name="maxShift"/> seconds is a real
        /// tempo change (the line cuts its corner), so that beat keeps its detected time.
        /// </summary>
        public static double[] SmoothBeats(double[] beats, int radius, double maxShift)
        {
            int n = beats.Length;
            if (n < 3) return (double[])beats.Clone();
            var result = new double[n];
            for (int i = 0; i < n; i++)
            {
                int a = Math.Max(0, i - radius), b = Math.Min(n - 1, i + radius);
                double sx = 0, sy = 0, sxx = 0, sxy = 0;
                int m = b - a + 1;
                for (int j = a; j <= b; j++) { sx += j; sy += beats[j]; sxx += (double)j * j; sxy += j * beats[j]; }
                double denom = m * sxx - sx * sx;
                if (Math.Abs(denom) < 1e-12) { result[i] = beats[i]; continue; }
                double slope = (m * sxy - sx * sy) / denom;
                double intercept = (sy - slope * sx) / m;
                double fit = intercept + slope * i;
                result[i] = Math.Abs(fit - beats[i]) <= maxShift ? fit : beats[i];
            }
            return result;
        }

        /// <summary>The beat phase (0..beatsPerBar-1) whose beats carry the most low-end attack (kick on the one).</summary>
        public static int PickDownbeat(int[] beatFrames, float[] lowBand, int beatsPerBar)
        {
            if (beatsPerBar <= 1 || beatFrames.Length < beatsPerBar) return 0;
            var sums = new double[beatsPerBar];
            var counts = new int[beatsPerBar];
            for (int i = 0; i < beatFrames.Length; i++)
            {
                float peak = 0;
                for (int d = -2; d <= 2; d++)
                {
                    int f = beatFrames[i] + d;
                    if (f >= 0 && f < lowBand.Length && lowBand[f] > peak) peak = lowBand[f];
                }
                sums[i % beatsPerBar] += peak;
                counts[i % beatsPerBar]++;
            }
            int best = 0;
            for (int p = 1; p < beatsPerBar; p++)
                if (sums[p] / counts[p] > sums[best] / counts[best]) best = p;
            return best;
        }

        // ---------- Helpers ----------

        private static float[] Decimate(float[] x, int factor)
        {
            var y = new float[x.Length / factor];
            for (int i = 0; i < y.Length; i++)
            {
                float s = 0;
                for (int k = 0; k < factor; k++) s += x[i * factor + k];
                y[i] = s / factor;
            }
            return y;
        }

        private static float[] MovingAverage(float[] x, int half)
        {
            int n = x.Length;
            var prefix = new double[n + 1];
            for (int i = 0; i < n; i++) prefix[i + 1] = prefix[i] + x[i];
            var y = new float[n];
            for (int i = 0; i < n; i++)
            {
                int a = Math.Max(0, i - half), b = Math.Min(n, i + half + 1);
                y[i] = (float)((prefix[b] - prefix[a]) / (b - a));
            }
            return y;
        }

        /// <summary>In-place iterative radix-2 FFT (length must be a power of two).</summary>
        private static void Fft(double[] re, double[] im)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    double t = re[i]; re[i] = re[j]; re[j] = t;
                    t = im[i]; im[i] = im[j]; im[j] = t;
                }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double angle = -2.0 * Math.PI / len;
                double wr = Math.Cos(angle), wi = Math.Sin(angle);
                for (int i = 0; i < n; i += len)
                {
                    double cr = 1, ci = 0;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int a = i + k, b = a + len / 2;
                        double br = re[b] * cr - im[b] * ci;
                        double bi = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - br; im[b] = im[a] - bi;
                        re[a] += br; im[a] += bi;
                        double ncr = cr * wr - ci * wi;
                        ci = cr * wi + ci * wr;
                        cr = ncr;
                    }
                }
            }
        }
    }
}
