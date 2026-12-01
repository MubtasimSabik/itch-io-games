using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// Trauma-based camera shake: hits add trauma, offset grows with trauma² (small hits stay subtle,
    /// big ones kick) and decays in unscaled time so it keeps moving during hit-stop.
    /// CameraFollow adds <see cref="Offset"/> on top of its own position.
    /// </summary>
    public class ScreenShake : MonoBehaviour
    {
        public static ScreenShake Instance { get; private set; }

        [SerializeField] private float maxOffset = 0.35f;
        [SerializeField] private float maxRoll = 1.5f;
        [SerializeField] private float frequency = 22f;
        [Tooltip("Trauma lost per second.")]
        [SerializeField] private float decay = 2.2f;

        private float trauma;
        private float seed;

        public Vector3 Offset { get; private set; }
        public float Roll { get; private set; }

        private void Awake()
        {
            Instance = this;
            seed = Random.value * 100f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void AddTrauma(float amount)
        {
            if (!(amount > 0f)) return; // NaN trauma would never decay and leave the camera at NaN for good
            trauma = Mathf.Clamp01(trauma + amount);
        }

        private void Update()
        {
            trauma = Mathf.Max(0f, trauma - decay * Time.unscaledDeltaTime);
            float shake = trauma * trauma;
            float t = Time.unscaledTime * frequency;
            Offset = new Vector3(
                (Mathf.PerlinNoise(seed, t) * 2f - 1f) * maxOffset * shake,
                (Mathf.PerlinNoise(seed + 1f, t) * 2f - 1f) * maxOffset * shake,
                0f);
            Roll = (Mathf.PerlinNoise(seed + 2f, t) * 2f - 1f) * maxRoll * shake;
        }
    }
}
