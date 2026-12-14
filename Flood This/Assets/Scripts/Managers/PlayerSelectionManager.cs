using UnityEngine;
using UnityEngine.InputSystem;

namespace Managers
{
    public class PlayerSelectionManager : MonoBehaviour
    {
        public static PlayerSelectionManager Instance;

        public PlayerSelectionData player1Selection = new PlayerSelectionData();
        public PlayerSelectionData player2Selection = new PlayerSelectionData();

        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }

    [System.Serializable]
    public class PlayerSelectionData
    {
        public string antName;
        public string itemName;
        public InputDevice Device; 
        public InputActionAsset inputActions;
        public string actionMapName;
    }
}