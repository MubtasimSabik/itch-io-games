using UnityEngine;

namespace Enemy
{
    /// <summary>
    /// The escort in Level 3: it paces back and forth (walk, short pause) and the player has to keep it
    /// alive until it reaches a switch. It only moves while inside a terminal's area; leaving every
    /// terminal area stops it, and entering one again sets it walking.
    /// It uses the melee enemy's animations: Chase as its walk and Alert as its pause.
    /// </summary>
    public class EscortEnemyBehavior : EnemyController
    {
        private enum State { Pause, Walk }

        private State _state;
        private int _terminalAreasInside;

        private AudioSource _alertAudio;
        private AudioSource _walkAudio;

        protected override bool StartsFacingRight => true;

        protected override void Start()
        {
            base.Start();
            _alertAudio = FindAudio("EnemyAlert_Audio");
            _walkAudio = FindAudio("EnemyWalk_Audio");
            Enter(State.Walk);
        }

        protected override void Tick()
        {
            StateTimer -= Time.deltaTime;
            switch (_state)
            {
                case State.Pause:
                    StopMoving();
                    if (StateTimer <= 0f) Enter(State.Walk);
                    break;
                case State.Walk:
                    Patrol(slowWalkSpeed);
                    if (StateTimer <= 0f) Enter(State.Pause);
                    break;
            }
        }

        private void Enter(State state)
        {
            _state = state;
            switch (state)
            {
                case State.Pause:
                    StateTimer = idleDuration;
                    StopLoop(_walkAudio);
                    PlayAnimation(AlertAnim);
                    if (_alertAudio != null && alertClip != null) _alertAudio.PlayOneShot(alertClip);
                    break;
                case State.Walk:
                    StateTimer = slowWalkDuration;
                    PlayAnimation(ChaseAnim);
                    StartLoop(_walkAudio, walkClip);
                    break;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Terminal")) return;
            _terminalAreasInside++;
            SetAggro(true);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Terminal")) return;
            _terminalAreasInside = Mathf.Max(0, _terminalAreasInside - 1);
            if (_terminalAreasInside == 0) SetAggro(false);
        }

        protected override void OnCollisionEnter2D(Collision2D collision)
        {
            base.OnCollisionEnter2D(collision);
            if (collision.collider.CompareTag("Barrier_Basic")) Flip();
        }

        protected override void StopLoops() => StopLoop(_walkAudio);

        protected override void OnResume() => Enter(State.Walk);
    }
}
