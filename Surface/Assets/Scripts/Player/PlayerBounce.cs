using UnityEngine;

namespace Player
{
    public class PlayerBounce : MonoBehaviour
    {
        private Rigidbody2D _playerBody;
        //private bool _isBeingPushed;
        private Vector2 _externalForce; // Store external force for application

        // public AudioClip bounceClip;
        // private AudioSource _bounceAudio;

        
        private void Start()
        {
            _playerBody = GetComponent<Rigidbody2D>();
            //_bounceAudio = transform.Find("BounceAudioSource").GetComponent<AudioSource>();
        
        }

        private void FixedUpdate()
        {
            if (PlayerVariables.IsBeingPushed)
            {
                // Apply the external force directly
                _playerBody.linearVelocity = _externalForce;

                // Reset push state after force application
                ResetPushState();
            }
        }

        public void ApplyBounceForce(Vector2 force)
        {
            //Debug.Log($"Applying bounce force: {force}");
            // _bounceAudio.Stop();
            // _bounceAudio.clip = bounceClip;
            // _bounceAudio.loop = false;
            // _bounceAudio.Play();
            PlayerVariables.IsBeingPushed = true;
            _externalForce = force;
        }

        private void ResetPushState()
        {
            //Debug.Log("Resetting push state.");
            PlayerVariables.IsBeingPushed = false;
            _externalForce = Vector2.zero;
        }
    }
}
