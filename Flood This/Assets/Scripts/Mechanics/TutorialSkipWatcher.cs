using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mechanics
{
    /// <summary>Player 1 holding Select skips the tutorial.</summary>
    public class TutorialSkipWatcher : MonoBehaviour
    {
        public float holdDuration = 2.5f;

        private Player_1_Controls _p1Controls;
        private bool _p1Holding;
        private float _p1HoldTime;
        private bool _skipTriggered;

        private void Awake()
        {
            _p1Controls = new Player_1_Controls();
            _p1Controls.Enable();

            _p1Controls.Player_1.Select.started += _ => _p1Holding = true;
            _p1Controls.Player_1.Select.canceled += _ => { _p1Holding = false; _p1HoldTime = 0f; };
        }

        private void Update()
        {
            if (_skipTriggered) return;

            if (_p1Holding) _p1HoldTime += Time.deltaTime;

            if (_p1HoldTime >= holdDuration)
            {
                _skipTriggered = true;
                SceneManager.LoadScene("Main");
            }
        }

        private void OnDestroy()
        {
            _p1Controls.Disable();
            _p1Controls.Dispose();
        }
    }
}
