using Enemy;
using Player;
using UnityEngine;

namespace Environmental
{
    /// <summary>
    /// A terminal with two areas: a box where the player can hold interact to switch it off (once), and a
    /// larger capsule that keeps nearby enemies active. Enemies entering the capsule are switched on; enemies
    /// leaving it stand down (the escort manages its own terminal areas). Switching the terminal off removes the
    /// capsule, so every enemy it was powering stands down.
    /// </summary>
    public class TerminalController : HoldInteraction
    {
        [Header("Terminal Components")]
        public GameObject terminalOff;
        public GameObject terminalOn;
        public GameObject ePrompt;
        public bool disableEPrompt;
        [Tooltip("Starts in the active (red) state.")]
        public bool isOn = true;

        public AudioClip terminalAudioClip;

        private AudioSource _terminalAudio;
        private CapsuleCollider2D _aggroArea;
        private BoxCollider2D _promptArea;
        private bool _used;

        protected override bool CanInteract => !_used;

        private void Start()
        {
            SetTerminalState(isOn);
            ShowPrompt(false);
            _terminalAudio = FindAudio("Terminal_Audio");
            _aggroArea = GetComponent<CapsuleCollider2D>();
            _promptArea = GetComponent<BoxCollider2D>();
        }

        protected override bool IsInRange(Collider2D player) => _promptArea == null || player.IsTouching(_promptArea);

        protected override void OnPlayerNearbyChanged(bool nearby) => ShowPrompt(nearby && !_used);

        protected override void OnHoldComplete()
        {
            _used = true;
            PlayerVariables.IsBarrierPlanning = true; // the player's "use" animation
            if (_terminalAudio != null) _terminalAudio.PlayOneShot(terminalAudioClip);
            isOn = !isOn;
            SetTerminalState(isOn);
            ShowPrompt(false);
            if (_aggroArea != null) _aggroArea.enabled = false;
        }

        protected override void OnTriggerEnter2D(Collider2D other)
        {
            base.OnTriggerEnter2D(other);
            if (_used || !other.CompareTag("Enemy") || _aggroArea == null || !other.IsTouching(_aggroArea)) return;
            if (other.TryGetComponent(out EnemyController enemy)) enemy.SetAggro(true);
        }

        protected override void OnTriggerExit2D(Collider2D other)
        {
            base.OnTriggerExit2D(other);
            if (!other.CompareTag("Enemy") || !other.TryGetComponent(out EnemyController enemy)) return;
            if (enemy is EscortEnemyBehavior) return;
            enemy.SetAggro(false);
            enemy.HandleNeutralState();
        }

        private void SetTerminalState(bool on)
        {
            if (terminalOff) terminalOff.SetActive(!on);
            if (terminalOn) terminalOn.SetActive(on);
        }

        private void ShowPrompt(bool show)
        {
            if (ePrompt == null || disableEPrompt) return;
            ePrompt.SetActive(show);
        }
    }
}
