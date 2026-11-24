using System;
using System.Collections.Generic;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.Combat
{
    /// <summary>The encounter supplies a character's actual equipment and legal actions at entry.</summary>
    public sealed class BattleParticipant
    {
        public CharacterDetails Character { get; }
        public string TeamId { get; }
        // Bound by the encounter on the authority. Null means local player or authority-run AI.
        public string ControllerId { get; }
        public IReadOnlyList<BattleActionDataSO> Actions { get; }
        public BattleProtection Protection { get; }
        public WeaponItemDetails Weapon { get; }
        public WeaponItemDetails OffHandWeapon { get; }
        internal WeaponItemDetails NormalAttackWeapon => Weapon?.WeaponDefinition && Weapon.WeaponDefinition.HasNormalAttack
            ? Weapon : OffHandWeapon;
        public Vector2Int? Cell { get; }
        public int PhysicalCounterBonus { get; }
        public int MagicCounterBonus { get; }
        public BattleOpeningIntel? OpeningIntel { get; }
        // 遭遇已确定的武器普攻附加魔法分量，独立于反击和角色自身法强。
        public int NormalAttackMagicBonus { get; }
        // The encounter supplies awareness or a trait such as Alert before combat begins.
        public bool ResistsSurprise { get; }

        public BattleParticipant(CharacterDetails character, string teamId,
            IEnumerable<BattleActionDataSO> actions = null, BattleProtection protection = null,
            string controllerId = null, WeaponItemDetails weapon = null, Vector2Int? cell = null,
            WeaponItemDetails offHandWeapon = null, int physicalCounterBonus = 0, int magicCounterBonus = 0,
            BattleOpeningIntel? openingIntel = null, int normalAttackMagicBonus = 0, bool resistsSurprise = false)
        {
            Character = character;
            TeamId = teamId;
            ControllerId = controllerId;
            Actions = actions == null ? Array.Empty<BattleActionDataSO>() :
                new List<BattleActionDataSO>(actions).AsReadOnly();
            Protection = protection ?? new BattleProtection();
            Weapon = weapon;
            OffHandWeapon = offHandWeapon;
            Cell = cell;
            PhysicalCounterBonus = physicalCounterBonus;
            MagicCounterBonus = magicCounterBonus;
            OpeningIntel = openingIntel;
            NormalAttackMagicBonus = Math.Max(0, normalAttackMagicBonus);
            ResistsSurprise = resistsSurprise;
        }
    }
}
