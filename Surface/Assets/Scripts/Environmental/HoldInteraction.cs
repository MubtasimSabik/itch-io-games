using Managers;
using UnityEngine;

namespace Environmental
{
    /// <summary>
    /// "Stand here and hold interact" for levers and terminals: tracks whether the player is in range, fills
    /// the hold timer while interact is held (showing the spinner), and calls OnHoldComplete when it is full.
    /// Letting go or walking away resets the timer.
    /// </summary>
    public abstract class HoldInteraction : MonoBehaviour
    {
        public GameObject showSpinner;
        [Tooltip("How long interact has to be held (seconds).")]
        public float holdDuration = 1f;

        protected bool PlayerNearby { get; private set; }
        private float _holdTimer;

        /// <summary>False when the interaction is used up or not available right now.</summary>
        protected virtual bool CanInteract => true;

        protected abstract void OnHoldComplete();

        /// <summary>Whether this player collider counts as being in range (terminals use a smaller box).</summary>
        protected virtual bool IsInRange(Collider2D player) => true;

        protected virtual void OnPlayerNearbyChanged(bool nearby) { }

        protected virtual void Update()
        {
            if (!PlayerNearby || !CanInteract) return;

            if (GameInput.Player.Action.IsPressed())
            {
                ShowSpinner(true);
                _holdTimer += Time.deltaTime;
                if (_holdTimer >= holdDuration)
                {
                    ResetHold();
                    OnHoldComplete();
                }
            }
            else
            {
                ResetHold();
            }
        }

        protected virtual void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player") || !CanInteract || !IsInRange(other)) return;
            PlayerNearby = true;
            OnPlayerNearbyChanged(true);
        }

        protected virtual void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            PlayerNearby = false;
            ResetHold();
            OnPlayerNearbyChanged(false);
        }

        protected void ResetHold()
        {
            ShowSpinner(false);
            _holdTimer = 0f;
        }

        private void ShowSpinner(bool show)
        {
            if (showSpinner != null) showSpinner.SetActive(show);
        }

        protected AudioSource FindAudio(string childName)
        {
            var child = transform.Find(childName);
            return child != null ? child.GetComponent<AudioSource>() : null;
        }
    }

    /// <summary>A hold interaction drawn as a lever: one child object for "off" and one for "on".</summary>
    public abstract class LeverBase : HoldInteraction
    {
        [Header("Lever Components")]
        public GameObject leverOff;
        public GameObject leverOn;

        protected virtual void Start() => SetLeverState(false);

        protected void SetLeverState(bool on)
        {
            if (leverOff) leverOff.SetActive(!on);
            if (leverOn) leverOn.SetActive(on);
        }
    }
}
