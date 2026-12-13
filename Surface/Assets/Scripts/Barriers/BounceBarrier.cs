using UnityEngine;

namespace Barriers
{
    public class BounceScript : MonoBehaviour
    {
        public float bounce = 30f;
        public float horizontalPush = 30f;

        public AudioClip bounceClip;
        private AudioSource _bounceAudio;
        
        private void Start()
        {
            _bounceAudio = transform.Find("BounceAudioSource").GetComponent<AudioSource>();
        }
        
        private void OnCollisionStay2D(Collision2D collision)
        {
            // Determine if the barrier is vertical or horizontal
            var isVertical = Mathf.Abs(Mathf.DeltaAngle(transform.rotation.eulerAngles.y, 180f)) < 45f;

            if (collision.gameObject.CompareTag("Player"))
            {
                PlayBounceSound();
                
                var playerMovement = collision.gameObject.GetComponent<Player.PlayerBounce>();
                if (playerMovement != null)
                {
                    ApplyBounceForce(collision, isVertical, playerMovement);
                }
            }
            else if (collision.gameObject.CompareTag("Enemy"))
            {
                PlayBounceSound();
                
                var enemyMovement = collision.gameObject.GetComponent<Enemy.EnemyBounce>();
                if (enemyMovement != null)
                {
                    ApplyBounceForce(collision, isVertical, enemyMovement);
                }
            }
        }

        private void ApplyBounceForce(Collision2D collision, bool isVertical, object movementScript)
        {
            var contact = collision.contacts[0];
            var contactNormal = contact.normal;

            var pushForce = Vector2.zero;

            if (isVertical)
            {
                // Apply horizontal push with a consistent multiplier
                if (Mathf.Abs(contactNormal.x) > Mathf.Abs(contactNormal.y))
                {
                    var pushDirection = Mathf.Sign(collision.transform.position.x - transform.position.x);
                    pushForce = (pushDirection < 0 ? Vector2.left : Vector2.right) * horizontalPush * bounce * 2;
                }
            }
            else
            {
                // Apply vertical push as before
                if (Mathf.Abs(contactNormal.y) > Mathf.Abs(contactNormal.x))
                {
                    pushForce = Vector2.up * bounce;
                }
            }

            if (pushForce != Vector2.zero)
            {
                if (movementScript is Player.PlayerBounce playerBounce)
                {
                    playerBounce.ApplyBounceForce(pushForce);
                }
                else if (movementScript is Enemy.EnemyBounce enemyBounce)
                {
                    enemyBounce.ApplyBounceForce(pushForce);
                }
            }
        }

        void PlayBounceSound()
        {
            _bounceAudio.Stop();
            _bounceAudio.clip = bounceClip;
            _bounceAudio.loop = false;
            _bounceAudio.Play();
        }
    }
}
