using UnityEngine;

namespace Player
{
    public class PlayerAnimations : MonoBehaviour
    {
        public string currentState;
    
        private Animator _animator;
        private Rigidbody2D _rb;
        private PlayerJump _playerJump; 
        private PlayerLedgeGrab _ledgeGrab;
        
        public string playerIdle = "playerIdle";
        public string playerWalk = "playerWalk";
        public string playerClimb = "playerClimb";
        public string playerAscend = "player_ascend";
        public string playerFall = "player_fall";
        public string playerLand = "player_land";
        public string barrierPlacing = "barrier_placing";
        public string barrierPlanning = "barrier_planning";
        public string playerDeath = "player_death";
    
        private AudioSource _runAudio;
        private AudioSource _jumpLandAudio;
        
        public AudioClip jumpClip;
        public AudioClip landClip;
        public AudioClip runClip;
        
      
        private bool _isLanding;
        
        private bool _isRunSoundPlaying;
        private bool _isJumpSoundPlaying;
        private bool _isLandSoundPlaying;

        // Tracks the previous grounded state

    
        void Start()
        {
            _animator = GetComponentInChildren<Animator>();
            _rb = GetComponent<Rigidbody2D>();
            _playerJump = GetComponent<PlayerJump>();
            _ledgeGrab = GetComponent<PlayerLedgeGrab>();
            
            _runAudio = transform.Find("RunAudioSource").GetComponent<AudioSource>();
            _jumpLandAudio = transform.Find("JumpLandAudioSource").GetComponent<AudioSource>();
        }

        void Update()
        {
            
            var verticalVelocity = _rb.linearVelocity.y;
            var isGrounded = _playerJump.isGrounded;
            // Read once per frame: Play() only takes effect on the next Animator update.
            var state = _animator.GetCurrentAnimatorStateInfo(0);
            
            if (PlayerVariables.IsDead)
            {
                //Debug.Log("death animation playing");
                PlayAnimation(playerDeath);
                return;
            }


            // Climbing State
            if (PlayerVariables.IsGrabbing && !PlayerVariables.IsWalking)
            {
                if (!_isJumpSoundPlaying)
                {
                    _jumpLandAudio.clip = jumpClip;
                    _jumpLandAudio.loop = false;
                    _jumpLandAudio.Play();
                    _isJumpSoundPlaying = true;
                }
                PlayAnimation(playerClimb);
            }
        
            // Finish the climb once. The animator stays on the clip's last frame until another state
            // plays, so without the IsGrabbing check the snap would repeat every frame.
            if (PlayerVariables.IsGrabbing && state.IsName(playerClimb) &&
                state.normalizedTime >= 1)
            {
                _ledgeGrab.ChangePosition();
                _isJumpSoundPlaying = false;
                // Leave the climb state so the next ledge plays its climb animation again.
                PlayAnimation(playerIdle);
            }

        
            // Jump State
            if (PlayerVariables.IsJumping && !PlayerVariables.IsGrabbing)
            {
                _isLandSoundPlaying = false;
                if (!_isJumpSoundPlaying)
                {
                    _jumpLandAudio.clip = jumpClip;
                    _jumpLandAudio.loop = false;
                    _jumpLandAudio.Play();
                    _isJumpSoundPlaying = true;
                }
                
                switch (verticalVelocity)
                {
                    case > 0.1f:
                        PlayAnimation(playerAscend); // Ascending
                        break;
                    case < -0.1f:
                        PlayAnimation(playerFall); // Falling
                        break;
                }
            }
            
        
            if (_playerJump.isGrounded && state.IsName(playerFall) && !PlayerVariables.IsGrabbing)
            {
                if (!_isLandSoundPlaying)
                {
                    _jumpLandAudio.clip = landClip;
                    _jumpLandAudio.loop = false;
                    _jumpLandAudio.Play();
                    _isJumpSoundPlaying = false;
                }
                
                PlayAnimation(playerLand); // Trigger landing animation
                _isLanding = true; // Mark as landing state
            }
            
            // The landing animation plays when standing still, but never holds the player in place:
            // running or jumping cancels it straight away.
            if (_isLanding)
            {
                var landingFinished = state.IsName(playerLand) && state.normalizedTime >= 1.0f;
                if (landingFinished || PlayerVariables.IsWalking || PlayerVariables.IsJumping)
                {
                    _isLanding = false;
                    _isLandSoundPlaying = false;
                }
                else
                {
                    return;
                }
            }
        
            // Barrier Animations
            if (PlayerVariables.IsBarrierPlanning)
            {
                PlayAnimation(barrierPlanning);
                PlayerVariables.IsBarrierPlanning = false;
            }
            
            if (PlayerVariables.IsBarrierPlacing)
            {
                PlayAnimation(barrierPlacing);
                PlayerVariables.IsBarrierPlacing = false;
            }
            
            if ((state.IsName(barrierPlanning) ||
                 state.IsName(barrierPlacing)) &&
                state.normalizedTime >= 1.0f)
            {
                if (PlayerVariables.IsWalking && _playerJump.isGrounded)
                {
                    PlayAnimation(playerWalk);
                }
                else
                {
                    PlayAnimation(playerIdle);
                }
            }

            
            if (PlayerVariables.IsWalking && isGrounded)
            {
                PlayAnimation(playerWalk);
                if (!_isRunSoundPlaying)
                {
                    _runAudio.clip = runClip;
                    _runAudio.loop = true;
                    _runAudio.Play();
                    _isRunSoundPlaying = true;
                }
            }
            else
            {
                if (_isRunSoundPlaying)
                {
                    _runAudio.Stop();
                    _isRunSoundPlaying = false;
                }
            }

        
            // Idle State
            if (!PlayerVariables.IsWalking && !PlayerVariables.IsJumping &&
                !PlayerVariables.IsGrabbing && !PlayerVariables.IsBarrierPlacing && !PlayerVariables.IsBarrierPlanning)
            {
                PlayAnimation(playerIdle);
            }
            if (PlayerVariables.IsDead)
            {
                //Debug.Log("IsDead is set to true");
                
                
                if (_isRunSoundPlaying)
                {
                    _runAudio.Stop();
                    _isRunSoundPlaying = false;
                }
                
                _jumpLandAudio.Stop();
                _isJumpSoundPlaying = false;
                _isLandSoundPlaying = false;
                
                PlayAnimation(playerDeath);
            }
        }
    
        private void PlayAnimation(string newState)
        {
            if (currentState == newState) return;
            _animator.Play(newState);
            currentState = newState;
        }
    }
}

