using NeonRhythmBrawl.Player;
using NUnit.Framework;

namespace NeonRhythmBrawl.Tests
{
    public class JumpPhysicsTests
    {
        [Test]
        public void LaunchVelocityAndGravity_ReachHeightAtApexTime()
        {
            const float h = 3.2f, t = 0.38f;
            float g = JumpPhysics.Gravity(h, t);
            float v = JumpPhysics.LaunchVelocity(h, t);

            Assert.AreEqual(0f, v - g * t, 1e-4f, "velocity is zero at the apex");
            Assert.AreEqual(h, v * t - 0.5f * g * t * t, 1e-4f, "apex height matches");
        }

        [Test]
        public void HigherJump_SameApexTime_NeedsMoreGravity()
        {
            Assert.Greater(JumpPhysics.Gravity(4f, 0.4f), JumpPhysics.Gravity(2f, 0.4f));
        }
    }
}
