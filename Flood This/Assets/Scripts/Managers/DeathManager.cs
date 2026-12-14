using System.Collections;
using Controllers;
using UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Managers
{
    public class DeathManager : MonoBehaviour
    {
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private float delayBeforeTransition = 3f;

        private int _deadCount;
        private bool _gameOverTriggered;

        public void RegisterDeath()
        {
            _deadCount++;
        
    

            if (_deadCount >= 2 && !_gameOverTriggered)
            {
                _gameOverTriggered = true;

                if (MainHUD.Instance != null)
                {
                    MainHUD.Instance.FreezeClock(); // <- freeze before reading time
                }
            
                float survivedTime = MainHUD.Instance != null
                    ? MainHUD.Instance.GetSessionTime()
                    : 0f;

                GameOverData.SurvivedTime = survivedTime;

                //Debug.Log($"Both players are dead. Survived time: {survivedTime:0.00}");
                
                StartCoroutine(TransitionAfterDelay());
            }
        }

        private IEnumerator TransitionAfterDelay()
        {
            yield return new WaitForSeconds(2f);
            if (gameOverPanel != null)
                gameOverPanel.SetActive(true);
            yield return new WaitForSeconds(delayBeforeTransition);
            SceneManager.LoadScene("High_Score"); 
        }
    }
}