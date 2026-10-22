using System;
using System.Collections.Generic;
using EnemyDefense.Domain;
using EnemyDefense.FSM;
using EnemyDefense.Timing;

namespace EnemyDefense.Decision
{
    /// <summary>
    /// Saldırı olaylarını izler ve ADR-0009 kurallarıyla FSM'e savunma komutu verir: tur kontrolü,
    /// tekrar eden ve tanınmayan olaylar, güven eşiği, meşgulken bekleyen saldırı ve geç tepki.
    /// Savunma modülünün dış dünyaya açılan girişidir; tur ve dövüş olayları da buradan geçer.
    /// </summary>
    public sealed class DefenseCoordinator
    {
        private readonly EnemyDefenseFsm _fsm;
        private readonly IDefenseStrategy _strategy;
        private readonly DecisionConfig _config;
        private readonly IClock _clock;

        private readonly Dictionary<long, OpenAttack> _openAttacks = new Dictionary<long, OpenAttack>();
        private readonly HashSet<long> _closedAttackIds = new HashSet<long>();
        private long? _pendingAttackId;

        public DefenseCoordinator(EnemyDefenseFsm fsm, IDefenseStrategy strategy, DecisionConfig config, IClock clock)
        {
            _fsm = fsm ?? throw new ArgumentNullException(nameof(fsm));
            _strategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _fsm.Transitioned += OnFsmTransitioned;
        }

        /// <summary>Geç tepki bekleyen saldırı; yoksa null.</summary>
        public long? PendingAttackId => _pendingAttackId;

        public bool StartRound()
        {
            ResetRoundState();
            return _fsm.StartRound();
        }

        /// <summary>RoundEnded veya bağlantı kaybı.</summary>
        public bool EndRound()
        {
            ResetRoundState();
            return _fsm.EndRound();
        }

        public void Tick()
        {
            _fsm.Tick();
        }

        public bool OnCombatResult(CombatResult result)
        {
            return _fsm.OnCombatResult(result);
        }

        public bool OnKnockedOut()
        {
            return _fsm.OnKnockedOut();
        }

        public AttackEventResult OnAttackEvent(AttackEvent attack)
        {
            if (attack == null)
                throw new ArgumentNullException(nameof(attack));

            // Süresi dolan geçişler önce uygulanır; düşman az önce boşa çıkmış olabilir.
            _fsm.Tick();
            if (_fsm.CurrentState == DefenseState.Inactive)
                return AttackEventResult.IgnoredOutsideRound;

            switch (attack.Phase)
            {
                case AttackPhase.Started:
                    return HandleStarted(attack);
                case AttackPhase.Active:
                    return HandleActive(attack);
                default:
                    return HandleClosed(attack);
            }
        }

        private AttackEventResult HandleStarted(AttackEvent attack)
        {
            if (_openAttacks.ContainsKey(attack.AttackId) || _closedAttackIds.Contains(attack.AttackId))
                return AttackEventResult.IgnoredDuplicate;

            _openAttacks.Add(attack.AttackId, new OpenAttack(attack, _clock.NowMs));
            if (attack.Confidence < _config.MinConfidence)
                return AttackEventResult.TrackedLowConfidence;

            if (_fsm.CurrentState == DefenseState.Observing)
            {
                return _fsm.TryBeginDefense(_strategy.Decide(attack))
                    ? AttackEventResult.DefenseStarted
                    : AttackEventResult.IgnoredDuplicate;
            }

            // Tek not tutulur; daha yeni saldırı eskisinin yerine geçer.
            _pendingAttackId = attack.AttackId;
            return AttackEventResult.PendingWhileBusy;
        }

        private AttackEventResult HandleActive(AttackEvent attack)
        {
            if (!_openAttacks.TryGetValue(attack.AttackId, out var open))
                return AttackEventResult.IgnoredUnknownAttack;

            open.Latest = attack;
            return AttackEventResult.Updated;
        }

        private AttackEventResult HandleClosed(AttackEvent attack)
        {
            if (!_openAttacks.Remove(attack.AttackId))
                return AttackEventResult.IgnoredUnknownAttack;

            _closedAttackIds.Add(attack.AttackId);
            if (_pendingAttackId == attack.AttackId)
                _pendingAttackId = null;

            if (attack.Phase == AttackPhase.Ended)
                _fsm.OnAttackEnded(attack.AttackId);
            else
                _fsm.OnAttackCancelled(attack.AttackId);

            return AttackEventResult.Closed;
        }

        private void OnFsmTransitioned(StateTransition transition)
        {
            if (transition.To == DefenseState.Observing)
                TryLateReaction();
        }

        /// <summary>
        /// Düşman boşa çıktığında bekleyen saldırı hâlâ açık ve yeterince yeniyse ona şimdi
        /// tepki verilir (ADR-0009). Karar saldırının son açısıyla verilir.
        /// </summary>
        private void TryLateReaction()
        {
            if (!_pendingAttackId.HasValue)
                return;

            var pendingId = _pendingAttackId.Value;
            _pendingAttackId = null;

            if (!_openAttacks.TryGetValue(pendingId, out var open))
                return;
            if (_clock.NowMs - open.StartedAtMs > _config.MaxPendingAgeMs)
                return;

            _fsm.TryBeginDefense(_strategy.Decide(open.Latest));
        }

        private void ResetRoundState()
        {
            _openAttacks.Clear();
            _closedAttackIds.Clear();
            _pendingAttackId = null;
        }

        private sealed class OpenAttack
        {
            public OpenAttack(AttackEvent started, long startedAtMs)
            {
                Latest = started;
                StartedAtMs = startedAtMs;
            }

            public AttackEvent Latest { get; set; }
            public long StartedAtMs { get; }
        }
    }
}
