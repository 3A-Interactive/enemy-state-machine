using System;
using EnemyDefense.Domain;

namespace EnemyDefense.Decision
{
    /// <summary>
    /// Adaptasyon kullanmayan temel strateji: eylemi yalnızca saldırının açısı belirler,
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

            var sector = SectorClassifier.Classify(latest.IncomingAngle);

            return new DefenseCommand(
                latest.AttackId,
                sector,
                _mapping.ActionFor(sector),
                _config.ReactionDelayMs,
                _config.ActiveDurationMs,
                latest.Confidence);
        }
    }
}
