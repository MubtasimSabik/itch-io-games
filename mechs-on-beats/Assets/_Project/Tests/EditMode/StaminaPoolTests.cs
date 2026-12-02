using NeonRhythmBrawl.Player;
using NUnit.Framework;

namespace NeonRhythmBrawl.Tests
{
    public class StaminaPoolTests
    {
        [Test]
        public void StartsFull()
        {
            var pool = new StaminaPool(70f);
            Assert.AreEqual(70f, pool.Current);
            Assert.AreEqual(1f, pool.Normalized);
        }

        [Test]
        public void Spend_TakesTheCost()
        {
            var pool = new StaminaPool(70f);
            Assert.IsTrue(pool.TrySpend(15f));
            Assert.AreEqual(55f, pool.Current);
        }

        [Test]
        public void Spend_NotEnough_FailsAndSpendsNothing()
        {
            var pool = new StaminaPool(70f);
            for (int i = 0; i < 4; i++) pool.TrySpend(15f); // 10 left
            Assert.IsFalse(pool.Has(15f));
            Assert.IsFalse(pool.TrySpend(15f));
            Assert.AreEqual(10f, pool.Current);
            Assert.IsTrue(pool.TrySpend(10f)); // a kick still fits
            Assert.AreEqual(0f, pool.Current);
        }

        [Test]
        public void Regenerate_StopsAtMax()
        {
            var pool = new StaminaPool(70f);
            pool.TrySpend(5f);
            pool.Regenerate(3f);
            Assert.AreEqual(68f, pool.Current);
            pool.Regenerate(100f);
            Assert.AreEqual(70f, pool.Current);
        }

        [Test]
        public void Changed_FiresOnSpendAndRegen()
        {
            var pool = new StaminaPool(70f);
            int changes = 0;
            pool.Changed += () => changes++;
            pool.TrySpend(10f);
            pool.Regenerate(1f);
            pool.Regenerate(100f); // fills to max: one change
            pool.Regenerate(1f);   // already full: none
            Assert.AreEqual(3, changes);
        }

        [Test]
        public void SetMax_KeepsTheFraction()
        {
            var pool = new StaminaPool(70f);
            pool.TrySpend(35f); // half
            pool.SetMax(100f);
            Assert.AreEqual(50f, pool.Current, 0.001f);
        }
    }
}
