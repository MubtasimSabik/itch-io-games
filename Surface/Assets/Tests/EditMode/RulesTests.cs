using NUnit.Framework;
using Player;
using Shooters;
using Switches;

namespace Surface.Tests
{
    public class PlateOccupancyTests
    {
        // The bug this replaced: one body stepping off released the plate while another still stood on it.
        [Test]
        public void StaysPressedUntilTheLastBodyLeaves()
        {
            var plate = new PlateOccupancy<string>();
            Assert.IsTrue(plate.Enter("player"), "first body presses the plate");
            Assert.IsFalse(plate.Enter("enemy"), "second body doesn't press it again");

            Assert.IsFalse(plate.Exit("player"), "the enemy is still on it");
            Assert.IsTrue(plate.IsOccupied);

            Assert.IsTrue(plate.Exit("enemy"), "last body leaving releases it");
            Assert.IsFalse(plate.IsOccupied);
        }

        // A body touching with two colliders (the player has two) must not release the plate when one of them lifts.
        [Test]
        public void CountsEveryColliderOfABody()
        {
            var plate = new PlateOccupancy<string>();
            plate.Enter("player");
            plate.Enter("player");

            Assert.IsFalse(plate.Exit("player"));
            Assert.IsTrue(plate.Exit("player"));
        }

        [Test]
        public void IgnoresBodiesThatNeverEntered()
        {
            var plate = new PlateOccupancy<string>();
            plate.Enter("player");
            Assert.IsFalse(plate.Exit("enemy"));
            Assert.IsTrue(plate.IsOccupied);
        }
    }

    public class LaserRulesTests
    {
        // The five lasers differ only in these two settings; the puzzles in every level rely on the results.
        const int Laser = 1, ReflectiveLaser = 2, NoBounce = 0;

        [Test]
        public void ReflectiveLaserMainBeamIsHarmlessButItsBouncesKill()
        {
            Assert.AreEqual(LaserOutcome.Nothing, LaserRules.Resolve(LaserTarget.Player, 0, ReflectiveLaser, false));
            Assert.AreEqual(LaserOutcome.KillPlayer, LaserRules.Resolve(LaserTarget.Player, 1, ReflectiveLaser, false));
            Assert.AreEqual(LaserOutcome.KillEnemy, LaserRules.Resolve(LaserTarget.Enemy, 2, ReflectiveLaser, false));
        }

        [Test]
        public void OnlyTheFinalBounceCompletesAPuzzle()
        {
            Assert.AreEqual(LaserOutcome.CompletePuzzle, LaserRules.Resolve(LaserTarget.Receiver, 1, Laser, true));
            Assert.AreEqual(LaserOutcome.ActivateReceiver, LaserRules.Resolve(LaserTarget.Receiver, 0, Laser, true));

            Assert.AreEqual(LaserOutcome.ActivateReceiver, LaserRules.Resolve(LaserTarget.Receiver, 1, ReflectiveLaser, false));
            Assert.AreEqual(LaserOutcome.CompletePuzzle, LaserRules.Resolve(LaserTarget.Receiver, 2, ReflectiveLaser, false));

            // A laser that can't bounce never completes a puzzle (and is never removed for it).
            Assert.AreEqual(LaserOutcome.ActivateReceiver, LaserRules.Resolve(LaserTarget.Receiver, 0, NoBounce, true));
        }

        [Test]
        public void ReflectBarriersBounceUntilTheLimitThenStopOrBreak()
        {
            Assert.AreEqual(LaserOutcome.Bounce, LaserRules.Resolve(LaserTarget.ReflectBarrier, 0, Laser, true));
            Assert.AreEqual(LaserOutcome.Nothing, LaserRules.Resolve(LaserTarget.ReflectBarrier, 1, Laser, true),
                "past the bounce limit the beam stops on the barrier without destroying it");
            Assert.AreEqual(LaserOutcome.BreakBarrier, LaserRules.Resolve(LaserTarget.ReflectBarrier, 0, NoBounce, true),
                "lasers that can't bounce burn through reflect barriers");
        }

        [Test]
        public void BasicAndBounceBarriersBreakOnAnySegment()
        {
            Assert.AreEqual(LaserOutcome.BreakBarrier, LaserRules.Resolve(LaserTarget.BreakableBarrier, 0, ReflectiveLaser, false));
            Assert.AreEqual(LaserOutcome.BreakBarrier, LaserRules.Resolve(LaserTarget.BreakableBarrier, 2, ReflectiveLaser, false));
        }
    }

    public class JumpRulesTests
    {
        const float Buffer = 0.12f, Coyote = 0.1f;

        // The bug this replaced: a jump pressed in mid-air waited forever and fired on the next landing.
        [Test]
        public void AnOldJumpPressIsForgotten()
        {
            Assert.IsTrue(JumpRules.ShouldJump(10f, 9.95f, 10f, Buffer, Coyote), "pressed just before landing");
            Assert.IsFalse(JumpRules.ShouldJump(10f, 8f, 10f, Buffer, Coyote), "pressed two seconds earlier");
        }

        [Test]
        public void JumpWorksJustAfterRunningOffALedge()
        {
            Assert.IsTrue(JumpRules.ShouldJump(10f, 10f, 9.95f, Buffer, Coyote));
            Assert.IsFalse(JumpRules.ShouldJump(10f, 10f, 9.5f, Buffer, Coyote));
        }

        [Test]
        public void NoJumpWithoutAPressOrEverTouchingGround()
        {
            Assert.IsFalse(JumpRules.ShouldJump(10f, float.NegativeInfinity, 10f, Buffer, Coyote));
            Assert.IsFalse(JumpRules.ShouldJump(10f, 10f, float.NegativeInfinity, Buffer, Coyote));
        }
    }
}
