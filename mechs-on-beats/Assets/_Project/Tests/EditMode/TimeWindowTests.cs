using NeonRhythmBrawl.Core;
using NUnit.Framework;

namespace NeonRhythmBrawl.Tests
{
    /// <summary>Covers the jump buffer and coyote time, which both run on TimeWindow.</summary>
    public class TimeWindowTests
    {
        private const float Buffer = 0.1f;

        [Test]
        public void NeverMarked_IsClosed()
        {
            Assert.IsFalse(new TimeWindow().IsOpen(0f, Buffer));
            Assert.IsFalse(new TimeWindow().IsOpen(1000f, Buffer));
        }

        [Test]
        public void JumpPressedJustBeforeLanding_StillFires()
        {
            var jump = new TimeWindow();
            jump.Mark(10.00f);
            Assert.IsTrue(jump.IsOpen(10.08f, Buffer));
        }

        [Test]
        public void JumpPressedTooEarly_Expires()
        {
            var jump = new TimeWindow();
            jump.Mark(10.00f);
            Assert.IsFalse(jump.IsOpen(10.15f, Buffer));
        }

        [Test]
        public void Consume_FiresOnce()
        {
            var jump = new TimeWindow();
            jump.Mark(5f);
            Assert.IsTrue(jump.Consume(5.02f, Buffer));
            Assert.IsFalse(jump.Consume(5.03f, Buffer));
        }

        [Test]
        public void Coyote_OpenShortlyAfterLeavingLedge_ThenCloses()
        {
            var coyote = new TimeWindow();
            coyote.Mark(3.00f); // last frame grounded
            Assert.IsTrue(coyote.IsOpen(3.09f, 0.1f));
            Assert.IsFalse(coyote.IsOpen(3.12f, 0.1f));
        }

        [Test]
        public void Coyote_ClearedOnJump_PreventsSecondJump()
        {
            var coyote = new TimeWindow();
            coyote.Mark(3.00f);
            coyote.Clear(); // what StartJump does
            Assert.IsFalse(coyote.IsOpen(3.01f, 0.1f));
        }
    }
}
