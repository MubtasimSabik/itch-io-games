using UnityEngine;

namespace NeonRhythmBrawl.FX
{
    /// <summary>
    /// One pooled scrap prop (circuit board / gear) knocked out of a robot. Flies ballistically (no Rigidbody:
    /// a raycast per frame finds the floor), lands lying flat, rests, then fades out through per-piece
    /// transparent material copies. Driven by <see cref="ScrapSpawner"/>, which owns the pool and ticks it.
    /// </summary>
    public class ScrapPiece : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer[] renderers;
        [Tooltip("Transparent copies of each renderer's materials, flattened in renderer/slot order.")]
        [SerializeField] private Material[] fadeMaterials;
        [Tooltip("Lying-flat rotation (thinnest axis up) applied on landing, before a random spin about Y.")]
        [SerializeField] private Vector3 restEuler;
        [Tooltip("Half the thickness when lying flat, so it rests on the floor rather than in it.")]
        [SerializeField] private float restHalfHeight = 0.03f;
        [Tooltip("This piece's size relative to the spawner's Scale (balances boards vs gears).")]
        [SerializeField] private float sizeMultiplier = 1f;

        private enum Phase { Idle, Flying, Resting, Fading }

        private Phase phase = Phase.Idle;
        private Vector3 velocity;
        private Vector3 spin;
        private float timer;
        private Material[][] opaqueSets;
        private Material[][] fadeSets;
        private Material[] fadeInstances;
        private Color[] fadeBaseColors;

        public bool IsIdle => phase == Phase.Idle;

        private void Awake()
        {
            // Own instances so every piece fades independently; made once, never per frame.
            opaqueSets = new Material[renderers.Length][];
            fadeSets = new Material[renderers.Length][];
            fadeInstances = new Material[fadeMaterials.Length];
            fadeBaseColors = new Color[fadeMaterials.Length];
            int k = 0;
            for (int r = 0; r < renderers.Length; r++)
            {
                opaqueSets[r] = renderers[r].sharedMaterials;
                fadeSets[r] = new Material[opaqueSets[r].Length];
                for (int m = 0; m < fadeSets[r].Length; m++, k++)
                {
                    fadeInstances[k] = new Material(fadeMaterials[k]);
                    fadeBaseColors[k] = fadeInstances[k].GetColor(BaseColorId);
                    fadeSets[r][m] = fadeInstances[k];
                }
            }
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (fadeInstances == null) return;
            foreach (var m in fadeInstances) if (m != null) Destroy(m);
        }

        public void Launch(Vector3 position, Vector3 launchVelocity, Vector3 angularVelocity, float scale)
        {
            transform.SetPositionAndRotation(position, Random.rotation);
            transform.localScale = Vector3.one * (scale * sizeMultiplier);
            velocity = launchVelocity;
            spin = angularVelocity;
            for (int r = 0; r < renderers.Length; r++) renderers[r].sharedMaterials = opaqueSets[r];
            phase = Phase.Flying;
            gameObject.SetActive(true);
        }

        /// <summary>Advances the piece; returns false once it has fully faded (back in the pool).</summary>
        public bool Tick(float dt, float gravity, LayerMask ground, float restTime, float fadeTime)
        {
            switch (phase)
            {
                case Phase.Flying:
                    velocity.y -= gravity * dt;
                    Vector3 from = transform.position;
                    Vector3 step = velocity * dt;
                    // Only falling pieces can land, so pieces launched from below a platform pass up through it.
                    if (velocity.y < 0f && Physics.Raycast(from, step.normalized, out RaycastHit hit,
                            step.magnitude + restHalfHeight * transform.localScale.y, ground, QueryTriggerInteraction.Ignore))
                    {
                        Land(hit.point, restTime);
                        return true;
                    }
                    transform.position = from + step;
                    transform.rotation = Quaternion.Euler(spin * dt) * transform.rotation;
                    // Safety net: never fall forever if something slipped past the floor.
                    if (transform.position.y < -20f) Release();
                    return phase != Phase.Idle;

                case Phase.Resting:
                    timer -= dt;
                    if (timer <= 0f)
                    {
                        for (int r = 0; r < renderers.Length; r++) renderers[r].sharedMaterials = fadeSets[r];
                        phase = Phase.Fading;
                        timer = fadeTime;
                    }
                    return true;

                case Phase.Fading:
                    timer -= dt;
                    float alpha = fadeTime > 0f ? Mathf.Clamp01(timer / fadeTime) : 0f;
                    for (int i = 0; i < fadeInstances.Length; i++)
                    {
                        var c = fadeBaseColors[i];
                        c.a = alpha;
                        fadeInstances[i].SetColor(BaseColorId, c);
                    }
                    if (timer <= 0f) Release();
                    return phase != Phase.Idle;
            }
            return false;
        }

        private void Land(Vector3 point, float restTime)
        {
            float yaw = Random.Range(0f, 360f);
            transform.SetPositionAndRotation(point + Vector3.up * (restHalfHeight * transform.localScale.y),
                Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(restEuler));
            phase = Phase.Resting;
            timer = restTime;
        }

        public void Release()
        {
            phase = Phase.Idle;
            gameObject.SetActive(false);
        }
    }
}
