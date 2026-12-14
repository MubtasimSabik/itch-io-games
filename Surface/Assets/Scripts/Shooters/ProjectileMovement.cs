using UnityEngine;

namespace Shooters
{
    public class ProjectileMovement : MonoBehaviour
    {
        private Rigidbody2D _rb;
        public float projectileLifetime = 5f;

        [Header("Movement Settings")]
        public float speed = 12f; 

        private void Start()
        {
            
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0;
            _rb.linearVelocity = Vector3.down * speed;
            Destroy(gameObject, projectileLifetime);
        }
        
        // void Update()
        // {
        //     transform.position += Vector3.down * (speed * Time.deltaTime);
        // }
        //
        private void OnCollisionEnter2D(Collision2D collision)
        {
            //Debug.Log("Projectile collided with: " + collision.gameObject.name); 
            if (collision.collider.CompareTag("Ground") || collision.collider.CompareTag("Player") || collision.collider.CompareTag("Enemy"))
            {
                Destroy(gameObject); 
            }
            else if (collision.collider.CompareTag("Barrier_Basic") || collision.collider.CompareTag("Barrier_Bouncy") || collision.collider.CompareTag("Barrier_Reflect"))
            {
                Destroy(gameObject); 
                Destroy(collision.collider.gameObject, 0.5f);
                //_laserImpactAudio.PlayOneShot(breakAudioClip);
            }
        }
    }
}

