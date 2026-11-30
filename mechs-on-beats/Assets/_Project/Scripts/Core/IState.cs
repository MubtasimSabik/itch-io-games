namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// One state of a <see cref="StateMachine{TOwner}"/>. Each state owns its own exit
    /// conditions and requests transitions itself via ChangeState.
    /// </summary>
    public interface IState
    {
        /// <summary>Label for the F1 debug overlay. Cached so reading it every frame doesn't allocate.</summary>
        string Name { get; }

        void Enter();
        void Tick(float dt);
        void FixedTick(float dt);
        void Exit();
    }
}
