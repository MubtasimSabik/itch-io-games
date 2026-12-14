using UnityEngine;

namespace Player
{
    /// <summary>
    /// Player state shared between the player's scripts (and read by a few level objects).
    /// The flags are static, so they would survive a level reload; this component sits on the player and
    /// resets all of them whenever a player spawns.
    /// </summary>
    public class PlayerVariables : MonoBehaviour
    {
        public static bool IsWalking, IsJumping, IsFacingRight, IsGrabbing, IsBeingPushed, IsBarrierPlacing, IsBarrierPlanning, CanMove, IsDead;

        private void Awake()
        {
            IsWalking = false;
            IsJumping = false;
            IsFacingRight = transform.localScale.x > 0f;
            IsGrabbing = false;
            IsBeingPushed = false;
            IsBarrierPlacing = false;
            IsBarrierPlanning = false;
            CanMove = true;
            IsDead = false;
        }
    }
}
