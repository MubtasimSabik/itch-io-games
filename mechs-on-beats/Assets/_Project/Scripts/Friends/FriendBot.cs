using System.Collections;
using UnityEngine;

namespace NeonRhythmBrawl.Friends
{
    /// <summary>
    /// A friendly robot (Cyberpunk Game Kit Enemy_2Legs / Enemy_Flying, red eyes): the player's friends Mackie and
    /// Chez, who get kidnapped at the start of the story. For now a thin shell: faces left/right, plays its
    /// animations (Idle, Walk, Run, Jump, Attack, Shoot, Death/Dead) and does scripted moves for cutscenes.
    /// </summary>
    public class FriendBot : MonoBehaviour
    {
        [SerializeField] private string displayName = "FRIEND";
        [SerializeField] private Transform visual;
        [SerializeField] private Animator animator;
        [Tooltip("1 = facing right, -1 = facing left.")]
        [SerializeField] private int facing = 1;
        [Tooltip("Turns the model (degrees). Facing right uses the mirror of facing left, so a turn towards the camera " +
                 "stays towards the camera both ways. 180 fixes a model that moves backwards.")]
        [SerializeField] private float yawOffset;

        public string DisplayName => displayName;
        public int Facing => facing;
        /// <summary>The model's root (turned by Face; FriendFollower shakes it when the bot cowers).</summary>
        public Transform Visual => visual;

        private void Awake() => Face(facing);
        private void OnValidate() => Face(facing);

        public void Face(int direction)
        {
            facing = direction >= 0 ? 1 : -1;
            if (visual == null) return;
            // The model's front is +Z. Facing left = world yaw 270 plus the root's own turn and the offset (how the
            // developer angles the bots towards the camera); facing right mirrors that across the camera axis
            // (yaw 180), so the bot shows the same side of its face either way.
            float leftYaw = transform.eulerAngles.y - 90f + yawOffset;
            float worldYaw = facing > 0 ? 360f - leftYaw : leftYaw;
            visual.rotation = Quaternion.Euler(0f, worldYaw, 0f);
        }

        /// <summary>
        /// Cutscene move: faces the target, plays <paramref name="moveState"/> and slides along X at
        /// <paramref name="speed"/> until it arrives, then goes back to Idle and turns to <paramref name="faceAfter"/>
        /// (1 / -1; 0 keeps the travel direction). Yield it, or StartCoroutine it to move while the scene goes on.
        /// </summary>
        public IEnumerator MoveTo(float x, float speed, string moveState = "Walk", int faceAfter = 0)
        {
            float dx = x - transform.position.x;
            if (Mathf.Abs(dx) >= 0.01f)
            {
                Face(dx > 0f ? 1 : -1);
                Play(moveState);
                while (Mathf.Abs(x - transform.position.x) > 0.01f)
                {
                    var p = transform.position;
                    p.x = Mathf.MoveTowards(p.x, x, speed * Time.deltaTime);
                    transform.position = p;
                    yield return null;
                }
                Play("Idle");
            }
            if (faceAfter != 0) Face(faceAfter);
        }

        /// <summary>Cross-fades to an animator state by name (e.g. "Idle", "Run").</summary>
        public void Play(string state, float blend = 0.15f)
        {
            if (animator != null) animator.CrossFadeInFixedTime(state, blend);
        }
    }
}
