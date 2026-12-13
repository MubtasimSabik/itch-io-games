using UnityEngine;
using Switches;

namespace Environmental
{
    public class LaserDoor : MonoBehaviour
    {
        public LaserReceiver laserReceiver;  // Assign the LaserReceiver in the Inspector
        public GameObject laserDoor;        // Assign the door object to deactivate

        void Update()
        {
            if (laserReceiver != null && laserReceiver.isActivated)
            {
                laserDoor.SetActive(false);  // Disable the door when laser is received
            }
        }
    }
}