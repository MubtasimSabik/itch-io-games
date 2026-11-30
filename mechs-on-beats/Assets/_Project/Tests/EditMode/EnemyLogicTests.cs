using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Enemies;
using NUnit.Framework;

namespace NeonRhythmBrawl.Tests
{
    public class EnemyLogicTests
    {
        [Test]
        public void Tokens_CapAtCapacity()
        {
            var pool = new AttackTokenPool(2);
            Assert.IsTrue(pool.TryAcquire(1));
            Assert.IsTrue(pool.TryAcquire(2));
            Assert.IsFalse(pool.TryAcquire(3));
            Assert.AreEqual(2, pool.Count);
        }

        [Test]
        public void Tokens_ReacquireByHolderIsFree()
        {
            var pool = new AttackTokenPool(1);
            Assert.IsTrue(pool.TryAcquire(7));
            Assert.IsTrue(pool.TryAcquire(7), "holder asking again keeps its token");
            Assert.AreEqual(1, pool.Count);
        }

        [Test]
        public void Tokens_ReleaseFreesASlot()
        {
            var pool = new AttackTokenPool(1);
            pool.TryAcquire(1);
            Assert.IsFalse(pool.TryAcquire(2));
            pool.Release(1);
            Assert.IsTrue(pool.TryAcquire(2));
            Assert.IsFalse(pool.Holds(1));
        }

        [Test]
        public void Tokens_ReleasingNonHolderIsHarmless()
        {
            var pool = new AttackTokenPool(1);
            pool.TryAcquire(1);
            pool.Release(99);
            Assert.AreEqual(1, pool.Count);
        }

        private static EnemyAttackOption Move(float weight) =>
            new EnemyAttackOption("M", "M", null, weight, 1f, 0.5f, 1f);

        [Test]
        public void WeightedPick_SplitsRollByWeight()
        {
            var moves = new[] { Move(0.6f), Move(0.4f) }; // grunt: punch 60 / kick 40
            Assert.AreEqual(0, WeightedPick.Index(moves, 0.0f));
            Assert.AreEqual(0, WeightedPick.Index(moves, 0.59f));
            Assert.AreEqual(1, WeightedPick.Index(moves, 0.61f));
            Assert.AreEqual(1, WeightedPick.Index(moves, 0.999f));
        }

        [Test]
        public void WeightedPick_SkipsZeroWeightAndHandlesAllZero()
        {
            Assert.AreEqual(1, WeightedPick.Index(new[] { Move(0f), Move(1f) }, 0.0f));
            Assert.AreEqual(-1, WeightedPick.Index(new[] { Move(0f), Move(0f) }, 0.5f));
        }

        [TestCase(4.0, 0.5, 5)]   // on a beat: next beat is a full beat away
        [TestCase(4.2, 0.5, 5)]   // 0.8 beats of warning: enough
        [TestCase(4.6, 0.5, 6)]   // only 0.4 left: skip to the one after
        [TestCase(4.6, 1.5, 7)]   // long minimum windup
        public void Windup_PicksFirstBeatWithEnoughWarning(double position, double minBeats, int expected)
        {
            Assert.AreEqual(expected, BeatWindup.TargetBeat(position, minBeats));
        }
    }
}
