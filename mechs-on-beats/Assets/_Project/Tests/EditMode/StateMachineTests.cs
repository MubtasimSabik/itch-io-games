using System;
using System.Collections.Generic;
using NeonRhythmBrawl.Core;
using NUnit.Framework;

namespace NeonRhythmBrawl.Tests
{
    public class StateMachineTests
    {
        private class Owner
        {
            public readonly List<string> Log = new List<string>();
        }

        private class LoggingState : State<Owner>
        {
            public Action<LoggingState> OnEnter;
            public Action<LoggingState> OnTick;
            public Action<LoggingState> OnExit;
            public float LastDt;

            private readonly string label;

            public LoggingState(Owner owner, StateMachine<Owner> machine, string label) : base(owner, machine)
            {
                this.label = label;
            }

            public override string Name => label;

            public StateMachine<Owner> M => Machine;

            public override void Enter() { Owner.Log.Add(label + ".Enter"); OnEnter?.Invoke(this); }
            public override void Tick(float dt) { LastDt = dt; Owner.Log.Add(label + ".Tick"); OnTick?.Invoke(this); }
            public override void FixedTick(float dt) { Owner.Log.Add(label + ".FixedTick"); }
            public override void Exit() { Owner.Log.Add(label + ".Exit"); OnExit?.Invoke(this); }
        }

        private class RunState : State<Owner>
        {
            public RunState(Owner owner, StateMachine<Owner> machine) : base(owner, machine) { }
        }

        private Owner owner;
        private StateMachine<Owner> machine;
        private LoggingState a;
        private LoggingState b;
        private LoggingState c;

        [SetUp]
        public void SetUp()
        {
            owner = new Owner();
            machine = new StateMachine<Owner>(owner);
            a = new LoggingState(owner, machine, "A");
            b = new LoggingState(owner, machine, "B");
            c = new LoggingState(owner, machine, "C");
        }

        [Test]
        public void NewMachine_HasNoState_AndTickIsSafe()
        {
            Assert.IsNull(machine.CurrentState);
            Assert.AreEqual("None", machine.CurrentStateName);
            Assert.DoesNotThrow(() => { machine.Tick(0.016f); machine.FixedTick(0.02f); });
        }

        [Test]
        public void ChangeState_ExitsOldThenEntersNew()
        {
            machine.ChangeState(a);
            owner.Log.Clear();

            machine.ChangeState(b);

            CollectionAssert.AreEqual(new[] { "A.Exit", "B.Enter" }, owner.Log);
            Assert.AreSame(b, machine.CurrentState);
            Assert.AreSame(a, machine.PreviousState);
            Assert.AreEqual("B", machine.CurrentStateName);
        }

        [Test]
        public void Tick_And_FixedTick_RouteToCurrentStateOnly()
        {
            machine.ChangeState(a);
            owner.Log.Clear();

            machine.Tick(0.016f);
            machine.FixedTick(0.02f);

            CollectionAssert.AreEqual(new[] { "A.Tick", "A.FixedTick" }, owner.Log);
            Assert.AreEqual(0.016f, a.LastDt, 1e-6f);
        }

        [Test]
        public void TimeInState_AccumulatesAndResetsOnTransition()
        {
            machine.ChangeState(a);
            machine.Tick(0.1f);
            machine.Tick(0.1f);
            Assert.AreEqual(0.2f, machine.TimeInState, 1e-5f);

            machine.ChangeState(b);
            Assert.AreEqual(0f, machine.TimeInState);
        }

        [Test]
        public void TransitionFromTick_LeavesNewStateAtZeroTime()
        {
            a.OnTick = s => s.M.ChangeState(b);
            machine.ChangeState(a);

            machine.Tick(0.1f);

            Assert.AreSame(b, machine.CurrentState);
            Assert.AreEqual(0f, machine.TimeInState);
        }

        [Test]
        public void TransitionFromEnter_ChainsInOrder()
        {
            b.OnEnter = s => s.M.ChangeState(c);
            machine.ChangeState(a);
            owner.Log.Clear();

            machine.ChangeState(b);

            CollectionAssert.AreEqual(new[] { "A.Exit", "B.Enter", "B.Exit", "C.Enter" }, owner.Log);
            Assert.AreSame(c, machine.CurrentState);
            Assert.AreSame(b, machine.PreviousState);
        }

        [Test]
        public void TransitionFromExit_Throws_AndMachineStaysUsable()
        {
            a.OnExit = s => s.M.ChangeState(c);
            machine.ChangeState(a);

            Assert.Throws<InvalidOperationException>(() => machine.ChangeState(b));

            a.OnExit = null;
            Assert.DoesNotThrow(() => machine.ChangeState(b));
            Assert.AreSame(b, machine.CurrentState);
        }

        [Test]
        public void ChangeState_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => machine.ChangeState(null));
        }

        [Test]
        public void StateChanged_FiresWithFromAndTo()
        {
            var events = new List<(IState from, IState to)>();
            machine.StateChanged += (from, to) => events.Add((from, to));

            machine.ChangeState(a);
            machine.ChangeState(b);

            Assert.AreEqual(2, events.Count);
            Assert.IsNull(events[0].from);
            Assert.AreSame(a, events[0].to);
            Assert.AreSame(a, events[1].from);
            Assert.AreSame(b, events[1].to);
        }

        [Test]
        public void ReenteringSameState_RunsExitAndEnter()
        {
            // Combo steps re-enter Attack; it must restart cleanly rather than being ignored.
            machine.ChangeState(a);
            owner.Log.Clear();

            machine.ChangeState(a);

            CollectionAssert.AreEqual(new[] { "A.Exit", "A.Enter" }, owner.Log);
        }

        [Test]
        public void DefaultName_StripsStateSuffix()
        {
            Assert.AreEqual("Run", new RunState(owner, machine).Name);
        }
    }
}
