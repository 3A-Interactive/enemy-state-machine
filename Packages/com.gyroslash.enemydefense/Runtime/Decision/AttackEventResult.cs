namespace EnemyDefense.Decision
{
    /// <summary>Koordinatörün bir saldırı olayıyla ne yaptığı; debug izine yazılır.</summary>
    public enum AttackEventResult
    {
        /// <summary>Savunma başladı.</summary>
        DefenseStarted,

        /// <summary>Düşman meşgul; saldırı geç tepki için bekleyen not olarak alındı.</summary>
        PendingWhileBusy,

        /// <summary>Güven eşiğin altında; saldırı izleniyor fakat savunma yok.</summary>
        TrackedLowConfidence,

        /// <summary>Açık saldırının son açısı güncellendi.</summary>
        Updated,

        /// <summary>Saldırı kapandı (Ended veya Cancelled).</summary>
        Closed,

        IgnoredOutsideRound,
        IgnoredDuplicate,
        IgnoredUnknownAttack
    }
}
