using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Player
{
    public class PlayerContainerMonitor : MonoBehaviour
    {
        [Header("Instruction Panels")]
        private GameObject _fullPanel;
        private GameObject _pourPanel;

        [Header("Pour Zone Object")]
        private GameObject _pourZone;

        [Header("Settings")]
        [SerializeField] private float fullPanelDuration = 6f;

        private DropCollector _dropCollector;
        private bool _fullSequenceTriggered;
        private Collider2D _pourZoneCollider;

        private void Start()
        {
            if (SceneManager.GetActiveScene().name != "Tutorial")
            {
                // Skip setup completely in non-tutorial scenes
                enabled = false;
                return;
            }

            StartCoroutine(DelayedSetup());
        }

        private IEnumerator DelayedSetup()
        {
            yield return null; // wait 1 frame

            var input = GetComponent<PlayerInput>();
            int index = input.playerIndex;

            _dropCollector = GetComponentInChildren<DropCollector>();
            if (_dropCollector == null)
            {
                //Debug.LogWarning($"[{gameObject.name}] DropCollector not found in children.");
                yield break;
            }

            _fullPanel = GameObject.Find("Full_Panel_" + index);
            _pourPanel = GameObject.Find("Pour_Panel_" + index);
            _pourZone = GameObject.Find("Pump_" + index);

            //Debug.Log($"Assigned panels for Player {index}: {_fullPanel}, {_pourPanel}, {_pourZone}");

            if (_pourZone != null)
            {
                _pourZoneCollider = _pourZone.GetComponent<Collider2D>();
                if (_pourZoneCollider != null)
                    _pourZoneCollider.enabled = false;
            }

            StartCoroutine(WatchForFullContainer());
        }


        private IEnumerator WatchForFullContainer()
        {
            while (!_fullSequenceTriggered)
            {
                if (_dropCollector.CurrentDropCount >= 8)
                {
                    _fullSequenceTriggered = true;

                    if (_fullPanel != null)
                    {
                        _fullPanel.SetActive(true);
                        yield return new WaitForSeconds(fullPanelDuration);
                        _fullPanel.SetActive(false);
                    }

                    if (_pourPanel != null)
                    {
                        _pourPanel.SetActive(true);
                    }

                    if (_pourZoneCollider != null)
                    {
                        _pourZoneCollider.enabled = true;
                    }
                }

                yield return null;
            }
        }
    }
}