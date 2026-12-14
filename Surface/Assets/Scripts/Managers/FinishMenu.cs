
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Managers
{
    public class FinishMenu : MonoBehaviour
    {
    public GameObject finishMenu; // Assign PauseMenu GameObject in the Inspector
    
        public static bool IsPaused;

        private void Start()
        {
            // Ensure everything starts unpaused
            finishMenu.SetActive(true);
            Time.timeScale = 0f;
        }
        

       

        public void Home()
        {
            //Debug.Log("Returning to Main Menu");

            // Ensure timeScale resets
            Time.timeScale = 1f;
            IsPaused = false;

            // Clear EventSystem selection before reload
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            SceneManager.LoadScene(0); // main menu
        }
    }
}
