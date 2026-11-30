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
            Assert.AreEqual(HitResult.Hit, GuardRules.Resolve(GuardMode.None, 1, 1f, 0f, Window));
        }

        [Test]
        public void TimedParryFromFront_Parries()
        {
            Assert.AreEqual(HitResult.Parried, GuardRules.Resolve(GuardMode.Parry, 1, 1f, 0.1f, Window));
            Assert.AreEqual(HitResult.Parried, GuardRules.Resolve(GuardMode.Parry, -1, -1f, 0.0f, Window));
        }

        [Test]
        public void MistimedParry_TakesTheHit()
        {
            Assert.AreEqual(HitResult.Hit, GuardRules.Resolve(GuardMode.Parry, 1, 1f, 0.3f, Window));
        }

        [Test]
        public void BlockFromFront_AlwaysBlocks()
        {
            Assert.AreEqual(HitResult.Blocked, GuardRules.Resolve(GuardMode.Block, 1, 1f, 0.0f, Window));
            Assert.AreEqual(HitResult.Blocked, GuardRules.Resolve(GuardMode.Block, 1, 1f, 5f, Window));
        }

        [Test]
        public void GuardDoesNothingFromBehind()
        {
            Assert.AreEqual(HitResult.Hit, GuardRules.Resolve(GuardMode.Parry, 1, -1f, 0.05f, Window));
            Assert.AreEqual(HitResult.Hit, GuardRules.Resolve(GuardMode.Block, -1, 2f, 0.5f, Window));
        }
    }
}
