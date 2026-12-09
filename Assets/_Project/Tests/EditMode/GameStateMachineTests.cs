using System;
using System.Collections.Generic;
using NUnit.Framework;
using ScrapSwarm.Core;

namespace ScrapSwarm.Tests
{
    public class GameStateMachineTests
    {
        /// <summary>A state that writes what happens to it into a shared log, so tests can check the order.</summary>
        private sealed class RecordingState : IGameState
        {
            private readonly List<string> log;

            public RecordingState(GameStateId id, List<string> log)
            {
                Id = id;
                this.log = log;
            }

            public GameStateId Id { get; }
            public Action OnEnter { get; set; }

            public void Enter()
            {
                log.Add("enter " + Id);
                OnEnter?.Invoke();
            }

            public float LastDeltaTime { get; private set; }

            public void Tick(float unscaledDeltaTime)
            {
                log.Add("tick " + Id);
                LastDeltaTime = unscaledDeltaTime;
            }

            public void Exit() => log.Add("exit " + Id);
        }

        private List<string> log;
        private GameStateMachine machine;
        private RecordingState countdown;
        private RecordingState playing;
        private RecordingState paused;

        [SetUp]
        public void SetUp()
        {
            log = new List<string>();
            machine = new GameStateMachine();
            countdown = new RecordingState(GameStateId.Countdown, log);
            playing = new RecordingState(GameStateId.Playing, log);
            paused = new RecordingState(GameStateId.Paused, log);
        }

        [Test]
        public void StartsWithNoState()
        {
            Assert.That(machine.Current, Is.Null);
            Assert.That(machine.CurrentId, Is.Null);
        }

        [Test]
        public void FirstState_IsEnteredWithoutAnExit()
        {
            machine.ChangeState(countdown);

            Assert.That(log, Is.EqualTo(new[] { "enter Countdown" }));
            Assert.That(machine.CurrentId, Is.EqualTo(GameStateId.Countdown));
        }

        [Test]
        public void ChangeState_ExitsOldStateBeforeEnteringNew()
        {
            machine.ChangeState(countdown);
            machine.ChangeState(playing);
            machine.ChangeState(paused);
            machine.ChangeState(playing);

            Assert.That(log, Is.EqualTo(new[]
            {
                "enter Countdown",
                "exit Countdown", "enter Playing",
                "exit Playing", "enter Paused",
                "exit Paused", "enter Playing",
            }));
        }

        [Test]
        public void ChangeState_ToCurrentState_DoesNothing()
        {
            machine.ChangeState(playing);
            machine.ChangeState(playing);

            Assert.That(log, Is.EqualTo(new[] { "enter Playing" }));
        }

        [Test]
        public void Tick_GoesOnlyToCurrentState()
        {
            machine.ChangeState(countdown);
            machine.ChangeState(playing);
            log.Clear();

            machine.Tick(0.5f);

            Assert.That(log, Is.EqualTo(new[] { "tick Playing" }));
            Assert.That(playing.LastDeltaTime, Is.EqualTo(0.5f));
        }

        [Test]
        public void Tick_WithNoState_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => machine.Tick(0.1f));
        }

        [Test]
        public void ChangeState_ToNull_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => machine.ChangeState(null));
        }

        [Test]
        public void ChangeState_FromInsideEnter_Throws()
        {
            countdown.OnEnter = () => machine.ChangeState(playing);

            Assert.Throws<InvalidOperationException>(() => machine.ChangeState(countdown));
        }

        [Test]
        public void AfterAFailedNestedChange_MachineStillWorks()
        {
            countdown.OnEnter = () => machine.ChangeState(playing);
            Assert.Throws<InvalidOperationException>(() => machine.ChangeState(countdown));

            countdown.OnEnter = null;
            machine.ChangeState(paused);

            Assert.That(machine.CurrentId, Is.EqualTo(GameStateId.Paused));
        }
    }
}
