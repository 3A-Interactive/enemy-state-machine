namespace EnemyDefense.Domain
{
    /// <summary>
    /// Saldırının türü (ADR-0013). Savuruş ekran düzleminde bir yönden gelir; saplama
    /// düşmana doğru ileri harekettir ve geliş sektörü yoktur.
    /// </summary>
    public enum AttackType
    {
        Swing,
        Stab
    }
}
