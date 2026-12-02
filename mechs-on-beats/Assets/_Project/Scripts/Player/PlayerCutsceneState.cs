using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Player
{
    /// <summary>
    /// Cutscene control: no input at all; the player just plays the pose a cutscene asks for (Sit, SitTalk,
    /// StandUp, Talk, Idle…) and stands still. Entered/left through PlayerController.EnterCutscene/ExitCutscene.
    /// The state's name is the current pose, so the animation driver plays it on entry.
    /// </summary>
    public class PlayerCutsceneState : State<PlayerController>
    {
        private string pose = "Idle";
        private float walkTarget;
        private float walkSpeed;

        /// <summary>Walking to a spot (<see cref="WalkTo"/>).</summary>
        public bool Walking { get; private set; }

        public PlayerCutsceneState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        public override string Name => pose;

        /// <summary>Set before entering (the driver plays Name on entry).</summary>
        public void SetInitialPose(string state) => pose = state;

        /// <summary>Switch pose while already in the cutscene.</summary>
        public void Play(string state, float blend)
        {
            pose = state;
            if (Owner.Animation != null) Owner.Animation.Play(Animator.StringToHash(state), blend);
        }

        /// <summary>Walk to <paramref name="x"/> playing Walk, then go back to Idle. Calling again retargets.</summary>
        public void WalkTo(float x, float speed)
        {
            walkTarget = x;
            walkSpeed = speed;
            Owner.SetFacing(x > Owner.Body.position.x ? 1 : -1);
            if (!Walking) Play("Walk", 0.15f);
            Walking = true;
        }

        public override void Enter()
        {
            Walking = false;
            Owner.Hitbox.Deactivate();
            var v = Owner.Body.linearVelocity;
            v.x = 0f;
            Owner.Body.linearVelocity = v;
        }

        public override void FixedTick(float dt)
        {
            var v = Owner.Body.linearVelocity;
            v.x = 0f;
            if (Walking)
            {
                float dx = walkTarget - Owner.Body.position.x;
                if (Mathf.Abs(dx) <= 0.05f)
                {
                    Walking = false;
                    Play("Idle", 0.2f);
                }
                else v.x = Mathf.Sign(dx) * Mathf.Min(walkSpeed, Mathf.Abs(dx) / dt);
            }
            Owner.Body.linearVelocity = v;
            Owner.ApplyGravity(dt);
        }
    }
}
