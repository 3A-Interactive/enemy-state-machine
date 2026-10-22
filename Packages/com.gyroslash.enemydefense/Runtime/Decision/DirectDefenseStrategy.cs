using System;
using EnemyDefense.Domain;

namespace EnemyDefense.Decision
{
    /// <summary>
    /// Adaptasyon kullanmayan temel strateji: eylemi yalnızca saldırının açısı ve türü belirler,
    /// tepki süresi sabittir.
    /// </summary>
    public sealed class DirectDefenseStrategy : IDefenseStrategy
    {
        private readonly DefenseMapping _mapping;
        private readonly DecisionConfig _config;

        public DirectDefenseStrategy(DefenseMapping mapping, DecisionConfig config)
        {
            _mapping = mapping ?? throw new ArgumentNullException(nameof(mapping));
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public DefenseCommand Decide(AttackEvent latest)
        {
            if (latest == null)
                throw new ArgumentNullException(nameof(latest));

            AttackDirectionSector? sector = null;
            DefenseAction action;
            if (latest.AttackType == AttackType.Stab)
            {
                action = _mapping.StabAction;
            }
            else
            {
                sector = SectorClassifier.Classify(latest.IncomingAngle);
                action = _mapping.ForSwing(sector.Value);
            }

            return new DefenseCommand(
                latest.AttackId,
                latest.AttackType,
                sector,
                action,
                _config.ReactionDelayMs,
                _config.ActiveDurationMs,
                latest.Confidence);
        }
    }
}
