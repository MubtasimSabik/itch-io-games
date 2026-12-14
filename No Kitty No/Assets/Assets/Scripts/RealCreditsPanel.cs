using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Scripts
{
    public class RealCreditsController : MonoBehaviour
    {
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