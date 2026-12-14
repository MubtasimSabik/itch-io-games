using UnityEngine;

namespace NeonRhythmBrawl.Animation
{
    /// <summary>
    /// For rigs whose foot bones are IK controls outside the leg chain (Cyberpunk Game Kit character).
    /// The Humanoid avatar maps the shin end bones as feet, so retargeted clips move the shins but not the
    /// skinned foot bones. After the Animator runs, this snaps each foot to its shin end, keeping the foot's
    /// bind-pose rotation relative to the body so feet stay flat instead of pointing along the shin.
    /// </summary>
    public class FootFollower : MonoBehaviour
    {
        [System.Serializable]
        private struct Pair
        {
            public Transform shinEnd;
            public Transform foot;
        }

        [SerializeField] private Pair[] feet;
        [Tooltip("Feet keep their bind rotation relative to this bone (the hips/body).")]
        [SerializeField] private Transform rotationReference;

        private Vector3[] localOffset;
        private Quaternion[] rotationOffset;

        private void Awake()
        {
            // Captured in bind pose, before the Animator has written anything.
            localOffset = new Vector3[feet.Length];
            rotationOffset = new Quaternion[feet.Length];
            for (int i = 0; i < feet.Length; i++)
            {
                var p = feet[i];
                if (p.shinEnd == null || p.foot == null) continue;
                localOffset[i] = p.shinEnd.InverseTransformVector(p.foot.position - p.shinEnd.position);
                var reference = rotationReference != null ? rotationReference.rotation : p.shinEnd.rotation;
                rotationOffset[i] = Quaternion.Inverse(reference) * p.foot.rotation;
            }
        }

        private void LateUpdate()
        {
            for (int i = 0; i < feet.Length; i++)
            {
                var p = feet[i];
                if (p.shinEnd == null || p.foot == null) continue;
                p.foot.position = p.shinEnd.position + p.shinEnd.TransformVector(localOffset[i]);
                var reference = rotationReference != null ? rotationReference.rotation : p.shinEnd.rotation;
                p.foot.rotation = reference * rotationOffset[i];
            }
        }
    }
}
