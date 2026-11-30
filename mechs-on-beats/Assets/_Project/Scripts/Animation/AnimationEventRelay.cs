using UnityEngine;

namespace NeonRhythmBrawl.Animation
{
    /// <summary>
    /// Animation events can only call methods on the Animator's own GameObject (the model), but the combat
    /// code lives on the physics root. This forwards them up. Method names must match AttackEventSync.
    /// </summary>
    public class AnimationEventRelay : MonoBehaviour
    {
        public const string HitboxOnEvent = nameof(HitboxOn);
        public const string HitboxOffEvent = nameof(HitboxOff);
        public const string ComboWindowOpenEvent = nameof(ComboWindowOpen);

        private IAttackEventReceiver receiver;

        private void Awake()
        {
            receiver = GetComponentInParent<IAttackEventReceiver>();
        }

        public void HitboxOn() => receiver?.OnHitboxOn();
        public void HitboxOff() => receiver?.OnHitboxOff();
        public void ComboWindowOpen() => receiver?.OnComboWindowOpen();
    }
}
