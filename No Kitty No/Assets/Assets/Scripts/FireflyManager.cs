using UnityEngine;

namespace Assets.Scripts
{
    public class FireflyManager : MonoBehaviour
    {
        public static FireflyManager Instance;

        public int totalFireflies = 2;
        private int _landedFireflies;

        public GameObject darkRoomBackground;
        public GameObject litRoomBackground;

        private void Awake()
        {
            if (Instance == null)
                Instance = this;
            else
                Destroy(gameObject);
        }

        public void NotifyLanded()
        {
            _landedFireflies++;

            if (_landedFireflies >= totalFireflies)
            {
                //Debug.Log("All fireflies landed!");
                TransitionToLitRoom();
            }
        }

        private void TransitionToLitRoom()
        {
            darkRoomBackground.SetActive(false);
            litRoomBackground.SetActive(true);
        }
    }
}