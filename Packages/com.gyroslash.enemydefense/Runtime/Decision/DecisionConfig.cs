using EnemyDefense.Domain;

namespace EnemyDefense.Decision
{
    /// <summary>Savunma kararının ayarları (ADR-0009). Değerler oyun testleriyle ayarlanır.</summary>
    public sealed class DecisionConfig
    {
        public DecisionConfig(float minConfidence, int reactionDelayMs, int activeDurationMs, int maxPendingAgeMs)
        {
            ContractGuard.UnitInterval(minConfidence, nameof(minConfidence));
            ContractGuard.NonNegative(reactionDelayMs, nameof(reactionDelayMs));
            ContractGuard.Positive(activeDurationMs, nameof(activeDurationMs));
            ContractGuard.Positive(maxPendingAgeMs, nameof(maxPendingAgeMs));

            MinConfidence = minConfidence;
            ReactionDelayMs = reactionDelayMs;
            ActiveDurationMs = activeDurationMs;
            MaxPendingAgeMs = maxPendingAgeMs;
        }

        /// <summary>Bu güvenin altındaki saldırı savunma başlatmaz ve bekleyen not olarak alınmaz.</summary>
        public float MinConfidence { get; }

        /// <summary>Temel strateji için sabit tepki süresi.</summary>
        public int ReactionDelayMs { get; }

        /// <summary>Koruma eylemlerinde blok penceresinin süresi.</summary>
        public int ActiveDurationMs { get; }

        /// <summary>Bekleyen saldırının Started anından sonra geçerli kaldığı en uzun süre.</summary>
        public int MaxPendingAgeMs { get; }
    }
}
