using System;
using NeonRhythmBrawl.Core;
using NUnit.Framework;

namespace NeonRhythmBrawl.Tests
{
    public class BeatMapTests
    {
        private const double Eps = 1e-9;
        // Uneven on purpose: 0.5 s, then 0.4 s, then 0.6 s beats.
        private static readonly double[] Beats = { 1.0, 1.5, 1.9, 2.5 };

        [Test]
        public void Position_IsExactOnBeats_AndLinearBetween()
        {
            Assert.AreEqual(0.0, BeatMapMath.Position(Beats, 1.0), Eps);
            Assert.AreEqual(2.0, BeatMapMath.Position(Beats, 1.9), Eps);
            Assert.AreEqual(1.5, BeatMapMath.Position(Beats, 1.7), Eps);
            Assert.AreEqual(2.5, BeatMapMath.Position(Beats, 2.2), Eps);
        }

        [Test]
        public void Position_ExtrapolatesWithTheNearestInterval()
        {
            Assert.AreEqual(-1.0, BeatMapMath.Position(Beats, 0.5), Eps);  // first interval 0.5 s
            Assert.AreEqual(4.0, BeatMapMath.Position(Beats, 3.1), Eps);   // last interval 0.6 s
        }

        [Test]
        public void Interval_IsTheLengthOfTheContainingBeat()
        {
            Assert.AreEqual(0.4, BeatMapMath.Interval(Beats, 1.3), Eps);
            Assert.AreEqual(0.5, BeatMapMath.Interval(Beats, -3.0), Eps);
            Assert.AreEqual(0.6, BeatMapMath.Interval(Beats, 7.0), Eps);
        }

        [Test]
        public void Time_InvertsPosition()
        {
            foreach (double t in new[] { 1.2, 1.55, 2.0, 2.45 })
                Assert.AreEqual(t, BeatMapMath.Time(Beats, BeatMapMath.Position(Beats, t)), Eps);
        }

        // ---------- Tracker on synthetic audio ----------

        private const int Rate = 44100;

        /// <summary>A kick-like click (decaying 60 Hz + noise burst) on every beat, over quiet noise.</summary>
        private static float[] ClickTrack(double[] beatTimes, double seconds, int seed = 1)
        {
            var rng = new Random(seed);
            var x = new float[(int)(seconds * Rate)];
            for (int i = 0; i < x.Length; i++) x[i] = (float)((rng.NextDouble() - 0.5) * 0.02);
            foreach (double bt in beatTimes)
            {
                int start = (int)Math.Round(bt * Rate);
                for (int i = 0; i < (int)(0.08 * Rate); i++)
                {
                    int idx = start + i;
                    if (idx >= x.Length) break;
                    double t = (double)i / Rate;
                    double env = Math.Exp(-t * 40);
                    x[idx] += (float)(env * (0.6 * Math.Sin(2 * Math.PI * 60 * t) + 0.3 * (rng.NextDouble() - 0.5)));
                }
            }
            return x;
        }

        private static double[] Grid(double first, double bpm, double until)
        {
            int n = (int)((until - first) / (60.0 / bpm)) + 1;
            var b = new double[n];
            for (int i = 0; i < n; i++) b[i] = first + i * 60.0 / bpm;
            return b;
        }

        /// <summary>Mean signed error of each detected beat to the nearest true beat (inner beats only).</summary>
        private static void Compare(double[] truth, double[] found, out double meanMs, out double maxAbsMs)
        {
            double sum = 0; maxAbsMs = 0; int count = 0;
            for (int i = 2; i < found.Length - 2; i++)
            {
                double best = double.MaxValue;
                foreach (double t in truth) if (Math.Abs(found[i] - t) < Math.Abs(best)) best = found[i] - t;
                sum += best; count++;
                maxAbsMs = Math.Max(maxAbsMs, Math.Abs(best) * 1000);
            }
            meanMs = sum / count * 1000;
        }

        [Test]
        public void Tracker_Finds156BpmGrid_WithinAFewMs()
        {
            var truth = Grid(0.37, 156, 30);
            var result = BeatTracker.Analyze(ClickTrack(truth, 30), Rate);
            Compare(truth, result.Beats, out double mean, out double max);
            TestContext.WriteLine($"bpm {result.Bpm:0.00}, beats {result.Beats.Length}/{truth.Length}, mean {mean:+0.0;-0.0} ms, max {max:0.0} ms");

            Assert.AreEqual(156, result.Bpm, 1.0);
            Assert.That(result.Beats.Length, Is.InRange(truth.Length - 2, truth.Length + 1));
            Assert.Less(Math.Abs(mean), 8.0, "systematic offset");
            Assert.Less(max, 15.0, "worst beat");
        }

        [Test]
        public void Tracker_UsesTheHintToAvoidHalfSpeed()
        {
            var truth = Grid(0.1, 140, 25);
            var result = BeatTracker.Analyze(ClickTrack(truth, 25, 7), Rate, bpmHint: 140);
            Assert.AreEqual(140, result.Bpm, 1.0);
        }

        [Test]
        public void Tracker_FollowsATempoChange()
        {
            // 20 s at 128 bpm, then 20 s at 136 bpm: a fixed grid would drift off; the map must not.
            var a = Grid(0.25, 128, 20);
            var b = Grid(a[a.Length - 1] + 60.0 / 136, 136, 40);
            var truth = new double[a.Length + b.Length];
            a.CopyTo(truth, 0);
            b.CopyTo(truth, a.Length);

            var result = BeatTracker.Analyze(ClickTrack(truth, 40, 3), Rate, bpmHint: 132);
            Compare(truth, result.Beats, out double mean, out double max);
            TestContext.WriteLine($"mean {mean:+0.0;-0.0} ms, max {max:0.0} ms");
            // Smoothing rounds the corner a little at the change; everywhere else it sits on the clicks.
            Assert.Less(max, 30.0);
            Assert.Less(Math.Abs(mean), 8.0);
        }

        [Test]
        public void Tracker_PicksTheAccentedBeatAsDownbeat()
        {
            var truth = Grid(0.5, 120, 20);
            var x = ClickTrack(truth, 20);
            // Louder low end on every 4th beat starting at beat 2.
            for (int k = 2; k < truth.Length; k += 4)
            {
                int start = (int)(truth[k] * Rate);
                for (int i = 0; i < (int)(0.08 * Rate) && start + i < x.Length; i++)
                    x[start + i] += (float)(Math.Exp(-i / (double)Rate * 30) * Math.Sin(2 * Math.PI * 50 * i / Rate));
            }
            var result = BeatTracker.Analyze(x, Rate, bpmHint: 120);
            double firstDownbeat = result.Beats[result.Downbeat];
            Assert.AreEqual(0, (int)Math.Round((firstDownbeat - truth[2]) / 0.5) % 4);
        }
    }
}
