using NeonRhythmBrawl.Core;
using NUnit.Framework;

namespace NeonRhythmBrawl.Tests
{
    public class TapCalibratorTests
    {
        [Test]
        public void Empty_HasZeroStats()
        {
            var t = new TapCalibrator(4);
            Assert.AreEqual(0, t.Count);
            Assert.AreEqual(0.0, t.Mean);
            Assert.AreEqual(0.0, t.StdDev);
        }

        [Test]
        public void MeanAndStdDev_OverSamples()
        {
            var t = new TapCalibrator(8);
            foreach (var x in new[] { 0.02, 0.04, 0.02, 0.04 }) t.Add(x);

            Assert.AreEqual(0.03, t.Mean, 1e-9);
            Assert.AreEqual(0.01, t.StdDev, 1e-9);
        }

        [Test]
        public void RingBuffer_KeepsOnlyLatestSamples()
        {
            var t = new TapCalibrator(3);
            foreach (var x in new[] { 1.0, 1.0, 1.0, 0.0, 0.0, 0.0 }) t.Add(x);

            Assert.AreEqual(3, t.Count);
            Assert.AreEqual(0.0, t.Mean, 1e-9);
        }

        [Test]
        public void Clear_ResetsCount()
        {
            var t = new TapCalibrator(3);
            t.Add(0.5);
            t.Clear();
            Assert.AreEqual(0, t.Count);
            Assert.AreEqual(0.0, t.Mean);
        }
    }
}
