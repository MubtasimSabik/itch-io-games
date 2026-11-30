using System.Collections.Generic;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Animation
{
    /// <summary>
    /// "FSM drives, Animator displays." Cross-fades to the Animator state named like the FSM state
    /// whenever the FSM changes. The Animator controller has no transitions or parameters of its own.
    /// </summary>
    public class AnimationDriver : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [Tooltip("Default blend time between states, seconds.")]
        [SerializeField] private float crossFade = 0.08f;

        // Hashing once per state object keeps transitions allocation-free after the first visit.
        private readonly Dictionary<IState, int> hashes = new Dictionary<IState, int>();
        private readonly HashSet<int> missingWarned = new HashSet<int>();

        public Animator Animator => animator;

        private void Reset()
        {
            animator = GetComponent<Animator>();
        }

        private void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
            // Physics owns position; clips are in-place.
            animator.applyRootMotion = false;
        }

        public void HandleStateChanged(IState from, IState to)
        {
            if (!hashes.TryGetValue(to, out int hash))
            {
                hash = Animator.StringToHash(to.Name);
                hashes[to] = hash;
            }
            Play(hash, crossFade);
        }

        /// <summary>For states that pick a clip themselves (e.g. combo steps).</summary>
        public void Play(int stateHash, float blend)
        {
            if (animator == null) return;
            if (!animator.HasState(0, stateHash))
            {
                if (missingWarned.Add(stateHash))
                    Debug.LogWarning($"[AnimationDriver] No animator state for hash {stateHash} on {name}. Run NRB/Build Animators?", this);
                return;
            }
            animator.CrossFadeInFixedTime(stateHash, blend, 0, 0f);
        }
    }
}
