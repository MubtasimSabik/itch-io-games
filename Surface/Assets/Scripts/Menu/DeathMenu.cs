using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Menu
{
    public class DeathMenu : MonoBehaviour
    {
        [Header("UI References")]
        public GameObject deathMenu; // Assign the DeathMenu GameObject in the Inspector

        private GameObject _barrierUI;

        private void Start()
        {
            // Ensure death menu is hidden at start
            deathMenu.SetActive(false);
            _barrierUI = GameObject.Find("BarrierUI");

            if (_barrierUI == null)
            {
                //Debug.LogWarning("BarrierUI not found at Start! It might be generated later.");
            }
        }

        public void ShowDeathMenu()
        {
            deathMenu.SetActive(true);
            Time.timeScale = 0f; // Pause the game

            // Disable BarrierUI if found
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
            
            // Ensure EventSystem focus resets
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private void Restart()
        {
            // Ensure timeScale resets
            Time.timeScale = 1f;

            // Reset EventSystem selection before reloading scene
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // Reload current scene
        }

        private void Home()
        {
            // Ensure timeScale resets
            Time.timeScale = 1f;

            // Reset EventSystem selection before loading menu
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            SceneManager.LoadScene("Main Menu"); // Load Main Menu (Scene 0)
        }
    }
}
