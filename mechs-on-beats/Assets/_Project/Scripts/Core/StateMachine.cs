using System;

namespace NeonRhythmBrawl.Core
{
    /// <summary>
    /// Generic class-based FSM shared by the player and enemies. Plain C# so it can be unit tested;
    /// the owning MonoBehaviour forwards Update/FixedUpdate into <see cref="Tick"/> / <see cref="FixedTick"/>.
    /// </summary>
    public class StateMachine<TOwner>
    {
        public TOwner Owner { get; }
        public IState CurrentState { get; private set; }
        public IState PreviousState { get; private set; }

        /// <summary>Seconds spent in the current state, in whichever time the owner ticks with (scaled gameplay time).</summary>
        public float TimeInState { get; private set; }

        public string CurrentStateName => CurrentState != null ? CurrentState.Name : "None";

        /// <summary>(from, to). From is null on the first transition.</summary>
        public event Action<IState, IState> StateChanged;

        private bool isExiting;

        public StateMachine(TOwner owner)
        {
            Owner = owner;
        }

        /// <summary>
        /// Exits the current state and enters <paramref name="next"/>. Calling this from inside Enter is allowed
        /// (a state may immediately hand off, e.g. an attack with no target); calling it from Exit is a bug,
        /// because the machine would end up in two places at once.
        /// </summary>
        public void ChangeState(IState next)
        {
            if (next == null) throw new ArgumentNullException(nameof(next));
            if (isExiting)
                throw new InvalidOperationException(
                    $"ChangeState({next.Name}) called from {CurrentStateName}.Exit(). Transition from Tick instead.");

            IState from = CurrentState;
            if (from != null)
            {
                isExiting = true;
                try { from.Exit(); }
                finally { isExiting = false; }
            }

            PreviousState = from;
            CurrentState = next;
            TimeInState = 0f;

            // Raise before Enter so listeners (animation, debug) see transitions in order even when
            // Enter immediately chains into another state.
            StateChanged?.Invoke(from, next);
            next.Enter();
        }

        public void Tick(float dt)
        {
            if (CurrentState == null) return;
            // Advance first so a state reading TimeInState in Tick sees time including this frame,
            // and a transition inside Tick leaves the new state at exactly 0.
            TimeInState += dt;
            CurrentState.Tick(dt);
        }

        public void FixedTick(float dt)
        {
            CurrentState?.FixedTick(dt);
        }

        public bool IsIn(IState state) => CurrentState == state;
    }
}
