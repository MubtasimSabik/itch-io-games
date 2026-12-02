using NeonRhythmBrawl.Combat;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// A health pack placed in the level by hand (an optional reward ledge, the pick-me-up before a boss). On start it
    /// takes a pack from the scene's <see cref="HealthPackSpawner"/> pool and sets it down here; placed packs never
    /// expire. Draws a gizmo so it can be positioned in the editor. Under an object switched off at load, it appears
    /// when that object is switched on (Stage 4's steps).
    /// </summary>
    public class PlacedHealthPack : MonoBehaviour
    {
        [Tooltip("Picking it up also fills stamina completely (developer 2026-12-02: Stage 4's packs between levels).")]
        [SerializeField] private bool refillsStamina;

        private void Start()
        {
            var spawner = FindFirstObjectByType<HealthPackSpawner>();
            if (spawner == null)
            {
                Debug.LogWarning("[PlacedHealthPack] No HealthPackSpawner in the scene (NRB/Add Scene FX adds one).");
                return;
            }
            // away = 0: it pops straight up a little and settles on the ground below this point.
            var pack = spawner.Spawn(transform.position, 0f, float.PositiveInfinity, 0f);
            if (pack == null)
                Debug.LogWarning("[PlacedHealthPack] The HealthPackSpawner pool is empty; raise its pool size.");
            else pack.RefillsStamina = refillsStamina;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.8f);
            Gizmos.DrawWireCube(transform.position, new Vector3(0.6f, 0.6f, 0.6f));
        }
    }
}
