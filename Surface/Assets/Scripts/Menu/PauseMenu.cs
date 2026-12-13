
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Managers;

namespace Menu
{
    public class PauseMenu : MonoBehaviour
    {
        [Header("UI References")]
        public GameObject pauseMenu; // Assign PauseMenu GameObject in the Inspector

        private GameObject _barrierUI;
        public static bool IsPaused;

        private void Start()
        {
            // Ensure everything starts unpaused
            pauseMenu.SetActive(false);
            AudioListener.volume = 1f;
            Time.timeScale = 1f;
            _barrierUI = GameObject.Find("BarrierUI");

            if (_barrierUI == null)
            {
                //Debug.LogWarning("BarrierUI not found at Start!");
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (DeathManager.Instance != null && DeathManager.Instance.IsGameOver)
                {
                    return;
                }
                
                if (IsPaused)
                {
                    Resume();
                }
                else
                {
                    Pause();
                }
            }
        }

        private void Pause()
        {
            pauseMenu.SetActive(true); // Show Pause Menu
            Time.timeScale = 0f; // Pause Game
            AudioListener.volume = 0f;
            IsPaused = true;
            
            if (_barrierUI == null)
            {
                _barrierUI = GameObject.Find("BarrierUI");
            }

            // Disable BarrierUI if found
            if (_barrierUI != null) 
            {
                _barrierUI.SetActive(false);
            }

            Cursor.lockState = CursorLockMode.None;
            //Cursor.visible = true;
            // Ensure EventSystem focus resets
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        public void Resume()
        {
            pauseMenu.SetActive(false); // Hide Pause Menu
            Time.timeScale = 1f; // Resume Game
            AudioListener.volume = 1f;
            IsPaused = false;
            
            if (_barrierUI != null)
            {
                _barrierUI.SetActive(true);
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            // Ensure EventSystem focus resets
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        public void Restart()
        {
            //Debug.Log("Restarting Scene");

            // Ensure timeScale resets
            Time.timeScale = 1f;
            AudioListener.volume = 1f;
            IsPaused = false;

            // Clear EventSystem selection before reload
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void Home()
        {
            //Debug.Log("Returning to Main Menu");

            // Ensure timeScale resets
            Time.timeScale = 1f;
            AudioListener.volume = 1f;
            IsPaused = false;

            // Clear EventSystem selection before reload
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            SceneManager.LoadScene("Main Menu");
        }
    }
}
