using UnityEngine;

namespace Player
{
    public class PlayerAnimations : MonoBehaviour
    {
        public string currentState;
    
        private Animator _animator;
        private Rigidbody2D _rb;
        private PlayerJump _playerJump; 
        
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
        private AudioSource _barriersAudio;
        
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
            
            _runAudio = transform.Find("RunAudioSource").GetComponent<AudioSource>();
            _jumpLandAudio = transform.Find("JumpLandAudioSource").GetComponent<AudioSource>();
        }

        void Update()
        {
            
            KeepDirection();
            var verticalVelocity = _rb.linearVelocity.y;
            var isGrounded = _playerJump.isGrounded;
            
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
        
            if (_animator.GetCurrentAnimatorStateInfo(0).IsName(playerClimb) &&
                _animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1)
            {
                GetComponent<PlayerLedgeGrab>().ChangePosition();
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
            
        
            if (_playerJump.isGrounded && _animator.GetCurrentAnimatorStateInfo(0).IsName(playerFall) && !PlayerVariables.IsGrabbing)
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
            
            if (_isLanding)
            {
                PlayerVariables.CanMove = false;
                if (_animator.GetCurrentAnimatorStateInfo(0).IsName(playerLand) &&
                    _animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1.0f)
                {
                    _isLanding = false; // Clear landing state
                    PlayerVariables.CanMove = true;
                    _isLandSoundPlaying = false;
                }
                return;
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
            
            if ((_animator.GetCurrentAnimatorStateInfo(0).IsName(barrierPlanning) ||
                 _animator.GetCurrentAnimatorStateInfo(0).IsName(barrierPlacing)) &&
                _animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1.0f)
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

        private void KeepDirection()
        {
            var scale = transform.localScale;
            if (PlayerVariables.IsFacingRight)
            {
                scale.x = Mathf.Abs(scale.x);
            }
            else
            {
                scale.x = -Mathf.Abs(scale.x);
            }
        }
    }
}

