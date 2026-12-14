using UnityEngine;

namespace Assets.Scripts
{
    public class SceneChanger : MonoBehaviour
    {
        public SceneFader sceneFader;
        public string nextSceneName = "Kite_Rooftop";

        private bool _isInRange;
        private bool _triggered;

        void Update()
        {
            if (_isInRange && !_triggered && Input.GetKeyDown(KeyCode.E))
            {
                _triggered = true;
                if (sceneFader != null)
                {
                    sceneFader.FadeToScene(nextSceneName);
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("kitty"))
            {
                _isInRange = true;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("kitty"))
            {
                _isInRange = false;
            }
        }
    }
}
