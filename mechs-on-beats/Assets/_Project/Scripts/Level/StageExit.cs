using NeonRhythmBrawl.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// Trigger that takes the player to the next stage scene (the tutorial's drop into Stage 1). The next scene
    /// starts the player at full health. Warns instead of failing if that scene isn't built yet.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class StageExit : MonoBehaviour
    {
        [SerializeField] private string nextScene = "Stage1";

        private bool used;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (used) return;
            var body = other.attachedRigidbody;
            if (body == null || !body.TryGetComponent(out PlayerController _)) return;
            if (!Application.CanStreamedLevelBeLoaded(nextScene))
            {
                Debug.LogWarning($"[StageExit] Scene '{nextScene}' isn't in the build yet.");
                // Hold the player here instead of letting him fall forever until the next stage exists.
                used = true;
                body.linearVelocity = Vector3.zero;
                body.isKinematic = true;
                return;
            }
            used = true;
            Core.SongStarter.GestureAlreadyHappened = true; // keep the music starting straight away
            SceneManager.LoadScene(nextScene);
        }
    }
}
