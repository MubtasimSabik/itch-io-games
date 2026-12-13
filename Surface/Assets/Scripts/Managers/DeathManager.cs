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
        public bool IsGameOver { get; private set; }
        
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

            if (_barrierUI == null)
            {
                //Debug.LogWarning("⚠ BarrierUI not found at Start! It might be generated later.");
            }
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
            else
            {
                //Debug.LogError("Death menu not assigned in DeathManager.");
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
