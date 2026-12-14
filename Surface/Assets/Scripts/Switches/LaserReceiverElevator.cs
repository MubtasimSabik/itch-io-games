using Environmental;
using UnityEngine;

namespace Switches
{
    public class LaserReceiverElevator : MonoBehaviour
    {
        public Elevator elevator; 
        public LaserReceiver laserReceiver; 

        private bool _lastState; 

        void Update()
        {
            if (laserReceiver != null && elevator != null)
            {
                if (laserReceiver.isActivated != _lastState) 
                {
                    _lastState = laserReceiver.isActivated;

                    if (_lastState)
                    {
                        elevator.StartElevatorCycle(); 
                    }
                    else
                    {
                        elevator.StopElevatorCycle(); 
                    }
                }
            }
        }
    }
}