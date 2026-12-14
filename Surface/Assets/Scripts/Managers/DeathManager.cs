using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Managers
{
    public class DeathManager : MonoBehaviour
    {
        public static DeathManager Instance;

        [Header("UI References")]
        public GameObject playerDeathMenu; // Assign PlayerDeathMenu GameObject
        public GameObject enemyDeathMenu;  // Assign EnemyDeathMenu GameObject

        private GameObject _barrierUI;
        private bool _deathReported;
        public bool IsGameOver { get; private set; }

        /// <summary>
        /// The one way to end the level: shows the death screen for "Player" or "Enemy" after the delay.
        /// Only the first report counts; later ones (a laser touching the player every frame, two hazards at
        /// once) are ignored until the level reloads.
        /// </summary>
        public static void ReportDeath(string who, float delay)
        {
            if (Instance == null || Instance._deathReported || Instance.IsGameOver) return;
            Instance._deathReported = true;
            Instance.StartCoroutine(Instance.ShowDeathAfter(who, delay));
        }

        private IEnumerator ShowDeathAfter(string who, float delay)
        {
            yield return new WaitForSeconds(delay);
            TriggerDeath(who);
        }
        
        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        void Start()
        {
            // Ensure menus are hidden at the start
            playerDeathMenu.SetActive(false);
            enemyDeathMenu.SetActive(false);
            _barrierUI = GameObject.Find("BarrierUI");
            AudioListener.volume = 1f;

        }

        public void TriggerDeath(string tagString)
        {
            if (tagString == "Player")
            {
                ShowDeathMenu(playerDeathMenu);
            }
            else if (tagString == "Enemy")
            {
                ShowDeathMenu(enemyDeathMenu);
            }
        }

        private void ShowDeathMenu(GameObject menu)
        {
            if (menu != null)
            {
                menu.SetActive(true);
                AudioListener.volume = 0f;
                Time.timeScale = 0f; // Pause the game
                IsGameOver = true;

                if (_barrierUI == null)
                {
                    _barrierUI = GameObject.Find("BarrierUI");
                }
                if (_barrierUI != null)
                {
                    _barrierUI.SetActive(false);
                }

                Cursor.lockState = CursorLockMode.None;
                //Cursor.visible = true;
            }
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            AudioListener.volume = 1f;
            IsGameOver = false; 
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void Home()
        {
            Time.timeScale = 1f;
            AudioListener.volume = 1f;
            IsGameOver = false; 
            SceneManager.LoadScene(0);
        }
    }
}
