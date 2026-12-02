using NeonRhythmBrawl.Combat;
using NeonRhythmBrawl.Core;
using NeonRhythmBrawl.FX;
using UnityEngine;

namespace NeonRhythmBrawl.Level
{
    /// <summary>
    /// The tutorial's punching bag. Takes every hit (sparks, sound, hit-stop all fire) but never breaks until the
    /// tutorial makes it <see cref="Breakable"/> (or calls <see cref="Break(float)"/>); then it bursts: bands, cap and
    /// leather chunks fly off and bounce (<see cref="BreakDebris"/>), the chain whips and keeps hanging, with a hit-stop,
    /// screen shake and a crunch. Swings like a pendulum from its pivot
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

        [Header("Break")]
        [Tooltip("What the pieces land on. Empty = the Ground and OneWay layers.")]
        [SerializeField] private LayerMask debrisGround;
        [SerializeField] private int chunkCount = 8;
        [SerializeField] private Vector2 chunkSize = new Vector2(0.22f, 0.4f);
        [Tooltip("Small torn bits.")]
        [SerializeField] private int bitCount = 18;
        [SerializeField] private Vector2 bitSize = new Vector2(0.06f, 0.13f);
        [Tooltip("Sideways speed range, mostly away from the hit.")]
        [SerializeField] private Vector2 burstSpeed = new Vector2(2.5f, 8f);
        [SerializeField] private Vector2 burstLift = new Vector2(3f, 9f);
        [SerializeField] private float debrisGravity = 22f;
        [SerializeField, Range(0f, 1f)] private float debrisBounce = 0.35f;
        [SerializeField] private float debrisRestTime = 1.6f;
        [SerializeField] private float debrisShrinkTime = 0.6f;
        [Tooltip("How hard the empty chain whips around.")]
        [SerializeField] private float chainKick = 260f;
        [SerializeField] private float breakHitStop = 0.14f;
        [SerializeField, Range(0f, 1f)] private float breakShake = 0.65f;
        [SerializeField] private AudioClip[] breakSounds;
        [SerializeField, Range(0f, 1f)] private float breakVolume = 0.9f;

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
            if (Breakable && info.Finisher) Break(Mathf.Sign(info.Knockback.x));
            return HitResult.Hit;
        }

        public void Lift() => targetY = baseY + liftHeight;
        public void Lower() => targetY = baseY;

        public void Break() => Break(0f);

        /// <summary>Gone without a burst (debug skips past the bag lessons).</summary>
        public void Remove()
        {
            Broken = true;
            pivot.gameObject.SetActive(false);
        }

        /// <param name="away">Direction the hit came from (-1/1, 0 = both ways): most pieces fly that way.</param>
        public void Break(float away)
        {
            if (Broken) return;
            Broken = true;

            var debris = new GameObject("BagDebris").AddComponent<BreakDebris>();
            int mask = debrisGround.value != 0 ? debrisGround.value : LayerMask.GetMask("Ground", "OneWay");
            debris.Setup(mask, debrisGravity, debrisBounce, debrisRestTime, debrisShrinkTime);

            // The biggest renderer is the leather body: it becomes chunks; the rest (bands, cap) fly off whole.
            var renderers = GetComponentsInChildren<MeshRenderer>();
            MeshRenderer body = null;
            foreach (var r in renderers)
                if (body == null || r.bounds.size.sqrMagnitude > body.bounds.size.sqrMagnitude) body = r;
            foreach (var r in renderers)
                if (r != body) debris.Add(r.transform, BurstVelocity(away), Random.insideUnitSphere * 720f);

            if (body != null)
            {
                var mesh = body.GetComponent<MeshFilter>().sharedMesh;
                var bounds = body.bounds;
                for (int i = 0; i < chunkCount + bitCount; i++)
                {
                    bool chunk = i < chunkCount;
                    float size = chunk ? Random.Range(chunkSize.x, chunkSize.y) : Random.Range(bitSize.x, bitSize.y);
                    var piece = new GameObject(chunk ? "Chunk" : "Bit", typeof(MeshFilter), typeof(MeshRenderer));
                    piece.GetComponent<MeshFilter>().sharedMesh = mesh;
                    piece.GetComponent<MeshRenderer>().sharedMaterial = body.sharedMaterial;
                    var t = piece.transform;
                    t.position = bounds.center + Vector3.Scale(Random.insideUnitSphere, bounds.extents * 0.8f);
                    t.rotation = Random.rotation;
                    // Squashed lumps rather than mini bags.
                    t.localScale = new Vector3(size, size * Random.Range(0.4f, 0.7f), size * Random.Range(0.7f, 1f));
                    debris.Add(t, BurstVelocity(away) * (chunk ? 1f : 1.2f), Random.insideUnitSphere * 900f);
                }
                body.enabled = false;
            }

            // No more hits; the chain stays up and whips round from the blow.
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
            if (TryGetComponent(out Hurtbox hurtbox)) hurtbox.enabled = false;
            angularVelocity += (away != 0f ? away : 1f) * chainKick;

            if (HitStop.Instance != null) HitStop.Instance.Request(breakHitStop);
            if (ScreenShake.Instance != null) ScreenShake.Instance.AddTrauma(breakShake);
            if (breakSounds != null)
                foreach (var clip in breakSounds)
                    if (clip != null) AudioSource.PlayClipAtPoint(clip, Camera.main != null ? Camera.main.transform.position : transform.position,
                        breakVolume * GameSettings.FxVolume);

            BrokenEvent?.Invoke(this);
        }

        private Vector3 BurstVelocity(float away)
        {
            float dir = away == 0f ? (Random.value < 0.5f ? -1f : 1f) : (Random.value < 0.8f ? away : -away);
            return new Vector3(dir * Random.Range(burstSpeed.x, burstSpeed.y), Random.Range(burstLift.x, burstLift.y),
                Random.Range(-1f, 1f));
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
