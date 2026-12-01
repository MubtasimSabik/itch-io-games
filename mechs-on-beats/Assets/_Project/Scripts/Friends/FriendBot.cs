using UnityEngine;

namespace NeonRhythmBrawl.Friends
{
    /// <summary>
    /// A friendly robot (Cyberpunk Game Kit Enemy_2Legs / Enemy_Flying, cyan eyes): the player's friends who get
    /// kidnapped at the start of the story. For now a thin shell: faces left/right and plays its animations
    /// (Idle, Walk, Run, Jump, Attack, Shoot, Death/Dead). Story behaviour (captive, rescued, following) comes later.
    /// </summary>
    public class FriendBot : MonoBehaviour
    {
        [SerializeField] private string displayName = "FRIEND";
        [SerializeField] private Transform visual;
        [SerializeField] private Animator animator;
        [Tooltip("1 = facing right, -1 = facing left.")]
        [SerializeField] private int facing = 1;

        public string DisplayName => displayName;
        public int Facing => facing;

        private void Awake() => Face(facing);

        public void Face(int direction)
        {
            facing = direction >= 0 ? 1 : -1;
            // The model's front is +Z; turn it to face along X like the other characters.
            if (visual != null) visual.localRotation = Quaternion.Euler(0f, facing > 0 ? 90f : -90f, 0f);
        }

        /// <summary>Cross-fades to an animator state by name (e.g. "Idle", "Run").</summary>
        public void Play(string state, float blend = 0.15f)
        {
            if (animator != null) animator.CrossFadeInFixedTime(state, blend);
        }
    }
}
