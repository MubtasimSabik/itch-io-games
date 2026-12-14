using UnityEngine;

namespace Environmental
{
    public class GateController : MonoBehaviour
    {
        // public GameObject gateClosed; // Reference to Gate_Small_Closed
        // public GameObject gateOpened; // Reference to Gate_Small_Open

        public GameObject grill;
        
        void Start()
        {
            grill.SetActive(true);
        }
        

        // Open the gate
        public void OpenGate()
        {
            grill.SetActive(false);
            //Debug.Log("Gate is now open!");
        }

        // Close the gate
        public void CloseGate()
        {
            grill.SetActive(true);
            //Debug.Log("Gate is now closed!");
        }
    }
}
