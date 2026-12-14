using UnityEngine;

namespace Mechanics
{
    public class PuddleContactPoint : MonoBehaviour
    {
        private PuddleSpawner _spawner;

        public void Setup(PuddleSpawner spawner)
        {
            _spawner = spawner;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Drop")) return;
            var drop = other.GetComponent<RainDropBehavior>();
            if (drop != null)
            {
                drop.PlaySplash(); 
            }
            //Destroy(other.gameObject); 
            if (_spawner != null)
            {
                _spawner.RegisterDropHit();
            }
        }
    }
}