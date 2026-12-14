using Controllers;
using UnityEngine;

namespace Mechanics
{
    public class RainDropBehavior : MonoBehaviour
    {
        private float _dropSpeed;
        private Animator _anim;

        public void Init(float speed)
        {
            _dropSpeed = speed;
            _anim = GetComponent<Animator>();
        }
    
        private void Update()
        {
            transform.Translate(Vector2.down * (_dropSpeed * Time.deltaTime));
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            var layer = collision.gameObject.layer;

            if (layer == LayerMask.NameToLayer("Ground") ||
                layer == LayerMask.NameToLayer("Destroyer") ||
                layer == LayerMask.NameToLayer("Puddle") ||
                layer == LayerMask.NameToLayer("Puddle_Tutorial"))
            {
                PlaySplash();
            }

            else if (layer == LayerMask.NameToLayer("Leaf"))
            {
                var collector = collision.GetComponentInParent<DropCollector>();
            
                if (collector != null && !collector.IsFull)
                {
                    collector.CollectDrop();
                    Destroy(gameObject);   
                }
                else
                {
                    if (collector != null)
                    {
                        collector.TriggerFlashHUD();
                    }
                }
            }
        }

        public void PlaySplash()
        {
            _dropSpeed = -0.4f;
            _anim.Play("Splash");
            Destroy(gameObject, 0.5f);
        }
    }
}