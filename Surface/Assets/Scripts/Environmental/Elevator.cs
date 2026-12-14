using System.Collections;
using UnityEngine;

namespace Environmental
{
    /// <summary>
    /// Moves between its top and bottom points on a kinematic Rigidbody2D, one physics step at a time, so
    /// anything standing on it is carried by the physics engine (it used to teleport the transform every frame,
    /// which needed a separate script to drag the player along).
    /// </summary>
    public class Elevator : MonoBehaviour
    {
        public AudioClip elevatorAudioClip; 
        private AudioSource _elevatorAudio;
        
        public float speed = 5.0f; // Speed of elevator movement
        public float waitTime = 2.0f; // Wait time at top and bottom
        public Transform topPoint; // Starting position
        public Transform bottomPoint; // End position

        private bool _isMoving;
        private Coroutine _elevatorCoroutine;
        private Animator _animator;
        private Rigidbody2D _body;
        private static readonly int IsActivated = Animator.StringToHash("isActivated");

        private void Start()
        {
            _animator = GetComponent<Animator>();
            _body = MovingPlatformBody.Ensure(gameObject);
            _elevatorAudio = transform.Find("Elevator_Audio").GetComponent<AudioSource>();
        }

        public void StartElevatorCycle()
        {
            if (!_isMoving)
            {
                _isMoving = true;
                _animator.SetBool(IsActivated, true);
                _elevatorCoroutine = StartCoroutine(ElevatorCycle());
            }
        }

        public void StopElevatorCycle()
        {
            if (_isMoving && _elevatorCoroutine != null)
            {
                StopCoroutine(_elevatorCoroutine);
                _isMoving = false;
                _animator.SetBool(IsActivated, false);
            }
        }

        private IEnumerator ElevatorCycle()
        {
            while (true)
            {
                // Move Down
                _elevatorAudio.PlayOneShot(elevatorAudioClip);
                yield return StartCoroutine(MoveToPosition(bottomPoint.position));
                yield return new WaitForSeconds(waitTime);

                // Move Up
                _elevatorAudio.PlayOneShot(elevatorAudioClip);
                yield return StartCoroutine(MoveToPosition(topPoint.position));
                yield return new WaitForSeconds(waitTime);
            }
            // ReSharper disable once IteratorNeverReturns
        }

        private IEnumerator MoveToPosition(Vector2 targetPosition)
        {
            var step = new WaitForFixedUpdate();
            while (_body.position != targetPosition)
            {
                yield return step;
                _body.MovePosition(Vector2.MoveTowards(_body.position, targetPosition, speed * Time.fixedDeltaTime));
            }
        }
    }
}
