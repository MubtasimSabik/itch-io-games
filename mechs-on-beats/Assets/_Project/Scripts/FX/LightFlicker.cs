using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// Fire-like flicker for a light (the foundry's furnace glow): intensity wanders around its starting value on
    /// smooth noise, each light out of step with the others. No allocations.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class LightFlicker : MonoBehaviour
    {
        [Tooltip("How far the intensity strays from its starting value (0.35 = ±35%).")]
        [SerializeField, Range(0f, 1f)] private float amount = 0.35f;
        [Tooltip("Flicker speed (noise cycles per second).")]
        [SerializeField] private float speed = 2.2f;

        private Light target;
        private float baseIntensity;
        private float seed;

        private void Awake()
        {
            target = GetComponent<Light>();
            baseIntensity = target.intensity;
            seed = Random.value * 100f;
        }

        private void Update()
        {
            // Two octaves: a slow swell plus a quicker crackle.
            float t = Time.time * speed + seed;
            float n = Mathf.PerlinNoise(t, seed) * 0.7f + Mathf.PerlinNoise(t * 3.1f, seed + 7f) * 0.3f;
            target.intensity = baseIntensity * (1f + amount * (n * 2f - 1f));
        }
    }
}
