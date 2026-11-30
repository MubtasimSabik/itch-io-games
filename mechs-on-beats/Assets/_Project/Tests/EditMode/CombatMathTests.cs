using NeonRhythmBrawl.Combat;
using NUnit.Framework;
using UnityEngine;

namespace NeonRhythmBrawl.Tests
{
    public class CombatMathTests
    {
        [Test]
        public void FrameTime_ConvertsAt60fps()
        {
            Assert.AreEqual(0.1f, FrameTime.ToSeconds(6), 1e-6f);
            Assert.AreEqual(0.5f, FrameTime.Normalized(10, 20), 1e-6f);
            Assert.AreEqual(0f, FrameTime.Normalized(5, 0));
        }

        [Test]
        public void BeatBonus_ScalesLinearlyWithAccuracy()
        {
            Assert.AreEqual(1f, BeatBonus.Scale(1.5f, 0f), 1e-6f);
            Assert.AreEqual(1.25f, BeatBonus.Scale(1.5f, 0.5f), 1e-6f);
            Assert.AreEqual(1.5f, BeatBonus.Scale(1.5f, 1f), 1e-6f);
            Assert.AreEqual(1.5f, BeatBonus.Scale(1.5f, 3f), 1e-6f, "clamped");
        }

        private static readonly Vector2[] Candidates =
        {
            new Vector2(3f, 0f),    // 0: right, near
            new Vector2(5f, 0f),    // 1: right, far
            new Vector2(-2f, 0f),   // 2: left, nearest overall
            new Vector2(1.5f, 4f),  // 3: right, too high
        };

        [Test]
        public void Target_PicksNearestOnHeldSide()
        {
            Assert.AreEqual(0, TargetSelection.PickIndex(Vector2.zero, 1, Candidates, Candidates.Length, 6f, 1.5f));
            Assert.AreEqual(2, TargetSelection.PickIndex(Vector2.zero, -1, Candidates, Candidates.Length, 6f, 1.5f));
        }

        [Test]
        public void Target_IgnoresOutOfRangeAndOffPlatform()
        {
            Assert.AreEqual(-1, TargetSelection.PickIndex(Vector2.zero, 1, Candidates, Candidates.Length, 2f, 1.5f));
            Assert.AreEqual(3, TargetSelection.PickIndex(Vector2.zero, 1, Candidates, Candidates.Length, 6f, 5f));
        }

        [Test]
        public void Target_RespectsCount()
        {
            Assert.AreEqual(-1, TargetSelection.PickIndex(Vector2.zero, -1, Candidates, 2, 6f, 1.5f));
        }
    }
}
