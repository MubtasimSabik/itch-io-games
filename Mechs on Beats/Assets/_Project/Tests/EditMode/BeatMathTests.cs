using NeonRhythmBrawl.Core;
using NUnit.Framework;

namespace NeonRhythmBrawl.Tests
{
    public class BeatMathTests
    {
        private const double Bpm = 120.0; // 0.5 s per beat keeps the numbers readable
        private const double Eps = 1e-9;

        [Test]
        public void BeatDuration_At120_IsHalfSecond()
        {
            Assert.AreEqual(0.5, BeatMath.BeatDuration(Bpm), Eps);
            Assert.AreEqual(60.0 / 130.0, BeatMath.BeatDuration(130.0), Eps);
        }

        [Test]
        public void BeatPosition_RespectsFirstBeatOffset()
        {
            Assert.AreEqual(2.0, BeatMath.BeatPosition(1.0, Bpm, 0.0), Eps);
            Assert.AreEqual(0.0, BeatMath.BeatPosition(0.25, Bpm, 0.25), Eps);
            Assert.AreEqual(-0.5, BeatMath.BeatPosition(0.0, Bpm, 0.25), Eps);
        }

        [Test]
        public void BeatIndex_FloorsIncludingNegatives()
        {
            Assert.AreEqual(3, BeatMath.BeatIndex(3.99));
            Assert.AreEqual(4, BeatMath.BeatIndex(4.0));
            Assert.AreEqual(-1, BeatMath.BeatIndex(-0.2));
        }

        [Test]
        public void Phase_IsZeroOnBeat_AndRisesTowardOne()
        {
            Assert.AreEqual(0f, BeatMath.Phase(5.0), 1e-6f);
            Assert.AreEqual(0.25f, BeatMath.Phase(5.25), 1e-6f);
            Assert.AreEqual(0.75f, BeatMath.Phase(-0.25), 1e-6f);
        }

        [Test]
        public void TimeToNextBeat_IsFullBeatWhenExactlyOnBeat()
        {
            Assert.AreEqual(0.5, BeatMath.TimeToNextBeat(4.0, Bpm), Eps);
            Assert.AreEqual(0.125, BeatMath.TimeToNextBeat(4.75, Bpm), Eps);
        }

        [Test]
        public void OffsetFromNearestBeat_SignedEarlyAndLate()
        {
            Assert.AreEqual(0.05, BeatMath.OffsetFromNearestBeat(4.1, Bpm), Eps);   // 50 ms late
            Assert.AreEqual(-0.05, BeatMath.OffsetFromNearestBeat(3.9, Bpm), Eps);  // 50 ms early
            Assert.AreEqual(0.0, BeatMath.OffsetFromNearestBeat(7.0, Bpm), Eps);
        }

        [Test]
        public void OffsetFromNearestBeat_NeverExceedsHalfABeat()
        {
            for (double p = 0; p < 4; p += 0.07)
                Assert.LessOrEqual(System.Math.Abs(BeatMath.OffsetFromNearestBeat(p, Bpm)), 0.25 + Eps);
        }

        [TestCase(0.0, 1f)]
        [TestCase(0.08, 1f)]
        [TestCase(-0.08, 1f)]
        [TestCase(0.12, 0.5f)]
        [TestCase(-0.12, 0.5f)]
        [TestCase(0.16, 0f)]
        [TestCase(0.3, 0f)]
        public void Accuracy_FullInsideWindow_LinearToEdge(double offset, float expected)
        {
            Assert.AreEqual(expected, BeatMath.Accuracy(offset, 0.08, 0.16), 1e-5f);
        }

        [Test]
        public void Accuracy_DegenerateWindowIsHardCutoff()
        {
            Assert.AreEqual(1f, BeatMath.Accuracy(0.05, 0.08, 0.08));
            Assert.AreEqual(0f, BeatMath.Accuracy(0.09, 0.08, 0.08));
        }
    }
}
