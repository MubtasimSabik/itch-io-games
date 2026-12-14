using Mechanics;
using Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

namespace Managers
{
    public class MainSpawner : MonoBehaviour
    {
        public Transform player1Spawn;
        public Transform player2Spawn;

        void Start()
        {
            SpawnPlayer(PlayerSelectionManager.Instance.player1Selection, player1Spawn, "Player_1");
            SpawnPlayer(PlayerSelectionManager.Instance.player2Selection, player2Spawn, "Player_2");
        }

        void SpawnPlayer(PlayerSelectionData selection, Transform spawnPoint, string playerTag)
        {
            //Debug.Log($"Spawning [{selection.antName}] with item [{selection.itemName}] for tag [{playerTag}]");
            
            var antPath = $"Ants/{selection.antName}"; // load prefab
            var antPrefab = Resources.Load<GameObject>(antPath);

            if (antPrefab == null)
            {
                //Debug.LogError($"Ant prefab not found at path: {antPath}");
                return;
            }

            var ant = Instantiate(antPrefab, spawnPoint.position, Quaternion.identity); // instantiate
            ant.tag = playerTag;
            
            var holdPoint = ant.transform.Find("HoldPoint");
            if (holdPoint != null)
            {
                var foundItem = false;

                foreach (Transform child in holdPoint)
                {
                    bool match = child.name == selection.itemName;
                    child.gameObject.SetActive(match);

                    if (match) foundItem = true;
                }

                if (!foundItem)
                    Debug.LogWarning($"Item '{selection.itemName}' not found under HoldPoint in {selection.antName}");
                
                var counterHUD = holdPoint.Find("CounterHUD");
                if (counterHUD != null)
                {
                    counterHUD.gameObject.SetActive(true);
                }
                else
                {
                    Debug.LogWarning("CounterHUD not found under HoldPoint.");
                }

                var oxygenHUD = holdPoint.Find("OxygenHUD");
                if (oxygenHUD != null)
                {
                    oxygenHUD.gameObject.SetActive(true);
                }
            }
            else
            {
                Debug.LogWarning($"No HoldPoint found in {selection.antName}");
            }
            
            ToggleLocomotion(ant, false);

            var playerInput = ant.GetComponent<PlayerInput>();
            if (playerInput != null && selection.inputActions != null && !string.IsNullOrEmpty(selection.actionMapName))
            {
                playerInput.enabled = false;
                playerInput.neverAutoSwitchControlSchemes = true;

                var actions = Instantiate(selection.inputActions);
                var map = actions.FindActionMap(selection.actionMapName, throwIfNotFound: false);
                if (map != null)
                {
                    playerInput.actions = actions;
                    playerInput.defaultActionMap = map.name;
                }
                else
                {
                    Debug.LogError($"Action map '{selection.actionMapName}' not found in {actions.name}");
                }

                playerInput.enabled = true;
                playerInput.ActivateInput();
                PlayerDevices.Pair(playerInput, selection.Device);
            }
            else
            {
                Debug.LogWarning($"Invalid input setup for {ant.name}. Skipping input binding.");
            }
            
            ToggleLocomotion(ant, true);
            
            var anim = ant.GetComponent<PlayerAnimations>(); // float target for death
            
            if (anim != null && PuddleSpawner.Instance != null)
            {
                anim.floatTarget = PuddleSpawner.Instance.CurrentContactPoint;
            }
        }
        
        private void ToggleLocomotion(GameObject go, bool on)
        {
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb.GetType().Name.Contains("PlayerInputHandler"))
                    mb.enabled = on;
            }
        }
        
    }
}
