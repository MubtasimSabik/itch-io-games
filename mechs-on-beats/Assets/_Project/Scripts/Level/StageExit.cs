using NeonRhythmBrawl.Player;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// Trigger that takes the player to the next stage scene (the tutorial's drop into Stage 1) through
    /// <see cref="SceneTransition"/>: fade to black, switch, fade in. <see cref="Preload"/> it a few seconds early
    /// (the tutorial does while Kruft walks to the drop) so the switch is instant. The next scene starts the player at
    /// full health. Warns and holds the player instead of failing if that scene isn't built yet.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class StageExit : MonoBehaviour
    {
        [SerializeField] private string nextScene = "Stage1";

        private bool used;

        public string NextScene => nextScene;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        /// <summary>Start loading the next scene in the background (held until the player reaches the trigger).</summary>
        public void Preload() => SceneTransition.Preload(nextScene);

        private void OnTriggerEnter(Collider other)
        {
            if (used) return;
            var body = other.attachedRigidbody;
            if (body == null || !body.TryGetComponent(out PlayerController _)) return;
            used = true;
            if (!Application.CanStreamedLevelBeLoaded(nextScene))
            {
                Debug.LogWarning($"[StageExit] Scene '{nextScene}' isn't in the build yet.");
                // Hold the player here instead of letting him fall forever until the next stage exists.
                // Freeze instead of going kinematic: the player controller keeps setting velocity every step, which
                // a kinematic body warns about each frame.
                body.linearVelocity = Vector3.zero;
                body.constraints = RigidbodyConstraints.FreezeAll;
                return;
            }
            SceneTransition.Go(nextScene);
        }
    }
}
