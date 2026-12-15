using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Scripts
{
    public class RealCreditsController : MonoBehaviour
    {
        [Tooltip("Hidden in browser builds, where quitting does nothing.")]
        public GameObject exitButton;

        private void Awake()
        {
#if UNITY_WEBGL
            if (exitButton != null) exitButton.SetActive(false);
#endif
        }

        public void PlayAgain()
        {
            SceneManager.LoadScene("Spaceship_Interior"); 
        }

        public void QuitGame()
        {
            Application.Quit();
        }
    }
}