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

            float windup;
            if (onBeatClock)
            {
                double minBeats = t.MinWindup / clock.BeatDuration;
                targetBeat = BeatWindup.TargetBeat(clock.BeatPosition, minBeats);
                windup = (float)((targetBeat - clock.BeatPosition) * clock.BeatDuration);
            }
            else
            {
                windup = t.FallbackWindup;
            }
            strikeTime = Time.time + windup;

            // Play the move's wind-up (clip start → impact) stretched over the telegraph.
            var move = Owner.NextAttack;
            float windupClipSeconds = move.ImpactNormalized * move.ClipLength;
            if (Owner.Animation != null) Owner.Animation.SetFloat(WindupSpeedHash, windupClipSeconds / Mathf.Max(windup, 0.05f));
            if (Owner.Telegraph != null) Owner.Telegraph.Show();
        }

        public override void Tick(float dt)
        {
            var clock = BeatClock.Instance;
            bool strike = onBeatClock && clock != null && clock.IsPlaying
                ? clock.BeatPosition >= targetBeat
                : Time.time >= strikeTime;
            if (strike) Machine.ChangeState(Owner.Attack);
        }

        public override void FixedTick(float dt)
        {
            Owner.MoveHorizontal(0f, dt);
            Owner.ApplyGravity(dt);
        }

        public override void Exit()
        {
            if (Owner.Telegraph != null) Owner.Telegraph.Hide();
        }
    }
}
