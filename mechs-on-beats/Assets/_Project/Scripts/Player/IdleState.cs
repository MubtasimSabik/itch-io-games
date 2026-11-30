using NeonRhythmBrawl.Core;

namespace NeonRhythmBrawl.Player
{
    public class IdleState : GroundedState
    {
        public IdleState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        public override void Tick(float dt)
        {
            if (TryCommonTransitions()) return;
            if (Owner.HasMoveInput) Machine.ChangeState(Owner.GroundedState);
        }
    }
}
