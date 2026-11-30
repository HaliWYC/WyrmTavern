using System;
using System.Collections.Generic;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.Combat
{
    /// <summary>Authority-owned encounter information. The optional action catalog never grants an ability.</summary>
    public sealed class BattleParticipant
    {
        public CharacterDetails Character { get; }
        public string TeamId { get; }
        // Bound by the encounter on the authority. Null means local player or authority-run AI.
        public string ControllerId { get; }
        public IReadOnlyList<BattleActionDataSO> Actions { get; }
        public BattleProtection Protection { get; }
        private readonly bool explicitProtection;
        private bool scriptedLoadout;
        public WeaponItemDetails Weapon { get; }
        public WeaponItemDetails OffHandWeapon { get; }
        internal WeaponItemDetails NormalAttackWeapon => WeaponItemDetails.SelectNormalAttack(Weapon, OffHandWeapon);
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
            explicitProtection = protection != null;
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

        // Authored examples can assign gear to a temporary fighter who owns no equipment.
        // Persistent characters always use their own loadout, including in scripted encounters.
        public static BattleParticipant ForScriptedLoadout(CharacterDetails character, string teamId,
            IEnumerable<BattleActionDataSO> actions = null, BattleProtection protection = null,
            string controllerId = null, WeaponItemDetails weapon = null, Vector2Int? cell = null,
            WeaponItemDetails offHandWeapon = null, int physicalCounterBonus = 0, int magicCounterBonus = 0,
            BattleOpeningIntel? openingIntel = null, int normalAttackMagicBonus = 0, bool resistsSurprise = false) =>
            new BattleParticipant(character, teamId, actions, protection, controllerId, weapon, cell,
                offHandWeapon, physicalCounterBonus, magicCounterBonus, openingIntel, normalAttackMagicBonus,
                resistsSurprise) { scriptedLoadout = true };

        internal bool TrySnapshot(out BattleParticipant snapshot, out string reason)
        {
            snapshot = null;
            var equipment = Character.Equipment;
            if (!equipment.IsValid)
            {
                reason = "角色装备实物或装备位无效。";
                return false;
            }
            var main = Weapon;
            var off = OffHandWeapon;
            var protection = Protection;
            // Older encounters passed a lone bow as the primary weapon.
            if (main?.WeaponDefinition?.IsBow == true && off == null)
                (main, off) = (null, main);
            if (!scriptedLoadout || !equipment.IsEmpty)
            {
                var armor = equipment.GetArmor();
                if ((main != null && main != equipment.MainHandWeapon) ||
                    (off != null && off != equipment.OffHandWeapon) ||
                    (explicitProtection && !protection.Matches(equipment.Shield, armor)))
                {
                    reason = "遭遇提供的装备与角色实物不匹配。";
                    return false;
                }
                main = equipment.MainHandWeapon;
                off = equipment.OffHandWeapon;
                protection = new BattleProtection(equipment.Shield, armor);
            }
            else if (main?.WeaponDefinition?.IsBow == true ||
                     (off?.WeaponDefinition?.IsBow == true && (main != null || protection.HasShield)))
            {
                reason = "持弓时左手装备弓，右手仅可装备箭袋。";
                return false;
            }
            snapshot = new BattleParticipant(Character, TeamId, Actions, protection, ControllerId, main, Cell,
                off, PhysicalCounterBonus, MagicCounterBonus, OpeningIntel, NormalAttackMagicBonus,
                ResistsSurprise || Character.Traits.ResistsSurprise);
            reason = null;
            return true;
        }

        internal bool MeetsEquipmentRequirement(SpecializationId required) =>
            required == SpecializationId.None || (required == SpecializationId.Shield ? Protection.HasShield :
                Weapon?.WeaponDefinition?.NormalAttackSpecialization == required ||
                OffHandWeapon?.WeaponDefinition?.NormalAttackSpecialization == required);
    }
}
