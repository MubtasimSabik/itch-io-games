using UnityEngine;
using Environmental;

namespace Switches
{
    public class LaserSpike : MonoBehaviour
    {
        public LaserReceiver laserReceiver;  // Reference to LaserReceiver component
        public BridgeControllerNonPero nonPeroBridge;  // Reference to the bridge controller

        private bool _wasActivated; 

        void Start()
        {
            if (laserReceiver == null || nonPeroBridge == null)
            {
                //Debug.LogError("LaserReceiver or NonPerBridge reference missing!");
                //return;
            }
            
            // if (laserReceiver.isActivated)
            // {
            //     ActivateBridge();
            // }
        }

        void Update()
        {
            // Only activate when laserReceiver changes from false -> true
            if (!_wasActivated && laserReceiver.isActivated)
            {
                ActivateBridge();
            }
        }

        void ActivateBridge()
        {
            _wasActivated = true; // Ensure bridge is activated only once
            nonPeroBridge.SetLeverActivated(); // Tell the bridge to switch to open
            //Debug.Log("Laser activated -> Bridge is opening.");
        }
    }
}