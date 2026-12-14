using UnityEngine;

namespace Assets.Scripts
{
    public class DroneBehavior : MonoBehaviour
    {
        public float speed = 6;
        public Transform playerKite;
        public GameObject abductionPanel; 
        public GameObject battlePanel;    
        public SceneFader sceneFader;
        public string nextSceneName = "Blimp";
    
        private bool _lockedOn = true;

        void Update()
        {
            if (!_lockedOn || playerKite == null) return;

            var transform1 = transform;
            var position = transform1.position;
            Vector3 direction = (playerKite.position - position).normalized;
            position += direction * (speed * Time.deltaTime);
            transform1.position = position;
        
            if (direction.x != 0 && TryGetComponent<SpriteRenderer>(out var sr))
                sr.flipX = direction.x < 0;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("playerKite") && _lockedOn)
            {
                _lockedOn = false;

                if (battlePanel != null) battlePanel.SetActive(false);
                if (abductionPanel != null) abductionPanel.SetActive(true);

                sceneFader.FadeToScene(nextSceneName);
            }
        }
    }
}