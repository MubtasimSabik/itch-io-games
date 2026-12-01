using System;
using UnityEngine;

namespace NeonRhythmBrawl.Combat
{
    /// <summary>
    /// The collider that can be hit. Lives on the character root next to its collider and forwards hits
    /// to the owner's <see cref="IHitReceiver"/>; FX like HitFlash listen to <see cref="Hurt"/>.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Hurtbox : MonoBehaviour
    {
        private IHitReceiver receiver;

        /// <summary>Live hurtboxes, for the debug view.</summary>
        public static readonly System.Collections.Generic.List<Hurtbox> All = new System.Collections.Generic.List<Hurtbox>();
        public Collider Collider { get; private set; }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public event Action<DamageInfo> Hurt;
        /// <summary>Hit was blocked or parried (FX can show a guard spark instead of a damage flash).</summary>
        public event Action<DamageInfo, HitResult> Guarded;

        /// <summary>Root of the character this hurtbox belongs to, used to stop self-hits.</summary>
        public Transform Owner => transform;

        /// <summary>Set during i-frames, death and get-up. Hitboxes skip it entirely (no damage, no hit-stop).</summary>
        public bool Invulnerable { get; set; }

        private void Awake()
        {
            receiver = GetComponent<IHitReceiver>();
            Collider = GetComponent<Collider>();
        }

        public HitResult Receive(in DamageInfo info)
        {
            var result = receiver != null ? receiver.ReceiveHit(info) : HitResult.Hit;
            if (result == HitResult.Hit) Hurt?.Invoke(info);
            else Guarded?.Invoke(info, result);
            return result;
        }
    }
}
