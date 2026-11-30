using NeonRhythmBrawl.Combat;
using NUnit.Framework;

namespace NeonRhythmBrawl.Tests
{
    public class ComboBonusTests
    {
        [Test]
        public void FinisherAfterTwoLandedHits_GetsBonus()
        {
            Assert.IsTrue(ComboBonus.IsFullComboFinisher(2, 3, 2));
        }

        [Test]
        public void FinisherAfterAWhiff_NoBonus()
        {
            Assert.IsFalse(ComboBonus.IsFullComboFinisher(2, 3, 1));
        }

        [Test]
        public void EarlierSteps_NeverGetTheBonus()
        {
            Assert.IsFalse(ComboBonus.IsFullComboFinisher(0, 3, 0));
            Assert.IsFalse(ComboBonus.IsFullComboFinisher(1, 3, 1));
        }

        [Test]
        public void SingleStepAttacks_NeverGetTheBonus()
        {
            Assert.IsFalse(ComboBonus.IsFullComboFinisher(0, 1, 0));
        }
    }
}
