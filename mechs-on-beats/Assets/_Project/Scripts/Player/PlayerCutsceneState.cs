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
        private string arriveState = "Idle";
        private string currentMove;

        /// <summary>Walking to a spot (<see cref="WalkTo"/>).</summary>
        public bool Walking { get; private set; }
        /// <summary>In a scripted jump (<see cref="Leap"/>): physics carries him, Jump then Fall plays.</summary>
        public bool Leaping { get; private set; }
        private bool falling;

        /// <summary>A scripted jump with <paramref name="velocity"/> (e.g. hopping off a ledge).</summary>
        public void Leap(Vector2 velocity)
        {
            Walking = false;
            Leaping = true;
            falling = false;
            Owner.SetFacing(velocity.x >= 0f ? 1 : -1);
            Owner.Body.linearVelocity = new Vector3(velocity.x, velocity.y, 0f);
            Play("Jump", 0.05f);
        }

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
        public void WalkTo(float x, float speed) => MoveTo(x, speed, "Walk", true, "Idle");

        /// <summary>
        /// Move to <paramref name="x"/> playing <paramref name="moveState"/>; <paramref name="faceTarget"/> turns
        /// towards it first (false = keep facing, e.g. sliding backwards). Plays <paramref name="endState"/> on arrival.
        /// </summary>
        public void MoveTo(float x, float speed, string moveState, bool faceTarget, string endState)
        {
            walkTarget = x;
            walkSpeed = speed;
            arriveState = endState;
            if (faceTarget) Owner.SetFacing(x > Owner.Body.position.x ? 1 : -1);
            if (!Walking || moveState != currentMove) Play(moveState, 0.12f);
            currentMove = moveState;
            Walking = true;
        }

        public override void Enter()
        {
            Walking = false;
            Leaping = false;
            Owner.Hitbox.Deactivate();
            var v = Owner.Body.linearVelocity;
            v.x = 0f;
            Owner.Body.linearVelocity = v;
        }

        public override void FixedTick(float dt)
        {
            if (Leaping)
            {
                // Keep the jump's sideways speed; gravity does the rest.
                Owner.ApplyGravity(dt);
                if (!falling && Owner.Body.linearVelocity.y < 0f)
                {
                    falling = true;
                    Play("Fall", 0.15f);
                }
                return;
            }
            var v = Owner.Body.linearVelocity;
            v.x = 0f;
            if (Walking)
            {
                float dx = walkTarget - Owner.Body.position.x;
                if (Mathf.Abs(dx) <= 0.05f)
                {
                    Walking = false;
                    Play(arriveState, 0.2f);
                }
                else v.x = Mathf.Sign(dx) * Mathf.Min(walkSpeed, Mathf.Abs(dx) / dt);
            }
            Owner.Body.linearVelocity = v;
            Owner.ApplyGravity(dt);
        }
    }
}
