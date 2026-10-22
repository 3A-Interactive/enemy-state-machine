using System.Collections.Generic;
using EnemyDefense.Configuration;
using EnemyDefense.Decision;
using EnemyDefense.Domain;
using EnemyDefense.FSM;
using EnemyDefense.Tests.TestDoubles;
using NUnit.Framework;

namespace EnemyDefense.Tests.Decision
{
    /// <summary>
    /// ADR-0009 olay kuralları ve geç tepki. Süreler örnektir: tepki 250, kaldırma 80,
    /// blok penceresi 300, kaçınma 400, toparlanma 200, bekleyen saldırı ömrü 600 ms.
    /// </summary>
    public class DefenseCoordinatorTests
    {
        private const float Above = 90f;
        private const float ScreenRight = 0f;
        private const float Below = 270f;

        private FakeClock _clock;
        private EnemyDefenseFsm _fsm;
        private DefenseCoordinator _coordinator;
        private List<StateTransition> _transitions;

        [SetUp]
        public void CreateCoordinator()
        {
            _clock = new FakeClock();
            _fsm = new EnemyDefenseFsm(new DefenseTimingConfig(80, 400, 200, 2000), _clock);
            var config = new DecisionConfig(minConfidence: 0.5f, reactionDelayMs: 250, activeDurationMs: 300, maxPendingAgeMs: 600);
            _coordinator = new DefenseCoordinator(
                _fsm, new DirectDefenseStrategy(DefenseMapping.MvpDefault, config), config, _clock);
            _transitions = new List<StateTransition>();
            _fsm.Transitioned += _transitions.Add;
        }

        private AttackEvent Event(
            long id, AttackPhase phase, float angle = Above, float confidence = 0.9f, AttackType type = AttackType.Swing)
        {
            return new AttackEvent(id, phase, type, (angle + 180f) % 360f, angle, 0.7f, confidence, _clock.NowMs, _clock.NowMs, 0);
        }

        private AttackEventResult Send(long id, AttackPhase phase, float angle = Above, float confidence = 0.9f)
        {
            return _coordinator.OnAttackEvent(Event(id, phase, angle, confidence));
        }

        private void At(long timeMs)
        {
            _clock.NowMs = timeMs;
            _coordinator.Tick();
        }

        // --- Temel kurallar ---

        [Test]
        public void GivenNoRound_StartedIsIgnored()
        {
            Assert.That(Send(1, AttackPhase.Started), Is.EqualTo(AttackEventResult.IgnoredOutsideRound));
            Assert.That(_fsm.CurrentState, Is.EqualTo(DefenseState.Inactive));
        }

        [Test]
        public void GivenObserving_WhenAttackFromScreenRightStarts_DefendsWithGuardLeft()
        {
            _coordinator.StartRound();

            Assert.That(Send(1, AttackPhase.Started, ScreenRight), Is.EqualTo(AttackEventResult.DefenseStarted));

            Assert.That(_fsm.CurrentState, Is.EqualTo(DefenseState.Reacting));
            Assert.That(_fsm.ActiveCommand.Action, Is.EqualTo(DefenseAction.GuardLeft));
            Assert.That(_fsm.ActiveCommand.IncomingSector, Is.EqualTo(AttackDirectionSector.East));
        }

        [Test]
        public void GivenObserving_WhenStabStarts_DodgesWithoutSector()
        {
            _coordinator.StartRound();

            var result = _coordinator.OnAttackEvent(Event(1, AttackPhase.Started, type: AttackType.Stab));

            Assert.That(result, Is.EqualTo(AttackEventResult.DefenseStarted));
            Assert.That(_fsm.ActiveCommand.Action, Is.EqualTo(DefenseAction.Dodge));
            Assert.That(_fsm.ActiveCommand.IncomingSector, Is.Null);
        }

        [Test]
        public void GivenSameStartedTwice_SecondIsIgnored()
        {
            _coordinator.StartRound();
            Send(1, AttackPhase.Started);
            _transitions.Clear();

            Assert.That(Send(1, AttackPhase.Started), Is.EqualTo(AttackEventResult.IgnoredDuplicate));
            Assert.That(_transitions, Is.Empty);
        }

        [Test]
        public void GivenClosedAttack_WhenStartedArrivesAgain_IsIgnored()
        {
            _coordinator.StartRound();
            Send(1, AttackPhase.Started);
            Send(1, AttackPhase.Ended);
            At(1000);

            Assert.That(Send(1, AttackPhase.Started), Is.EqualTo(AttackEventResult.IgnoredDuplicate));
            Assert.That(_fsm.CurrentState, Is.EqualTo(DefenseState.Observing));
        }

        [Test]
        public void GivenLowConfidence_AttackIsTrackedWithoutDefense()
        {
            _coordinator.StartRound();

            Assert.That(Send(1, AttackPhase.Started, confidence: 0.3f), Is.EqualTo(AttackEventResult.TrackedLowConfidence));
            Assert.That(_fsm.CurrentState, Is.EqualTo(DefenseState.Observing));
            Assert.That(Send(1, AttackPhase.Ended), Is.EqualTo(AttackEventResult.Closed));
        }

        [Test]
        public void GivenUnknownAttack_ActiveAndEndedAreIgnored()
        {
            _coordinator.StartRound();

            Assert.That(Send(99, AttackPhase.Active), Is.EqualTo(AttackEventResult.IgnoredUnknownAttack));
            Assert.That(Send(99, AttackPhase.Ended), Is.EqualTo(AttackEventResult.IgnoredUnknownAttack));
        }

