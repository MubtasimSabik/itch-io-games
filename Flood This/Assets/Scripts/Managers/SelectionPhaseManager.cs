using System.Collections;
using Controllers;
using UnityEngine;
using UnityEngine.InputSystem;


namespace Managers
{
    public class SelectionPhaseManager : MonoBehaviour
    {
        private static SelectionPhaseManager _instance;

        [Header("Panels")]
        public GameObject antPanel;
        public GameObject itemPanel;

        [Header("Ant Selectors")]
        public GameObject p1SelectorAnt;
        public GameObject p2SelectorAnt;

        [Header("Item Selectors")]
        public GameObject p1SelectorItem;
        public GameObject p2SelectorItem;

        [Header("Ready Panel Setup")]
        public GameObject readyPanel;
        public Transform p1Anchor; 
        public Transform p2Anchor;
        
        [Header("Input Actions")]
        public InputActionAsset player1InputActionsAsset;
        public InputActionAsset player2InputActionsAsset;


    
        private int _antLockCount;
        private int _itemLockCount;

        void Awake()
        {
            if (_instance == null)
                _instance = this;
            else
            {
                Destroy(gameObject);
            }
        }

        public void NotifySelectorLocked(string playerName, int selectedIndex) // Ant selection phase
        {
            if (PlayerSelectionManager.Instance == null)
            {
                //Debug.LogError("PlayerSelectionManager is missing.");
                return;
            }
            
            //var device = Keyboard.current;
            
            if (playerName == "Player1")
            {
                PlayerSelectionManager.Instance.player1Selection.antName = GetAntNameFromIndex(selectedIndex);
                PlayerSelectionManager.Instance.player1Selection.inputActions = player1InputActionsAsset;
                PlayerSelectionManager.Instance.player1Selection.actionMapName = "Player_1";
            }
            else if (playerName == "Player2")
            {
                PlayerSelectionManager.Instance.player2Selection.antName = GetAntNameFromIndex(selectedIndex);
                PlayerSelectionManager.Instance.player2Selection.inputActions = player2InputActionsAsset;
                PlayerSelectionManager.Instance.player2Selection.actionMapName = "Player_2";
            }

            _antLockCount++;

            if (_antLockCount >= 2)
            {
                StartManager.LockMenuAfterSelection();
                ProceedToItemSelection();
            }
        }

        private void ProceedToItemSelection()
        {
            //Debug.Log("Both players selected ants. Switching to item selection.");

            // Disable ant selector input
            if (p1SelectorAnt.TryGetComponent(out SelectorController p1Ant))
                p1Ant.isActiveSelector = false;
            if (p2SelectorAnt.TryGetComponent(out SelectorController p2Ant))
                p2Ant.isActiveSelector = false;

            // Enable item selector input
            if (p1SelectorItem.TryGetComponent(out ItemSelectorController p1Item))
                p1Item.isActiveSelector = true;
            if (p2SelectorItem.TryGetComponent(out ItemSelectorController p2Item))
                p2Item.isActiveSelector = true;

            // Show item UI
            itemPanel.SetActive(true);
            //P1_Selector_Item.SetActive(true);
            //P2_Selector_Item.SetActive(true);
        }
        
        public void NotifyItemLocked(string playerName, int selectedIndex) // Item selection phase
        {
            if (PlayerSelectionManager.Instance == null)
            {
                //Debug.LogError("PlayerSelectionManager is missing.");
                return;
            }

            if (playerName == "Player1")
                PlayerSelectionManager.Instance.player1Selection.itemName = GetItemNameFromIndex(selectedIndex);
            else if (playerName == "Player2")
                PlayerSelectionManager.Instance.player2Selection.itemName = GetItemNameFromIndex(selectedIndex);

            _itemLockCount++;

            if (_itemLockCount >= 2)
            {
                //Debug.Log("Both players selected items. Showing Ready Panel.");

                antPanel.SetActive(false);
                itemPanel.SetActive(false);
                readyPanel.SetActive(true);

                ShowFinalSelections();
                StartCoroutine(ProceedToGameAfterDelay());
            }
        }
    
        private void ShowFinalSelections()
        {
            var p1Data = PlayerSelectionManager.Instance.player1Selection;
            var p2Data = PlayerSelectionManager.Instance.player2Selection;

            var p1IconName = $"{p1Data.antName}_{p1Data.itemName}";
            var p2IconName = $"{p2Data.antName}_{p2Data.itemName}";

            var p1Icon = Resources.Load<Sprite>($"Icons/{p1IconName}");
            var p2Icon = Resources.Load<Sprite>($"Icons/{p2IconName}");
            
            // show icons
            
            var p1Image = p1Anchor.transform.Find("IconImage")?.GetComponent<UnityEngine.UI.Image>();
            var p2Image = p2Anchor.transform.Find("IconImage")?.GetComponent<UnityEngine.UI.Image>();

            if (p1Image != null && p1Icon != null)
                p1Image.sprite = p1Icon;

            if (p2Image != null && p2Icon != null)
                p2Image.sprite = p2Icon;
        }

        // private IEnumerator ProceedToGameAfterDelay()
        // {
        //     yield return new WaitForSeconds(4f);
        //     UnityEngine.SceneManagement.SceneManager.LoadScene("Tutorial");
        // }
        
        private IEnumerator ProceedToGameAfterDelay()
        {
            yield return new WaitForSeconds(2.5f);

            var selection = PlayerSelectionManager.Instance;

            selection.player1Selection.inputActions = player1InputActionsAsset;
            selection.player1Selection.actionMapName = "Player_1";

            selection.player2Selection.inputActions = player2InputActionsAsset;
            selection.player2Selection.actionMapName = "Player_2";


            //Debug.Log($"P1 assigned asset: {player1InputActionsAsset?.name}, map: Player_1");
            //Debug.Log($"P2 assigned asset: {player2InputActionsAsset?.name}, map: Player_2");


            UnityEngine.SceneManagement.SceneManager.LoadScene("Tutorial");
        }



        private string GetAntNameFromIndex(int index)
        {
            string[] antNames = { "Ant_Brown", "Ant_Red", "Ant_Yellow", "Ant_Grey" };
            return antNames[Mathf.Clamp(index, 0, antNames.Length - 1)];
        }

        private string GetItemNameFromIndex(int index)
        {
            string[] itemNames = { "Leaf_1", "Leaf_2", "Leaf_3", "Leaf_4", "Leaf_5", "Leaf_6" };
            return itemNames[Mathf.Clamp(index, 0, itemNames.Length - 1)];
        }
    }
}
