using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// The beat-synced wind-up. Picks the first beat at least MinWindup away and schedules the strike for it,
    /// tracked in beat space on the audio clock, so hit-stop can't knock the strike off the beat. The punch
    /// clip's wind-up portion is time-stretched to fill exactly that gap, and a warning chevron pulses overhead.
    /// Players learn to dodge on the beat.
    /// </summary>
    public class EnemyTelegraphState : State<EnemyController>
    {
        private static readonly int WindupSpeedHash = Animator.StringToHash("WindupSpeed");

        private int targetBeat;
        private bool onBeatClock;
        private float strikeTime;
        // Leap moves: jump this long before the strike so the landing is the strike.
        private double leapBeat;
        private float leapTime;
        private bool leaped;

        // Must match the animator state name: TelegraphPunch, TelegraphKick… (read before Enter, so it comes
        // from the move already chosen in Approach).
        public override string Name => Owner.NextAttack != null ? Owner.NextAttack.TelegraphStateName : "Telegraph";

        public EnemyTelegraphState(EnemyController owner, StateMachine<EnemyController> machine) : base(owner, machine) { }

        public override void Enter()
        {
            Owner.FaceTarget();
            var t = Owner.Tuning;
            var clock = BeatClock.Instance;
            onBeatClock = clock != null && clock.IsPlaying;
            var leapMove = Owner.NextAttack;
            float airTime = leapMove != null ? leapMove.LeapAirTime : 0f;
            // A leap needs its air time plus a short crouch before the landing beat.
            float minWindup = Mathf.Max(t.MinWindup, airTime + 0.25f);
            leaped = false;

            float windup;
            if (onBeatClock)
            {
                double minBeats = minWindup / clock.BeatDuration;
                targetBeat = BeatWindup.TargetBeat(clock.BeatPosition, minBeats);
                windup = (float)((targetBeat - clock.BeatPosition) * clock.BeatDuration);
            }
            else
            {
                windup = Mathf.Max(t.FallbackWindup, minWindup);
            }
            strikeTime = Time.time + windup;
            if (airTime > 0f)
            {
                leapTime = strikeTime - airTime;
                if (onBeatClock) leapBeat = targetBeat - airTime / clock.BeatDuration;
            }

            // Play the move's wind-up (clip start → impact) stretched over the telegraph.
            var move = Owner.NextAttack;
            float windupClipSeconds = move.ImpactNormalized * move.ClipLength;
            if (Owner.Animation != null) Owner.Animation.SetFloat(WindupSpeedHash, windupClipSeconds / Mathf.Max(windup, 0.05f));
            if (Owner.Telegraph != null) Owner.Telegraph.Show();
        }

        public override void Tick(float dt)
        {
            var clock = BeatClock.Instance;
            var move = Owner.NextAttack;
            if (move != null && move.IsLeap && !leaped)
            {
                bool jump = onBeatClock && clock != null && clock.IsPlaying ? clock.BeatPosition >= leapBeat : Time.time >= leapTime;
                if (jump) Leap(move);
            }
            bool strike = onBeatClock && clock != null && clock.IsPlaying
                ? clock.BeatPosition >= targetBeat
                : Time.time >= strikeTime;
            if (strike) Machine.ChangeState(Owner.Attack);
        }

        /// <summary>Ballistic jump at the player's current spot, timed to come down after exactly the air time.</summary>
        private void Leap(EnemyAttackOption move)
        {
            leaped = true;
            float dx = Mathf.Clamp(Owner.TargetX - Owner.Body.position.x, -move.LeapMaxDistance, move.LeapMaxDistance);
            float t = move.LeapAirTime;
            Owner.Body.linearVelocity = new Vector3(dx / t, Owner.Tuning.Gravity * t * 0.5f, 0f);
            Owner.SetIgnorePlayerCollision(true);
        }

        public override void FixedTick(float dt)
        {
            if (!leaped) Owner.MoveHorizontal(0f, dt); // in the air the leap keeps its speed
            Owner.ApplyGravity(dt);
        }

        public override void Exit()
        {
            // Landing (or being knocked out of the leap) makes the player solid again.
            if (leaped) Owner.SetIgnorePlayerCollision(false);
            if (Owner.Telegraph != null) Owner.Telegraph.Hide();
        }
    }
}