        [TestCase(AttackPhase.Ended, TransitionReason.AttackEnded)]
        [TestCase(AttackPhase.Cancelled, TransitionReason.AttackCancelled)]
        public void GivenDefendedAttack_WhenItCloses_FsmRecovers(AttackPhase closing, TransitionReason expectedReason)
        {
            _coordinator.StartRound();
            Send(1, AttackPhase.Started);

            Assert.That(Send(1, closing), Is.EqualTo(AttackEventResult.Closed));

            Assert.That(_fsm.CurrentState, Is.EqualTo(DefenseState.Recovering));
            Assert.That(_transitions[_transitions.Count - 1].Reason, Is.EqualTo(expectedReason));
        }

        // --- Fake ve geç tepki ---

        /// <summary>Fake (id=10) düşmanı toparlanmaya sokar; gerçek saldırı (id=11) beklemeye alınır.</summary>
        private void FeintThenRealAttackWhileRecovering()
        {
            _coordinator.StartRound();
            At(0);
            Send(10, AttackPhase.Started);
            At(120);
            Send(10, AttackPhase.Ended);
            At(150);
            Assert.That(Send(11, AttackPhase.Started, ScreenRight), Is.EqualTo(AttackEventResult.PendingWhileBusy));
            Assert.That(_fsm.CurrentState, Is.EqualTo(DefenseState.Recovering));
        }

        [Test]
        public void GivenFeint_WhenRecoveryEnds_EnemyReactsLateToOpenRealAttack()
        {
            FeintThenRealAttackWhileRecovering();

            At(320);

            Assert.That(_fsm.CurrentState, Is.EqualTo(DefenseState.Reacting));
            Assert.That(_fsm.ActiveCommand.AttackId, Is.EqualTo(11));
            Assert.That(_coordinator.PendingAttackId, Is.Null);
        }

        [Test]
        public void GivenFeintAndSlowRealAttack_LateReactionBlocksIt()
        {
            FeintThenRealAttackWhileRecovering();
            At(320);
            At(650);
            Assert.That(_fsm.CurrentState, Is.EqualTo(DefenseState.Guarding));

            At(700);
            _coordinator.OnCombatResult(new CombatResult(11, CombatOutcome.Blocked));

            Assert.That(_transitions[_transitions.Count - 1].Reason, Is.EqualTo(TransitionReason.Blocked));
        }

        [Test]
        public void GivenFeintAndFastRealAttack_RealAttackStillHits()
        {
            FeintThenRealAttackWhileRecovering();
            At(320);

            At(400);
            _coordinator.OnCombatResult(new CombatResult(11, CombatOutcome.Hit));

            Assert.That(_fsm.CurrentState, Is.EqualTo(DefenseState.Recovering));
            Assert.That(_transitions[_transitions.Count - 1].Reason, Is.EqualTo(TransitionReason.Hit));
        }

        [Test]
        public void GivenPendingAttackEndsBeforeEnemyIsFree_NoLateReaction()
        {
            FeintThenRealAttackWhileRecovering();
            At(250);
            Send(11, AttackPhase.Ended);

            At(320);

            Assert.That(_fsm.CurrentState, Is.EqualTo(DefenseState.Observing));
            Assert.That(_fsm.ActiveCommand, Is.Null);
        }

        [Test]
        public void GivenPendingAttackOlderThanLimit_NoLateReaction()
        {
            _coordinator.StartRound();
            Send(10, AttackPhase.Started, Below); // Dodge: Reacting 0-250, Dodging 250-650, Recovering 650-850
            At(100);
            Send(11, AttackPhase.Started);

            At(850);

            Assert.That(_fsm.CurrentState, Is.EqualTo(DefenseState.Observing));
            Assert.That(_fsm.ActiveCommand, Is.Null);
        }

        [Test]
        public void GivenSeveralAttacksWhileBusy_OnlyNewestIsDefendedLate()
        {
            _coordinator.StartRound();
            Send(10, AttackPhase.Started);
            At(50);
            Send(11, AttackPhase.Started);
            At(60);
            Send(12, AttackPhase.Started);
            At(70);
            Send(10, AttackPhase.Ended);

            At(270);

            Assert.That(_fsm.ActiveCommand.AttackId, Is.EqualTo(12));
        }

        [Test]
        public void GivenPendingAttackChangedDirection_LateReactionUsesLatestAngle()
        {
            _coordinator.StartRound();
            Send(10, AttackPhase.Started);
            At(50);
            Send(11, AttackPhase.Started, Above);
            At(60);
            Send(11, AttackPhase.Active, ScreenRight);
            At(70);
            Send(10, AttackPhase.Ended);

            At(270);

            Assert.That(_fsm.ActiveCommand.Action, Is.EqualTo(DefenseAction.GuardLeft));
            Assert.That(_fsm.ActiveCommand.IncomingSector, Is.EqualTo(AttackDirectionSector.East));
        }

        [Test]
        public void GivenLowConfidenceAttackWhileBusy_IsNotPending()
        {
            _coordinator.StartRound();
            Send(10, AttackPhase.Started);

            Assert.That(Send(11, AttackPhase.Started, confidence: 0.3f), Is.EqualTo(AttackEventResult.TrackedLowConfidence));
            Assert.That(_coordinator.PendingAttackId, Is.Null);
        }

        [Test]
        public void GivenPendingAttack_WhenRoundEndsAndRestarts_PendingAndOpenAttacksAreCleared()
        {
            FeintThenRealAttackWhileRecovering();

            _coordinator.EndRound();
            _coordinator.StartRound();
            At(1000);

            Assert.That(_coordinator.PendingAttackId, Is.Null);
            Assert.That(_fsm.CurrentState, Is.EqualTo(DefenseState.Observing));
            Assert.That(Send(11, AttackPhase.Active), Is.EqualTo(AttackEventResult.IgnoredUnknownAttack));
        }
    }
}
