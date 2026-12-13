using UnityEngine;

namespace Shooters
{
    public class EnemyProjectile : MonoBehaviour
    {
        //public float damage = 10f;
        public float speed = 15f;
        public float destroyTime = 2.5f; //destroy if no collision

        private Rigidbody2D _rb;
        private bool _hasBeenFired;
        private bool _stuck;

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();

            if (_rb == null)
            {
                //Debug.LogError("No Rigidbody2D found on projectile! Make sure the prefab has one.");
            }
        }

        void Start()
        {
            Destroy(gameObject, destroyTime); // Destroy after a set time
        }

        public void SetDirection(Vector2 direction)
        {
            if (_hasBeenFired || _stuck) return; // Prevent direction from changing again

            if (_rb == null)
            {
                //Debug.LogError("SetDirection() called, but Rigidbody2D is NULL! Check projectile prefab.");
                return;
            }

            if (direction == Vector2.zero)
            {
                //Debug.LogError("Projectile direction is ZERO! This may cause issues.");
                return;
            }

            if (_rb.bodyType == RigidbodyType2D.Kinematic)
            {
                _rb.bodyType = RigidbodyType2D.Dynamic;
            }

            _rb.linearVelocity = direction.normalized * speed; // Set initial velocity
            _hasBeenFired = true; // Lock direction after firing
            //Debug.Log($"Projectile spawned! Direction: {direction}, Velocity: {_rb.linearVelocity}");
        }
        
        void Update()
        {
            if (!_stuck && _rb.linearVelocity.magnitude > 0.1f) 
            {
                var linearVelocity = _rb.linearVelocity;
                float angle = Mathf.Atan2(linearVelocity.y, linearVelocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0, 0, angle);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider.CompareTag("Player"))
            {
                //Debug.Log("Projectile hit the player!");
                //damage logic or something
            
                Destroy(gameObject);
            }
            else if (collision.collider.CompareTag("Barrier_Basic"))
            {
                Debug.Log("Projectile hit a basic barrier!");
                StickToBarrier();
                //Destroy(gameObject);
            }
            else if (collision.collider.CompareTag("Ground"))
            {
                Destroy(gameObject);
            }
        }
        
        private void StickToBarrier()
        {
            _stuck = true; // Mark as stuck
            
            _rb.linearVelocity = Vector2.zero;
            _rb.bodyType = RigidbodyType2D.Kinematic;
        }

    }
}
