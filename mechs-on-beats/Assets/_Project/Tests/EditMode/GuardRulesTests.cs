using NeonRhythmBrawl.Combat;
using NUnit.Framework;

namespace NeonRhythmBrawl.Tests
{
    public class GuardRulesTests
    {
        private const float Window = 0.15f;

        [Test]
        public void NotGuarding_IsHit()
        {
            Assert.AreEqual(HitResult.Hit, GuardRules.Resolve(false, 1, 1f, 0f, Window));
        }

        [Test]
        public void EarlyGuardFromFront_Parries()
        {
            Assert.AreEqual(HitResult.Parried, GuardRules.Resolve(true, 1, 1f, 0.1f, Window));
            Assert.AreEqual(HitResult.Parried, GuardRules.Resolve(true, -1, -1f, 0.0f, Window));
        }

        [Test]
        public void LateGuardFromFront_Blocks()
        {
            Assert.AreEqual(HitResult.Blocked, GuardRules.Resolve(true, 1, 1f, 0.5f, Window));
        }

        [Test]
        public void GuardDoesNothingFromBehind()
        {
            Assert.AreEqual(HitResult.Hit, GuardRules.Resolve(true, 1, -1f, 0.05f, Window));
            Assert.AreEqual(HitResult.Hit, GuardRules.Resolve(true, -1, 2f, 0.5f, Window));
        }
    }
}
