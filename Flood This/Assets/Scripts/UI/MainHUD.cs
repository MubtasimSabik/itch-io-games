using System.Collections;
using Managers;
using TMPro;
using UnityEngine;

namespace UI
{
    public class MainHUD : MonoBehaviour
    {
        [Header("UI References")]
        public TMP_Text highScoreText;
        public TMP_Text clockText;
        public TMP_Text weatherText;

        [Header("Weather Control")] 
        public bool isRain;
        private bool _freezeClock;

        private float _sessionTime; // current rain session time
        private float _highScore;   // persistent high score
        public TMP_Text introMessage;
        public static MainHUD Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }
    
        private IEnumerator Start()
        {
            yield return null; // wait one frame

            if (HighscoreManager.Instance == null)
            {
                var managerGo = new GameObject("HighscoreManager (Auto)");
                managerGo.AddComponent<HighscoreManager>();
                //Debug.Log("HighscoreManager was missing, created on the fly.");
            }
            _highScore = HighscoreManager.Instance.GetTopScore();
            UpdateUI();
        
            if (introMessage != null)
            {
                yield return new WaitForSeconds(8f);
                introMessage.gameObject.SetActive(false);
            }
        }
    
        private void Update()
        {
            if (_freezeClock) return;

            if (isRain)
            {
                _sessionTime += Time.deltaTime;
                UpdateUI();
            }
        }

        public void FreezeClock()
        {
            _freezeClock = true;
        }
    
        private void UpdateUI()
        {
            clockText.text = FormatTime(_sessionTime);

            var displayHighScore = Mathf.Max(_sessionTime, _highScore);
            highScoreText.text = "High Score: " + (displayHighScore > 0 ? FormatTime(displayHighScore) : "--:--");

            weatherText.text = isRain ? "Weather: Rain" : "Weather: Calm";
        }

        private string FormatTime(float time)
        {
            int minutes = Mathf.FloorToInt(time / 60f);
            int seconds = Mathf.FloorToInt(time % 60f);
            return $"{minutes:00}:{seconds:00}";
        }

        public void SetStorm(bool stormActive)
        {
            isRain = stormActive;
            UpdateUI();
        }

        public float GetSessionTime() => _sessionTime; // pass at gameover
    }
}

