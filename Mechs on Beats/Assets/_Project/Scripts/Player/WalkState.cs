using NeonRhythmBrawl.Core;

namespace NeonRhythmBrawl.Player
{
    /// <summary>Default ground movement. A double-tap switches to Run.</summary>
    public class WalkState : GroundedState
    {
        public WalkState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        public override void Tick(float dt)
        {
            if (TryCommonTransitions()) return;
            if (!Owner.HasMoveInput || Owner.IsRunning) Machine.ChangeState(Owner.GroundedState);
        }
    }
}
