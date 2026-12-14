using Mechanics;
using Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Managers
{
    public class TutorialSpawner : MonoBehaviour
    {
        public Transform player1Spawn;
        public Transform player2Spawn;

        private void Start()
        {
            SpawnPlayer(PlayerSelectionManager.Instance.player1Selection, player1Spawn, "Player_1");
            SpawnPlayer(PlayerSelectionManager.Instance.player2Selection, player2Spawn, "Player_2");
        }
        
        private void SpawnPlayer(PlayerSelectionData selection, Transform spawnPoint, string playerTag)
        {
            string antPath = $"Ants/{selection.antName}";
            var antPrefab = Resources.Load<GameObject>(antPath);
            if (antPrefab == null)
            {
                Debug.LogError($"Ant prefab not found at path: {antPath}"); return;
            }

            var ant = Instantiate(antPrefab, spawnPoint.position, Quaternion.identity);
            ant.tag = playerTag;
            
            ToggleLocomotion(ant, false);

            SetupItemAndHuDs(ant, selection.itemName);
            SetupInput(ant, selection);
            SetFloatTarget(ant);
            
            ToggleLocomotion(ant, true);
        }

        private void ToggleLocomotion(GameObject go, bool on)
        {
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb.GetType().Name.Contains("PlayerInputHandler"))
                    mb.enabled = on;
            }
        }

        private void SetupItemAndHuDs(GameObject ant, string itemName)
        {
            var holdPoint = ant.transform.Find("HoldPoint");
            if (holdPoint == null) return;

            foreach (Transform child in holdPoint)
                child.gameObject.SetActive(child.name == itemName);

            holdPoint.Find("CounterHUD")?.gameObject.SetActive(true);
            holdPoint.Find("OxygenHUD")?.gameObject.SetActive(true);
        }

        private void SetupInput(GameObject ant, PlayerSelectionData selection)
        {
            //Debug.Log($"Assigning {selection.inputActions?.name} with map {selection.actionMapName} to {ant.name}");

            var playerInput = ant.GetComponent<PlayerInput>();
            if (playerInput == null || selection.inputActions == null || string.IsNullOrEmpty(selection.actionMapName))
            {
                Debug.LogWarning($"Invalid input setup for {ant.name}. Skipping input binding.");
                return;
            }
            
            playerInput.enabled = false;
            var actions = Instantiate(selection.inputActions);
            var map = actions.FindActionMap(selection.actionMapName, throwIfNotFound: false);
            if (map == null)
            {
                Debug.LogError($"Action map '{selection.actionMapName}' not found in {actions.name}");
                return;
            }
            
            playerInput.actions = actions;
            playerInput.defaultActionMap = map.name;
            
            playerInput.enabled = true;
            playerInput.ActivateInput();
            PlayerDevices.Pair(playerInput, selection.Device);

            //Debug.Log($"{ant.name} map={playerInput.currentActionMap?.name} (schemes disabled)");
        }

        private void SetFloatTarget(GameObject ant)
        {
            if (PuddleSpawner.Instance != null && ant.TryGetComponent(out PlayerAnimations anim))
                anim.floatTarget = PuddleSpawner.Instance.CurrentContactPoint;
        }
    }
}


