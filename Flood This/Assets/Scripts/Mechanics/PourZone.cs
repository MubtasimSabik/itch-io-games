using UnityEngine;

namespace Mechanics
{
    public class PourZone : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject infoPanelP1;
        public GameObject infoPanelP2;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player_1"))
            {
                if (infoPanelP1 != null)
                    infoPanelP1.SetActive(true);
            }
            else if (other.CompareTag("Player_2"))
            {
                if (infoPanelP2 != null)
                    infoPanelP2.SetActive(true);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player_1"))
            {
                if (infoPanelP1 != null)
                    infoPanelP1.SetActive(false);
            }
            else if (other.CompareTag("Player_2"))
            {
                if (infoPanelP2 != null)
                    infoPanelP2.SetActive(false);
            }
        }
    }
}


// using UnityEngine;
//
// namespace Mechanics
// {
//     public class PourZone : MonoBehaviour
//     {
//         public GameObject infoPanel; 
//         private const string PlayerLayerName = "Player";
//
//         private void OnTriggerEnter2D(Collider2D other)
//         {
//             if (infoPanel != null && other.gameObject.layer == LayerMask.NameToLayer(PlayerLayerName))
//             {
//                 infoPanel.SetActive(true);
//             }
//         }
//
//         private void OnTriggerExit2D(Collider2D other)
//         {
//             if (infoPanel != null && other.gameObject.layer == LayerMask.NameToLayer(PlayerLayerName))
//             {
//                 infoPanel.SetActive(false);
//             }
//         }
//     }
// }