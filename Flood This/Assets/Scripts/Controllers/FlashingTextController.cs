using TMPro;
using UnityEngine;

namespace Controllers
{
    public class FlashingTextController : MonoBehaviour
    {
        public TextMeshProUGUI startText; 
        public float delayBeforeStart = 3f;
        public float flashSpeed = 1f;
        private float _timer;
        private bool _flashing;

        void Start()
        {
            startText.alpha = 0f;
            _flashing = false;
            _timer = 0f;
        }

        void Update()
        {
            _timer += Time.deltaTime;

            if (!_flashing && _timer >= delayBeforeStart)
            {
                _flashing = true;
            }

            if (_flashing)
            {
                float alpha = (Mathf.Sin(Time.time * flashSpeed) + 1f) / 2f; // 0 to 1
                alpha = Mathf.Lerp(0.2f, 1f, alpha); // flashing between 20% and 100%
                startText.alpha = alpha;
            }
        }
    }
}