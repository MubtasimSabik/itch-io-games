namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Convenience base for states: typed access to the owner and machine, no-op defaults,
    /// and a name derived from the class (minus a "State" suffix) so the overlay reads "Run", not "RunState".
    /// </summary>
    public abstract class State<TOwner> : IState
    {
        protected TOwner Owner { get; }
        protected StateMachine<TOwner> Machine { get; }

        public virtual string Name { get; }

        protected State(TOwner owner, StateMachine<TOwner> machine)
        {
            Owner = owner;
            Machine = machine;

            string typeName = GetType().Name;
            Name = typeName.EndsWith("State") && typeName.Length > 5
                ? typeName.Substring(0, typeName.Length - 5)
                : typeName;
        }

        public virtual void Enter() { }
        public virtual void Tick(float dt) { }
        public virtual void FixedTick(float dt) { }
        public virtual void Exit() { }
    }
}
