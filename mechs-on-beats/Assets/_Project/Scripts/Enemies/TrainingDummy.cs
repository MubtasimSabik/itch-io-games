using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Enemies
{
    /// <summary>
    /// Punching bag for tuning hit feel before real enemies exist: takes knockback, shows HP and the last
    /// hit above its head (F1), refills when emptied, and drifts back to its post.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Hurtbox))]
    public class TrainingDummy : MonoBehaviour, IHitReceiver, IDebugStateSource
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float returnDelay = 1.5f;
        [SerializeField] private float returnSpeed = 3f;
        [SerializeField] private float gravity = 40f;

        private Rigidbody body;
        private float health;
        private float home;
        private float lastHitTime = float.NegativeInfinity;
        private string label = "Dummy";

        public string DebugStateName => label;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            health = maxHealth;
            home = transform.position.x;
            UpdateLabel(0f, false);
        }

        public HitResult ReceiveHit(in DamageInfo info)
        {
            health -= info.Damage;
            if (health <= 0f) health = maxHealth;
            body.linearVelocity = new Vector3(info.Knockback.x, info.Knockback.y, 0f);
            lastHitTime = Time.time;
            UpdateLabel(info.Damage, info.OnBeat);
            return HitResult.Hit;
        }

        private void FixedUpdate()
        {
            var v = body.linearVelocity;
            v.y -= gravity * Time.fixedDeltaTime;

            // Friction-like settle, then walk back home so the next combo has a target where you left it.
            v.x = Mathf.MoveTowards(v.x, 0f, 12f * Time.fixedDeltaTime);
            if (Time.time - lastHitTime > returnDelay)
                v.x = Mathf.Clamp(home - body.position.x, -1f, 1f) * returnSpeed;

            body.linearVelocity = v;
        }

        // Debug label only; allocation on hit is fine.
        private void UpdateLabel(float lastDamage, bool onBeat)
        {
            label = lastDamage > 0f
                ? $"HP {health:0}  -{lastDamage:0}{(onBeat ? " ON BEAT" : "")}"
                : $"HP {health:0}";
        }
    }
}
