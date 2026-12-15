using UnityEngine;

namespace Assets.Scripts
{
    public class LeverInteraction : MonoBehaviour
    {
        public GameObject leverUp;
        public GameObject leverMid;
        public GameObject leverDown;
        public GameObject brokenLever;

        private int _toggleCount = 0;
        public int toggleThreshold = 10;

        private int _currentState = 1; // 0 = up, 1 = mid, 2 = down
        private int _direction = 1;    // 1 = downwards, -1 = upwards
        private bool _broken;

        public void ToggleLever()
        {
            if (_broken) return;

            _currentState += _direction;

            if (_currentState == 2 || _currentState == 0)
                _direction *= -1;

            leverUp.SetActive(_currentState == 0);
            leverMid.SetActive(_currentState == 1);
            leverDown.SetActive(_currentState == 2);

            if (_currentState == 1)
            {
                _toggleCount++;
                //Debug.Log("Lever toggle count: " + _toggleCount);

                if (_toggleCount >= toggleThreshold)
                {
                    ShowBrokenLever();
                }
            }
        }

        void ShowBrokenLever()
        {
            _broken = true;
            leverUp.SetActive(false);
            leverMid.SetActive(false);
            leverDown.SetActive(false);
            brokenLever.SetActive(true);
        }
    }
}