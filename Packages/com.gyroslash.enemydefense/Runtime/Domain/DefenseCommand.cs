using System;

namespace EnemyDefense.Domain
{
    /// <summary>
    /// Karar stratejisinin FSM'e verdiği savunma komutu (ADR-0005, ADR-0013).
    /// <see cref="IncomingSector"/> saldırının nereden geldiğini, <see cref="Action"/>
    /// düşmanın ne yapacağını anlatır. Saplamanın geliş sektörü yoktur.
    /// </summary>
    public sealed class DefenseCommand
    {
        public DefenseCommand(
            long attackId,
            AttackType attackType,
            AttackDirectionSector? incomingSector,
            DefenseAction action,
            int reactionDelayMs,
            int activeDurationMs,
            float confidence)
        {
            ContractGuard.Defined(attackType, nameof(attackType));
            if (incomingSector.HasValue)
                ContractGuard.Defined(incomingSector.Value, nameof(incomingSector));
            if (attackType == AttackType.Swing && !incomingSector.HasValue)
                throw new ArgumentException("Savuruş komutunun geliş sektörü olmalı.", nameof(incomingSector));
            if (attackType == AttackType.Stab && incomingSector.HasValue)
                throw new ArgumentException("Saplama komutunun geliş sektörü olamaz.", nameof(incomingSector));
            ContractGuard.Defined(action, nameof(action));
            ContractGuard.NonNegative(reactionDelayMs, nameof(reactionDelayMs));
            ContractGuard.Positive(activeDurationMs, nameof(activeDurationMs));
            ContractGuard.UnitInterval(confidence, nameof(confidence));

            AttackId = attackId;
            AttackType = attackType;
            IncomingSector = incomingSector;
            Action = action;
            ReactionDelayMs = reactionDelayMs;
            ActiveDurationMs = activeDurationMs;
            Confidence = confidence;
        }

        public long AttackId { get; }
        public AttackType AttackType { get; }

        /// <summary>Saldırının geldiği sektör; saplamada null.</summary>
        public AttackDirectionSector? IncomingSector { get; }

        public DefenseAction Action { get; }

        /// <summary>Savunmaya başlamadan önce beklenecek süre.</summary>
        public int ReactionDelayMs { get; }

        /// <summary>Blok penceresinin süresi; yalnızca koruma eylemlerinde kullanılır.</summary>
        public int ActiveDurationMs { get; }

        public float Confidence { get; }

        public override string ToString()
        {
            var sector = IncomingSector.HasValue ? IncomingSector.Value.ToString() : "-";
            return FormattableString.Invariant(
                $"DefenseCommand(id={AttackId}, type={AttackType}, sector={sector}, action={Action}, reaction={ReactionDelayMs}ms, active={ActiveDurationMs}ms, confidence={Confidence:0.##})");
        }
    }
}
