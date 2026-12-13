using System.Collections.Generic;
using NeonRhythmBrawl.Core;
using UnityEngine;

namespace NeonRhythmBrawl.Animation
{
    /// <summary>
    /// "FSM drives, Animator displays." Cross-fades to the Animator state named like the FSM state
    /// whenever the FSM changes. The Animator controller has no transitions or parameters of its own.
    /// Also owns two IK helpers: "stance straighten" raises the hips back toward standing height while
    /// pinning the feet where the clip put them (deep-lunge clips crouch less), and "guard hands" places
    /// both fists in front of the face for the block, since no clip holds a proper two-handed guard.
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
        [Tooltip("How fast overlay layers (upper body, parry arms) fade in/out, weight per second.")]
        [SerializeField] private float upperLayerBlendSpeed = 20f;

        [Header("Guard hands (block)")]
        [Tooltip("Fists sit this far in front of the face, metres.")]
        [SerializeField] private float guardForward = 0.3f;
        [Tooltip("...this far below the head bone.")]
        [SerializeField] private float guardDrop = 0.1f;
        [Tooltip("...and this far either side of centre.")]
        [SerializeField] private float guardSpread = 0.1f;
        [SerializeField] private float guardBlendSpeed = 14f;

        private float guardTarget;
        private float guard;
        // Head position in body space, refreshed every frame so guard targets follow the rig and scale.
        private Vector3 headInBody;
        private bool hasHead;
        private Transform headBone;
        private Vector3 ikBodyPosition;
        private Quaternion ikBodyRotation;
        private bool hasIkBody;

        // Target weight per overlay layer (index 0 = base, always 1). Sized on Awake.
        private float[] layerTargets = new float[0];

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
            layerTargets = new float[animator.layerCount];
        }

        /// <summary>0 = clip as authored, 1 = hips back at idle standing height (feet stay planted).</summary>
        public void SetStanceStraighten(float amount) => stanceTarget = Mathf.Clamp01(amount);

        /// <summary>Raise both fists in front of the face (block), blended in/out.</summary>
        public void SetGuardHands(bool on) => guardTarget = on ? 1f : 0f;

        private void Update()
        {
            stance = Mathf.MoveTowards(stance, stanceTarget, stanceBlendSpeed * Time.deltaTime);
            guard = Mathf.MoveTowards(guard, guardTarget, guardBlendSpeed * Time.deltaTime);

            for (int layer = 1; layer < layerTargets.Length; layer++)
            {
                float w = animator.GetLayerWeight(layer);
                if (!Mathf.Approximately(w, layerTargets[layer]))
                    animator.SetLayerWeight(layer, Mathf.MoveTowards(w, layerTargets[layer], upperLayerBlendSpeed * Time.deltaTime));
            }
        }

        private void LateUpdate()
        {
            if (!animator.isHuman) return;
            // The rig never changes at runtime, so the bone lookup is done once.
            if (headBone == null) headBone = animator.GetBoneTransform(HumanBodyBones.Head);
            var head = headBone;
            if (head == null) return;
            if (!hasIkBody) return;
            // Body position/rotation may only be read inside the IK pass (outside it the web build warns every
            // frame and the values aren't reliable), so use the ones cached there this frame.
            headInBody = Quaternion.Inverse(ikBodyRotation) * (head.position - ikBodyPosition);
            hasHead = true;
        }

        // Requires IK Pass on the base layer (AnimatorBuilder / MechAnimatorBuilder turn it on).
        private void OnAnimatorIK(int layerIndex)
        {
            ApplyStance();
            ApplyGuardHands();
            ikBodyPosition = animator.bodyPosition;
            ikBodyRotation = animator.bodyRotation;
            hasIkBody = true;
        }

        private void ApplyGuardHands()
        {
            if (guard <= 0.001f || !hasHead) return;
            Quaternion body = animator.bodyRotation;
            Vector3 face = animator.bodyPosition + body * headInBody;
            Vector3 forward = body * Vector3.forward;
            Vector3 right = body * Vector3.right;
            Vector3 centre = face + forward * guardForward - Vector3.up * guardDrop;

            SetHand(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, centre - right * guardSpread, -right, forward);
            SetHand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, centre + right * guardSpread, right, forward);
        }

        private void SetHand(AvatarIKGoal goal, AvatarIKHint elbow, Vector3 position, Vector3 outward, Vector3 forward)
        {
            animator.SetIKPositionWeight(goal, guard);
            animator.SetIKPosition(goal, position);
            // Elbows down and slightly out, tucked like a boxer's.
            animator.SetIKHintPositionWeight(elbow, guard);
            animator.SetIKHintPosition(elbow, position - Vector3.up * 0.35f + outward * 0.12f - forward * 0.1f);
        }

        private void ApplyStance()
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
            if (raise < 0.01f) return; // tiny corrections flickered the legs between IK and FK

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

            // A state that also exists on an overlay layer plays that body part from there: air punches over
            // a tucked-legs pose (UpperBody), parry swings over idle legs (ParryArms). Other layers fade out.
            for (int layer = 1; layer < layerTargets.Length; layer++)
            {
                if (animator.HasState(layer, hash))
                {
                    animator.CrossFadeInFixedTime(hash, crossFade * 0.5f, layer, 0f);
                    animator.SetLayerWeight(layer, 1f); // snap in so the move starts on its first frame
                    layerTargets[layer] = 1f;
                }
                else
                {
                    layerTargets[layer] = 0f;
                }
            }
        }

        /// <summary>Sets a float parameter if the controller has it (mech controllers use "WindupSpeed").</summary>
        public void SetFloat(int parameterHash, float value)
        {
            if (animator == null) return;
            if (animator.isInitialized)
            {
                if (parametersOf != animator.runtimeAnimatorController) CacheParameters();
                if (parameterHashes.Contains(parameterHash)) animator.SetFloat(parameterHash, value);
                return;
            }
            for (int i = 0; i < animator.parameterCount; i++)
            {
                if (animator.GetParameter(i).nameHash != parameterHash) continue;
                animator.SetFloat(parameterHash, value);
                return;
            }
        }

        // Animator.GetParameter copies the whole parameter array on every call, and approaching enemies set their
        // locomotion speed every frame, so the controller's parameter names are looked up once per controller.
        private readonly HashSet<int> parameterHashes = new HashSet<int>();
        private RuntimeAnimatorController parametersOf;

        private void CacheParameters()
        {
            parameterHashes.Clear();
            parametersOf = animator.runtimeAnimatorController;
            foreach (var parameter in animator.parameters) parameterHashes.Add(parameter.nameHash);
        }

        /// <summary>
        /// Starts a state part-way through (normalized 0..1), e.g. an enemy punch resuming from its wind-up
        /// pose. The blend here is a fraction of the state's length, as Animator.CrossFade expects.
        /// </summary>
        public void PlayAt(int stateHash, float normalizedBlend, float normalizedTime)
        {
            if (animator == null) return;
            // On every layer that has the state (e.g. a parry's arms start mid-swing on the overlay layer).
            for (int layer = 0; layer < animator.layerCount; layer++)
                if (animator.HasState(layer, stateHash))
                    animator.CrossFade(stateHash, normalizedBlend, layer, normalizedTime);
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
