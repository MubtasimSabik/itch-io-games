using NeonRhythmBrawl.Player;
using NUnit.Framework;

namespace NeonRhythmBrawl.Tests
{
    public class DoubleTapRunTests
    {
        private const float T = 0.2f;   // press threshold
        private const float W = 0.25f;  // double-tap window

        [Test]
        public void SingleHold_Walks()
        {
            var r = new DoubleTapRun();
            r.Update(1f, T, W, 0f);
            r.Update(1f, T, W, 1f);
            Assert.IsFalse(r.Running);
        }

        [Test]
        public void QuickDoubleTap_Runs_WhileHeld()
        {
            var r = new DoubleTapRun();
            r.Update(1f, T, W, 0.00f);
            r.Update(0f, T, W, 0.08f);
            r.Update(1f, T, W, 0.15f);
            Assert.IsTrue(r.Running);
            r.Update(1f, T, W, 2.00f);
            Assert.IsTrue(r.Running, "keeps running while held");
        }

        [Test]
        public void SlowDoubleTap_Walks()
        {
            var r = new DoubleTapRun();
            r.Update(1f, T, W, 0.0f);
            r.Update(0f, T, W, 0.1f);
            r.Update(1f, T, W, 0.4f);
            Assert.IsFalse(r.Running);
        }

        [Test]
        public void Release_StopsRunning()
        {
            var r = new DoubleTapRun();
            r.Update(-1f, T, W, 0.0f);
            r.Update(0f, T, W, 0.05f);
            r.Update(-1f, T, W, 0.1f);
            Assert.IsTrue(r.Running);
            r.Update(0f, T, W, 0.5f);
            Assert.IsFalse(r.Running);
        }

        [Test]
        public void OppositeDirectionTaps_DoNotRun_AndReversalStops()
        {
            var r = new DoubleTapRun();
            r.Update(1f, T, W, 0.0f);
            r.Update(0f, T, W, 0.05f);
            r.Update(-1f, T, W, 0.1f);
            Assert.IsFalse(r.Running, "left after right is not a double-tap");

            r.Update(0f, T, W, 0.15f);
            r.Update(-1f, T, W, 0.2f);
            Assert.IsTrue(r.Running);
            r.Update(1f, T, W, 0.6f); // reverse straight through
            Assert.IsFalse(r.Running);
        }
    }
}
