using System;
using System.Collections.Generic;
using EnemyDefense.Domain;

namespace EnemyDefense.Decision
{
    /// <summary>
    /// Geliş sektörünü ve saldırı türünü savunma eylemine çeviren yapılandırılabilir tablo
    /// (ADR-0003, ADR-0013). Değiştirilmesi FSM'i etkilemez.
    /// </summary>
    public sealed class DefenseMapping
    {
        private readonly DefenseAction[] _swingActions = new DefenseAction[8];

        public DefenseMapping(IReadOnlyDictionary<AttackDirectionSector, DefenseAction> swingActions, DefenseAction stabAction)
        {
            if (swingActions == null)
                throw new ArgumentNullException(nameof(swingActions));

            for (var sector = AttackDirectionSector.East; sector <= AttackDirectionSector.SouthEast; sector++)
            {
                if (!swingActions.TryGetValue(sector, out var action))
                    throw new ArgumentException($"{sector} sektörü için eylem tanımlı değil.", nameof(swingActions));
                ContractGuard.Defined(action, nameof(swingActions));
                _swingActions[(int)sector] = action;
            }

            ContractGuard.Defined(stabAction, nameof(stabAction));
            StabAction = stabAction;
        }

        /// <summary>
        /// ADR-0003 başlangıç tablosu: eylemler düşmanın gövdesine göredir; ekranın sağından
        /// gelen saldırı düşmanın soluna gelir. Saplamaya kaçınmayla cevap verilir (ADR-0013).
        /// </summary>
        public static DefenseMapping MvpDefault { get; } = new DefenseMapping(
            new Dictionary<AttackDirectionSector, DefenseAction>
            {
                { AttackDirectionSector.East, DefenseAction.GuardLeft },
                { AttackDirectionSector.NorthEast, DefenseAction.GuardUp },
                { AttackDirectionSector.North, DefenseAction.GuardUp },
                { AttackDirectionSector.NorthWest, DefenseAction.GuardUp },
                { AttackDirectionSector.West, DefenseAction.GuardRight },
                { AttackDirectionSector.SouthWest, DefenseAction.GuardRight },
                { AttackDirectionSector.South, DefenseAction.Dodge },
                { AttackDirectionSector.SouthEast, DefenseAction.GuardLeft }
            },
            DefenseAction.Dodge);

        public DefenseAction StabAction { get; }

        public DefenseAction ForSwing(AttackDirectionSector sector)
        {
            ContractGuard.Defined(sector, nameof(sector));
            return _swingActions[(int)sector];
        }
    }
}
