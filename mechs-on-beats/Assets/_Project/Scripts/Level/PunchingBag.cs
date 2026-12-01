using NeonRhythmBrawl.Combat;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// The tutorial's punching bag. Takes every hit (sparks, sound, hit-stop all fire) but never breaks until the
    /// tutorial makes it <see cref="Breakable"/>; then a finisher destroys it. Swings like a pendulum from its pivot
    /// when hit, and can be hoisted up (for the air-attack lesson) and lowered again. Lives on the bag body, which
    /// hangs from a pivot transform (the rope's top).
    /// </summary>
    [RequireComponent(typeof(Hurtbox))]
    public class PunchingBag : MonoBehaviour, IHitReceiver
    {
        [Tooltip("The rope's top: the bag swings around it and lifting moves it up.")]
        [SerializeField] private Transform pivot;
        [SerializeField] private float swingPerKnockback = 4f;
        [SerializeField] private float maxSwing = 35f;
        [SerializeField] private float swingStiffness = 30f;
        [SerializeField] private float swingDamping = 3f;
        [Tooltip("How far up Lift() hoists the bag.")]
        [SerializeField] private float liftHeight = 2.2f;
        [SerializeField] private float liftSpeed = 3f;

        private float angle;
        private float angularVelocity;
        private float baseY;
        private float targetY;

        /// <summary>Set by the tutorial for the final bag lesson: the next finisher destroys it.</summary>
        public bool Breakable { get; set; }
        public bool Broken { get; private set; }
        public event System.Action<PunchingBag> BrokenEvent;
        public event System.Action<DamageInfo> Hit;

        private void Awake()
        {
            if (pivot == null) pivot = transform.parent;
            baseY = targetY = pivot.localPosition.y;
        }

        public HitResult ReceiveHit(in DamageInfo info)
        {
            // Push the swing away from the hit: +Z rotation moves the hanging bag towards +X.
            angularVelocity += info.Knockback.x * swingPerKnockback * 10f;
            Hit?.Invoke(info);
            if (Breakable && info.Finisher) Break();
            return HitResult.Hit;
        }

        public void Lift() => targetY = baseY + liftHeight;
        public void Lower() => targetY = baseY;

        public void Break()
        {
            if (Broken) return;
            Broken = true;
            BrokenEvent?.Invoke(this);
            pivot.gameObject.SetActive(false);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            // Damped spring back to hanging straight.
            angularVelocity += (-angle * swingStiffness - angularVelocity * swingDamping) * dt;
            angle = Mathf.Clamp(angle + angularVelocity * dt, -maxSwing, maxSwing);
            pivot.localRotation = Quaternion.Euler(0f, 0f, angle);

            var p = pivot.localPosition;
            p.y = Mathf.MoveTowards(p.y, targetY, liftSpeed * dt);
            pivot.localPosition = p;
        }
    }
}
