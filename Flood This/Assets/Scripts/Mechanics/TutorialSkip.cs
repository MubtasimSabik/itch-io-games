using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mechanics
{
    public class TutorialSkipWatcher : MonoBehaviour
    {
        public float holdDuration = 2.5f;

        private Player_1_Controls _p1Controls;
        //private Player_2_Controls _p2Controls;

        private bool _p1Holding;
        //private bool _p2Holding;

        private float _p1HoldTime;
        //private float _p2HoldTime;

        private bool _skipTriggered;

        private void Awake()
        {
            _p1Controls = new Player_1_Controls();
            //_p2Controls = new Player_2_Controls();

            _p1Controls.Enable();
            //_p2Controls.Enable();

            _p1Controls.Player_1.Select.started += ctx => _p1Holding = true;
            _p1Controls.Player_1.Select.canceled += ctx => { _p1Holding = false; _p1HoldTime = 0f; };

            // _p2Controls.Player_2.Select.started += ctx => _p2Holding = true;
            // _p2Controls.Player_2.Select.canceled += ctx => { _p2Holding = false; _p2HoldTime = 0f; };
        }

        private void Update()
        {
            if (_skipTriggered) return;

            if (_p1Holding) _p1HoldTime += Time.deltaTime;
            //if (_p2Holding) _p2HoldTime += Time.deltaTime;

            if (_p1HoldTime >= holdDuration) //&& _p2HoldTime >= holdDuration)
            {
                _skipTriggered = true;
                //Debug.Log("Both players held Select — skipping to Main!");
                SceneManager.LoadScene("Main");
            }
        }

        private void OnDestroy()
        {   
            //cleanup
            _p1Controls.Dispose();
            //_p2Controls.Dispose();
        }
    }
}