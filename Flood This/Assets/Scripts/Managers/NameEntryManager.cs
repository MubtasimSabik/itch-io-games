using System.Collections.Generic;
using Controllers;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.Users;
using UnityEngine.SceneManagement;

namespace Managers
{
    public class NameEntryManager : MonoBehaviour
    {
        public static NameEntryManager Instance { get; private set; }

        [SerializeField] private NameEntryController player1Entry;
        [SerializeField] private NameEntryController player2Entry;


        private readonly string[] _playerNames = new string[2];
        private readonly bool[] _playerReady = new bool[2];
        //private bool[] _playerHoldingStart = new bool[2];
        private readonly float[] _holdTimers = new float[2];
    
        private Player_1_Controls _p1Controls;
        private Player_2_Controls _p2Controls;


        public float holdDuration = 1f;

        [Header("UI")]
        public TMP_Text holdToContinueText;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (holdToContinueText != null)
                holdToContinueText.gameObject.SetActive(false);
        
            var users = new List<InputUser>(InputUser.all); // Make a safe copy

            foreach (var user in users)
            {
                user.UnpairDevicesAndRemoveUser();
            }

            Debug.Log("Cleared all previous InputUsers.");
        }
    
        void Start()
        {
            // Clear previous users/devices
            var users = new List<InputUser>(InputUser.all);
            foreach (var user in users)
                user.UnpairDevicesAndRemoveUser();

            // After clearing old users...
            var p1Device = PlayerSelectionManager.Instance.player1Selection.Device;
            var p2Device = PlayerSelectionManager.Instance.player2Selection.Device;

            _p1Controls = new Player_1_Controls();
            _p2Controls = new Player_2_Controls();

            _p1Controls.devices = new[] { p1Device };
            _p2Controls.devices = new[] { p2Device };

            _p1Controls.Player_1.Enable();
            _p2Controls.Player_2.Enable();

            player1Entry.Initialize(0, _p1Controls.Player_1.Move, _p1Controls.Player_1.Jump);
            player2Entry.Initialize(1, _p2Controls.Player_2.Move, _p2Controls.Player_2.Jump);
        }


        private void Update()
        {
            if (!BothReady()) return;

            if (_p1Controls.Player_1.Select.IsPressed())
                _holdTimers[0] += Time.deltaTime;
            else
                _holdTimers[0] = 0f;

            if (_holdTimers[0] >= holdDuration && _holdTimers[1] >= holdDuration)
            {
                //Debug.Log("Returning to title screen.");
                StartManager.SkipToMenu = false;
                StartManager.AntSelected = false;
                SceneManager.LoadScene("Title_Screen");
            }
        }


        public void RegisterName(int playerIndex, string playerName)
        {
            _playerNames[playerIndex] = playerName;
            _playerReady[playerIndex] = true;

            //Debug.Log($"Player {playerIndex + 1} name set to: {playerName}");

            if (BothReady())
            {
                AddFinalScore();
                HighscoreManager.Instance.SaveScores();

                // Update UI
                var display = FindFirstObjectByType<HighscoreDisplay>();
                if (display != null)
                    display.SendMessage("DisplayScores");

                if (holdToContinueText != null)
                    holdToContinueText.gameObject.SetActive(true);
            }

        }

    
        void AddFinalScore()
        {
            var p1 = GetPlayerName(0);
            var p2 = GetPlayerName(1);
            var time = GameOverData.SurvivedTime;

            HighscoreManager.Instance.AddScore(p1, p2, time);
        
            var display = FindFirstObjectByType<HighscoreDisplay>();
            if (display != null)
                display.DisplayScores();
        }


        private string GetPlayerName(int index)
        {
            return index >= 0 && index < _playerNames.Length ? _playerNames[index] : "----";
        }

        private bool BothReady() => _playerReady[0] && _playerReady[1];
    
        private void OnDestroy()
        {
            if (_p1Controls != null)
            {
                _p1Controls.Player_1.Disable();
                _p1Controls.Dispose();
            }

            if (_p2Controls != null)
            {
                _p2Controls.Player_2.Disable();
                _p2Controls.Dispose();
            }
        }

    }
}
