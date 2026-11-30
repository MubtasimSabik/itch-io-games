using NeonRhythmBrawl.Core;

namespace NeonRhythmBrawl.Player
{
    public class RunState : GroundedState
    {
        public RunState(PlayerController owner, StateMachine<PlayerController> machine) : base(owner, machine) { }

        public override void Tick(float dt)
        {
            if (TryCommonTransitions()) return;
            if (!Owner.HasMoveInput || !Owner.IsRunning) Machine.ChangeState(Owner.GroundedState);
        }
    }
}
