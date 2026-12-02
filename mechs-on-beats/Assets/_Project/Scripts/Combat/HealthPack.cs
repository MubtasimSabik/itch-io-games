using NeonRhythmBrawl.Player;
using UnityEngine;

namespace NeonRhythmBrawl.Combat
{
    /// <summary>
    /// A dropped health pack (Cyberpunk kit Pickup_Health). Pops out of the dead robot, falls to the floor (raycast,
    /// no Rigidbody), then spins and bobs until the player walks into its trigger: heals and goes back to the pool.
    /// Blinks for its last seconds and vanishes if ignored. Pooled by <see cref="HealthPackSpawner"/>.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class HealthPack : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private float restHeight = 0.35f;
        [SerializeField] private float spinSpeed = 90f;
        [SerializeField] private float bobHeight = 0.08f;
        [SerializeField] private float bobSpeed = 3f;
        [SerializeField] private float gravity = 22f;

        private HealthPackSpawner owner;
        private Vector3 velocity;
        private bool landed;
        private float groundY;
        private float expiresAt;
        private float blinkFrom;
        private Renderer[] renderers;

        public bool IsActive => gameObject.activeSelf;
        /// <summary>Also fills the player's stamina when picked up (Stage 4's packs between levels). Reset on every launch.</summary>
        public bool RefillsStamina { get; set; }

        private void Awake()
        {
            GetComponent<SphereCollider>().isTrigger = true;
            renderers = GetComponentsInChildren<Renderer>(true);
            gameObject.SetActive(false);
        }

        public void Launch(HealthPackSpawner spawner, Vector3 position, Vector3 launchVelocity, float lifetime, float blinkTime)
        {
            owner = spawner;
            RefillsStamina = false;
            transform.position = position;
            velocity = launchVelocity;
            landed = false;
            expiresAt = Time.time + lifetime;
            blinkFrom = expiresAt - blinkTime;
            SetVisible(true);
            gameObject.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!landed)
            {
                velocity.y -= gravity * dt;
                Vector3 step = velocity * dt;
                if (velocity.y < 0f && Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit,
                        -step.y + restHeight, owner.Ground, QueryTriggerInteraction.Ignore))
                {
                    landed = true;
                    groundY = hit.point.y + restHeight;
                    transform.position = new Vector3(transform.position.x + step.x, groundY, transform.position.z);
                }
                else
                {
                    transform.position += step;
                    if (transform.position.y < -20f) Release();
                }
            }
            else
            {
                var p = transform.position;
                p.y = groundY + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
                transform.position = p;
            }
            if (visual != null) visual.Rotate(0f, spinSpeed * dt, 0f, Space.World);

            if (Time.time >= expiresAt) Release();
            else if (Time.time >= blinkFrom) SetVisible(Mathf.Repeat(Time.time * 8f, 1f) > 0.35f);
        }

        private void OnTriggerEnter(Collider other)
        {
            var body = other.attachedRigidbody;
            if (body == null || !body.TryGetComponent(out PlayerController player)) return;
            if (player.Health == null || player.Health.IsDead) return;
            owner.OnCollected(this, player.Health);
            if (RefillsStamina && player.Stamina != null) player.Stamina.Refill();
            Release();
        }

        private void SetVisible(bool on)
        {
            foreach (var r in renderers) r.enabled = on;
        }

        public void Release() => gameObject.SetActive(false);
    }
}
