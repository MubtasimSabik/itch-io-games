using NeonRhythmBrawl.Player;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>A pit trigger: a player who falls in is put back at the respawn point, no health lost.</summary>
    [RequireComponent(typeof(Collider))]
    public class FallRespawn : MonoBehaviour
    {
        [SerializeField] private Transform respawnPoint;

        /// <summary>The player fell in and was put back (the tutorial teaches the running jump after a miss).</summary>
        public event System.Action Respawned;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            var body = other.attachedRigidbody;
            if (body == null || !body.TryGetComponent(out PlayerController player) || respawnPoint == null) return;
            player.Body.position = respawnPoint.position;
            player.transform.position = respawnPoint.position;
            player.Body.linearVelocity = Vector3.zero;
            Respawned?.Invoke();
        }
    }
}
