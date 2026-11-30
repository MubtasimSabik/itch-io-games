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

        public event Action<DamageInfo> Hurt;

        /// <summary>Root of the character this hurtbox belongs to, used to stop self-hits.</summary>
        public Transform Owner => transform;

        private void Awake()
        {
            receiver = GetComponent<IHitReceiver>();
        }

        public void Receive(in DamageInfo info)
        {
            receiver?.ReceiveHit(info);
            Hurt?.Invoke(info);
        }
    }
}
