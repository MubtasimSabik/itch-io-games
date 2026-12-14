using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Controllers
{
    public class TutorialContainerMonitor : MonoBehaviour
    {
        [System.Serializable]
        private class PlayerTutorialUI
        {
            public GameObject fullPanel;
            public GameObject pourPanel;
            public GameObject pourZone;
            [HideInInspector] public Collider2D pourCollider;
            [HideInInspector] public bool fullTriggered;
            [HideInInspector] public DropCollector dropCollector;
        }

        [Header("Tutorial UI Per Player Index 0 = p1 , 1 = p2")]
        [SerializeField] private List<PlayerTutorialUI> playerUIs = new();

        [SerializeField] private float fullPanelDuration = 6f;
        [SerializeField] private float pourPanelDuration = 10f;
    
        [Header("End Panel Before Main")]
        [SerializeField] private GameObject finalPanel;
        [SerializeField] private float finalPanelDuration = 10f;


        private bool _waitingToLoadScene;

        private void Start()
        {
            if (SceneManager.GetActiveScene().name != "Tutorial")
            {
                enabled = false;
                return;
            }

            StartCoroutine(WaitForPlayersAndStart());
        }

        private IEnumerator WaitForPlayersAndStart()
        {
            yield return new WaitForSeconds(0.2f); // Wait for all players to spawn

            var players = FindObjectsByType<DropCollector>(FindObjectsSortMode.None);

            foreach (var collector in players)
            {
                var input = collector.GetComponentInParent<UnityEngine.InputSystem.PlayerInput>();
                var index = input != null ? input.playerIndex : -1;
                if (index >= 0 && index < playerUIs.Count)
                {
                    var ui = playerUIs[index];
                    ui.dropCollector = collector;
                    if (ui.pourZone != null)
                    {
                        ui.pourCollider = ui.pourZone.GetComponent<Collider2D>();
                        if (ui.pourCollider != null)
                            ui.pourCollider.enabled = false;
                    }
                }
            }

            StartCoroutine(MonitorPlayers());
        }

        private IEnumerator MonitorPlayers()
        {
            while (true)
            {
                for (int i = 0; i < playerUIs.Count; i++)
                {
                    var ui = playerUIs[i];
                    if (ui.fullTriggered || ui.dropCollector == null)
                        continue;

                    if (ui.dropCollector.CurrentDropCount >= 8)
                    {
                        ui.fullTriggered = true;
                        StartCoroutine(PlayFullSequence(ui));
                    }
                }

                yield return null;
            }
        }

        private IEnumerator PlayFullSequence(PlayerTutorialUI ui)
        {
            if (ui.fullPanel != null)
            {
                ui.fullPanel.SetActive(true);
                yield return new WaitForSeconds(fullPanelDuration);
                ui.fullPanel.SetActive(false);
            }

            if (ui.pourPanel != null)
            {
                ui.pourPanel.SetActive(true);
                StartCoroutine(HideAfterSeconds(ui.pourPanel, pourPanelDuration));
            }

            if (ui.pourCollider != null)
                ui.pourCollider.enabled = true;

            // Check if all pour panels are now visible
            StartCoroutine(CheckAllPourPanelsGone());
        }

        private IEnumerator HideAfterSeconds(GameObject panel, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (panel != null)
                panel.SetActive(false);
        }

        private IEnumerator CheckAllPourPanelsGone()
        {
            if (_waitingToLoadScene) yield break;
            _waitingToLoadScene = true;

            while (true)
            {
                bool allGone = true;
                foreach (var ui in playerUIs)
                {
                    if (ui.pourPanel != null && ui.pourPanel.activeSelf)
                    {
                        allGone = false;
                        break;
                    }
                }

                if (allGone)
                    break;

                yield return null;
            }
            
            //Debug.Log("All pour panels gone switching to Main in 10 seconds");
            //yield return new WaitForSeconds(sceneTransitionDelay);
            //yield return new WaitForSeconds(5f);
        
            if (finalPanel != null)
            {
                finalPanel.SetActive(true);
                //Debug.Log("🪧 Showing final panel...");
                yield return new WaitForSeconds(finalPanelDuration);
                finalPanel.SetActive(false);
            }
            //yield return new WaitForSeconds(2f);

            //Debug.Log("➡ Loading Main scene...");
            SceneManager.LoadScene("Main");
        }
    }
}