using System.Collections.Generic;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Animation
{
    /// <summary>
    /// "FSM drives, Animator displays." Cross-fades to the Animator state named like the FSM state
    /// whenever the FSM changes. The Animator controller has no transitions or parameters of its own.
    /// Also owns "stance straighten": an IK pass that raises the hips back toward standing height while
    /// pinning the feet where the clip put them, so deep-lunge clips crouch less without touching the
    /// upper-body swing.
    /// </summary>
    public class AnimationDriver : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [Tooltip("Default blend time between states, seconds.")]
        [SerializeField] private float crossFade = 0.08f;
        [Tooltip("How fast the stance blend follows its target, per second.")]
        [SerializeField] private float stanceBlendSpeed = 12f;
        [Tooltip("Hips are never raised more than this, metres, so the legs can always still reach the feet.")]
        [SerializeField] private float maxHipRaise = 0.35f;
        [Tooltip("How fast the upper-body layer fades in/out, weight per second.")]
        [SerializeField] private float upperLayerBlendSpeed = 20f;

        private const int UpperLayer = 1;
        private float upperWeightTarget;

        // Keyed by name, not state object: one state can show several names (Attack1..3).
        // State names are cached strings, so lookups stay allocation-free after the first visit.
        private readonly Dictionary<string, int> hashes = new Dictionary<string, int>();
        private readonly HashSet<int> missingWarned = new HashSet<int>();

        private float stanceTarget;
        private float stance;
        // Hip height above the feet while standing idle, measured live so it matches the rig and scale.
        private float standingHipHeight;
        private bool inIdle;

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

        /// <summary>0 = clip as authored, 1 = hips back at idle standing height (feet stay planted).</summary>
        public void SetStanceStraighten(float amount) => stanceTarget = Mathf.Clamp01(amount);

        private void Update()
        {
            stance = Mathf.MoveTowards(stance, stanceTarget, stanceBlendSpeed * Time.deltaTime);

            if (animator.layerCount > UpperLayer)
            {
                float w = animator.GetLayerWeight(UpperLayer);
                if (!Mathf.Approximately(w, upperWeightTarget))
                    animator.SetLayerWeight(UpperLayer, Mathf.MoveTowards(w, upperWeightTarget, upperLayerBlendSpeed * Time.deltaTime));
            }
        }

        // Requires IK Pass on the base layer (AnimatorBuilder turns it on).
        private void OnAnimatorIK(int layerIndex)
        {
            Vector3 left = animator.GetIKPosition(AvatarIKGoal.LeftFoot);
            Vector3 right = animator.GetIKPosition(AvatarIKGoal.RightFoot);
            Vector3 body = animator.bodyPosition;
            float hipHeight = body.y - Mathf.Min(left.y, right.y);

            if (inIdle) standingHipHeight = standingHipHeight <= 0f ? hipHeight : Mathf.Lerp(standingHipHeight, hipHeight, 0.1f);
            if (stance <= 0.001f || standingHipHeight <= 0f) return;

            float drop = standingHipHeight - hipHeight;
            if (drop <= 0f) return;
            float raise = Mathf.Min(drop * stance, maxHipRaise);

            Quaternion leftRot = animator.GetIKRotation(AvatarIKGoal.LeftFoot);
            Quaternion rightRot = animator.GetIKRotation(AvatarIKGoal.RightFoot);
            animator.bodyPosition = body + Vector3.up * raise;
            PinFoot(AvatarIKGoal.LeftFoot, left, leftRot);
            PinFoot(AvatarIKGoal.RightFoot, right, rightRot);
        }

        private void PinFoot(AvatarIKGoal goal, Vector3 position, Quaternion rotation)
        {
            animator.SetIKPositionWeight(goal, 1f);
            animator.SetIKRotationWeight(goal, 1f);
            animator.SetIKPosition(goal, position);
            animator.SetIKRotation(goal, rotation);
        }

        public void HandleStateChanged(IState from, IState to)
        {
            string stateName = to.Name;
            inIdle = to.Name == "Idle";
            if (!hashes.TryGetValue(stateName, out int hash))
            {
                hash = Animator.StringToHash(stateName);
                hashes[stateName] = hash;
            }
            Play(hash, crossFade);

            // A state that also exists on the upper-body layer plays its arms from there (air punches over
            // a tucked-legs pose). Everything else fades the layer out.
            if (animator.layerCount > UpperLayer && animator.HasState(UpperLayer, hash))
            {
                animator.CrossFadeInFixedTime(hash, crossFade * 0.5f, UpperLayer, 0f);
                animator.SetLayerWeight(UpperLayer, 1f); // snap in so the punch starts on its first frame
                upperWeightTarget = 1f;
            }
            else
            {
                upperWeightTarget = 0f;
            }
        }

        /// <summary>Sets a float parameter if the controller has it (mech controllers use "WindupSpeed").</summary>
        public void SetFloat(int parameterHash, float value)
        {
            if (animator == null) return;
            for (int i = 0; i < animator.parameterCount; i++)
            {
                if (animator.GetParameter(i).nameHash != parameterHash) continue;
                animator.SetFloat(parameterHash, value);
                return;
            }
        }

        /// <summary>
        /// Starts a state part-way through (normalized 0..1), e.g. an enemy punch resuming from its wind-up
        /// pose. The blend here is a fraction of the state's length, as Animator.CrossFade expects.
        /// </summary>
        public void PlayAt(int stateHash, float normalizedBlend, float normalizedTime)
        {
            if (animator == null || !animator.HasState(0, stateHash)) return;
            animator.CrossFade(stateHash, normalizedBlend, 0, normalizedTime);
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
