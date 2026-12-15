using System.Collections;
using UnityEngine;

namespace Assets.Scripts
{
    public class EnemyKite : MonoBehaviour
    {
        public float seekSpeed = 200f;
        public float destroyDelay = 3f;

        public float knockForce = 2f;

        private Transform _playerKite;
        private bool _knocked;
        private Vector3 _knockDirection;

        void Start()
        {
            _playerKite = GameObject.FindWithTag("playerKite")?.transform;
        }

        void Update()
        {
            if (_knocked)
            {
                transform.position += _knockDirection * (knockForce * Time.deltaTime);
                return;
            }

            if (_playerKite == null) return;
        
            var transform1 = transform;
            var position = transform1.position;
            Vector3 direction = (_playerKite.position - position).normalized;
            position += direction * (seekSpeed * Time.deltaTime);
            transform1.position = position;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_knocked) return;

            if (other.CompareTag("playerKite"))
            {
                _knocked = true;

                _knockDirection = (transform.position - other.transform.position).normalized;
            
                var controller = FindFirstObjectByType<KiteMinigameController>();
                if (controller != null)
                {
                    controller.NotifyFirstKiteDown();
                }

                StartCoroutine(DisableAfterDelay());        
            }
        }
    
        private IEnumerator DisableAfterDelay()
        {
            yield return new WaitForSeconds(destroyDelay);
            gameObject.SetActive(false);
        }

    }
}