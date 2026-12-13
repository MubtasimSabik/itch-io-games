using UnityEngine;

namespace Barriers
{
    public class BounceBarrier : MonoBehaviour
    {
        [Tooltip("Launch speed. Lying barrier: straight up. Standing barrier: sideways, easing out like the upward launch.")]
        public float bounce = 30f;

        public AudioClip bounceClip;
        private AudioSource _bounceAudio;

        private void Start()
        {
            _bounceAudio = transform.Find("BounceAudioSource").GetComponent<AudioSource>();
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            var isVertical = Mathf.Abs(Mathf.DeltaAngle(transform.rotation.eulerAngles.y, 180f)) < 45f;
            if (!TryGetPush(collision, isVertical, out var push, out var sideways)) return;

            var pushed = false;
            if (collision.gameObject.CompareTag("Player") && collision.gameObject.TryGetComponent(out Player.PlayerBounce player))
            {
                pushed = player.ApplyBounceForce(push, sideways);
            }
            else if (collision.gameObject.CompareTag("Enemy") && collision.gameObject.TryGetComponent(out Enemy.EnemyBounce enemy))
            {
                pushed = enemy.ApplyBounceForce(push, sideways);
            }

            if (pushed) PlayBounceSound();
        }

        private bool TryGetPush(Collision2D collision, bool isVertical, out Vector2 push, out bool sideways)
        {
            var normal = collision.GetContact(0).normal;
            push = Vector2.zero;
            sideways = false;

            if (isVertical)
            {
                // Standing barrier: push away from its face. Sides come from the collider centres, not the
                // pivots, which can sit anywhere on a sprite.
                if (Mathf.Abs(normal.x) > Mathf.Abs(normal.y))
                {
                    var side = Mathf.Sign(collision.collider.bounds.center.x - collision.otherCollider.bounds.center.x);
                    push = new Vector2(side * bounce, 0f);
                    sideways = true;
                }
            }
            else
            {
                // Lying barrier: launch up from its top.
                if (Mathf.Abs(normal.y) > Mathf.Abs(normal.x))
                {
                    push = Vector2.up * bounce;
                }
            }

            return push != Vector2.zero;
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
