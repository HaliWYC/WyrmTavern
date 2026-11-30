using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;
using BodyPart = WyrmTavern.Characters.BodyPart;
using Object = UnityEngine.Object;

namespace WyrmTavern.Combat.Editor
{
    internal static class HunterAttackExample
    {
        private const string MenuPath = "Tools/Wyrm Tavern/Combat/猎人射击持盾敌人";

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(MenuPath)]
        public static void Run()
        {
            var host = EditorUtility.CreateGameObjectWithHideFlags("Hunter attack example", HideFlags.HideAndDontSave,
                typeof(BattleManager));
            var bow = ScriptableObject.CreateInstance<WeaponDefinitionDataSO>();
            var sword = ScriptableObject.CreateInstance<WeaponDefinitionDataSO>();
            var shield = ScriptableObject.CreateInstance<ShieldDefinitionDataSO>();
            var chest = ScriptableObject.CreateInstance<ArmorDefinitionDataSO>();
            try
            {
                SetWeapon(bow, WeaponCategory.Ranged, WeaponGrip.OneHanded, 8, 1, SpecializationId.Bow, BowKind.Longbow);
                SetWeapon(sword, WeaponCategory.Melee, WeaponGrip.OneHanded, 6, 0, SpecializationId.Sword);
                SetProtection(shield, 2);
                SetProtection(chest, 3);
                var manager = host.GetComponent<BattleManager>();
                foreach (int seed in new[] { 1, 6, 4 })
                {
                    Shoot(manager, bow, shield, chest, seed, false);
                    Shoot(manager, bow, shield, chest, seed, true);
                }
                Shoot(manager, bow, shield, chest, 3, false, sword);
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(bow);
                Object.DestroyImmediate(sword);
                Object.DestroyImmediate(shield);
                Object.DestroyImmediate(chest);
            }
        }

        internal static void SetWeapon(WeaponDefinitionDataSO weapon, WeaponCategory category, WeaponGrip grip, int sides,
            int bonus, SpecializationId specialization = SpecializationId.None, BowKind bowKind = BowKind.None)
        {
            using var settings = new SerializedObject(weapon);
            settings.FindProperty("weaponCategory").intValue = (int)category;
            settings.FindProperty("bowKind").intValue = (int)bowKind;
            settings.FindProperty("normalAttackSpecialization").intValue = (int)specialization;
            settings.FindProperty("gripModes").intValue = (int)grip;
            settings.FindProperty("attackDiceCount").intValue = 1;
            settings.FindProperty("attackDieSides").intValue = sides;
            settings.FindProperty("attackDamageBonus").intValue = bonus;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        // Examples load real arrow instances through the same equipment and pack APIs as the player.
        internal static QuiverItemDetails LoadQuiver(CharacterDetails hunter, int ordinary, int fire = 0)
        {
            if (hunter.Equipment.Quiver == null)
            {
                var definition = AssetDatabase.LoadAssetAtPath<QuiverDefinitionDataSO>("Assets/GameData/Item/Equipment/HunterQuiver.asset");
                if (!hunter.Equipment.TryEquip(CharacterEquipmentSlot.MainHand, (QuiverItemDetails)definition.CreateItem()))
                    throw new InvalidOperationException("猎人无法装备箭袋。");
            }
            Load("OrdinaryArrow", ordinary);
            Load("FireArrow", fire);
            return hunter.Equipment.Quiver;

            void Load(string name, int count)
            {
                var definition = AssetDatabase.LoadAssetAtPath<ArrowDefinitionDataSO>($"Assets/GameData/Item/Equipment/Ammunition/{name}.asset");
                for (int i = 0; i < count; i++)
                {
                    var arrow = definition.CreateItem();
                    if (!hunter.Backpack.TryAdd(arrow) || !hunter.Equipment.TryLoadArrow(arrow))
                        throw new InvalidOperationException($"无法装入{name}。");
                }
            }
        }

        internal static void SetProtection(EquipmentDefinitionDataSO gear, int physicalResistance, ArmorSlot slot = ArmorSlot.Torso)
        {
            using var settings = new SerializedObject(gear);
            settings.FindProperty("protection").FindPropertyRelative("physicalResistance").intValue = physicalResistance;
            if (gear is ArmorDefinitionDataSO) settings.FindProperty("equipSlot").intValue = (int)slot;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Shoot(BattleManager manager, WeaponDefinitionDataSO bow, ShieldDefinitionDataSO shield,
            ArmorDefinitionDataSO chest, int seed, bool hasIntel, WeaponDefinitionDataSO guardSword = null)
        {
            bool veteran = guardSword != null;
            var hunter = new CharacterDetails("猎人", new CharacterAttributes(veteran ? 30 : 16, 10,
                veteran ? 30 : 10, 20, 10, 10));
            var guard = new CharacterDetails("持盾守卫", new CharacterAttributes(10, 10, 10, 10, veteran ? 30 : 14, 10));
            var shieldItem = (ShieldItemDetails)shield.CreateItem();
            var chestItem = (ArmorItemDetails)chest.CreateItem();
            if (!hunter.Equipment.TryEquip(CharacterEquipmentSlot.OffHand, (WeaponItemDetails)bow.CreateItem()) ||
                !guard.Equipment.TryEquip(CharacterEquipmentSlot.OffHand, shieldItem) ||
                !guard.Equipment.TryEquip(CharacterEquipmentSlot.Torso, chestItem) ||
                (veteran && !guard.Equipment.TryEquip(CharacterEquipmentSlot.MainHand, (WeaponItemDetails)guardSword.CreateItem())))
                throw new InvalidOperationException("猎人或守卫的装备位配置无效。");
            LoadQuiver(hunter, 1);
            var roster = new[] {
                new BattleParticipant(hunter, "hunter", cell: Vector2Int.zero,
                    openingIntel: hasIntel ? new BattleOpeningIntel(guard.InstanceId, BodyPart.Torso) : null),
                new BattleParticipant(guard, "guard", cell: new Vector2Int(2, 0))
            };

            if (!manager.TryBeginBattle(roster, out var reason, seed)) throw new InvalidOperationException(reason);
            if (manager.CurrentActorId == guard.InstanceId)
            {
                var wait = manager.Submit(new BattleActionRequest(manager.BattleId, manager.TurnNumber,
                    guard.InstanceId, null, BattleManager.PassActionId));
                if (!wait.Accepted) throw new InvalidOperationException(wait.Reason);
            }

            var result = manager.Submit(new BattleActionRequest(manager.BattleId, manager.TurnNumber,
                hunter.InstanceId, guard.InstanceId, BattleManager.NormalAttackActionId, BodyPart.Torso));
            if (!result.Accepted) throw new InvalidOperationException(result.Reason);
            var shot = result.NormalAttack;
            string encounter = veteran ? "破甲与反击，猎人力量与智力 30、守卫体魄 30，相距两格" :
                hasIntel ? "酒馆情报揭示躯干破绽" : "无情报";
            var log = new StringBuilder($"猎人射击持盾守卫的躯干（{encounter}，种子 {seed}）\n");
            log.AppendLine($"命中率 {shot.HitChancePercent}%　d20 掷出 {shot.HitRoll}，需要 ≥{shot.HitTargetRoll}　{(shot.Hit ? "命中" : "落空")}");
            if (shot.Hit)
            {
                string confirm = shot.ConfirmationRoll.HasValue ? $"　确认骰 {shot.ConfirmationRoll}" : "";
                log.AppendLine($"暴击率 {shot.CriticalChancePercent}%　暴击骰 {shot.CriticalRoll}{confirm}　{(shot.Critical ? "暴击" : "普通命中")}");
                log.AppendLine($"伤害骰 {shot.DamageRolls.Count}d{shot.DieSides} [{string.Join(", ", shot.DamageRolls)}] + 物攻 {shot.PhysicalAttack} + 猎弓加值 {shot.WeaponDamageBonus} + 武器熟练 {shot.SpecializationDamageBonus} = {shot.PhysicalRawDamage}");
                var mitigation = shot.Protection.Value;
                log.AppendLine($"盾挡 {mitigation.Shield.PhysicalBlocked}，盾后余伤 {shot.RawDamage - mitigation.Shield.PhysicalBlocked}，盾耐久 {mitigation.Shield.DurabilityBefore} → {mitigation.Shield.DurabilityAfter}");
                string chestAction = shot.ExploitedOpening ? "绕过胸甲" : $"胸甲挡 {mitigation.Armor.PhysicalBlocked}";
                log.AppendLine($"{chestAction}，胸甲耐久 {mitigation.Armor.DurabilityBefore} → {mitigation.Armor.DurabilityAfter}");
                if (mitigation.Armor.ArmorBreakExtraWear > 0)
                    log.AppendLine($"本击胸甲磨损中，破甲额外造成 {mitigation.Armor.ArmorBreakExtraWear} 点磨损");
                log.AppendLine($"自身物防抵消 {mitigation.SelfDefenseApplied}，防护后伤害 {mitigation.DamageAfterDefense}");
            }
            else
                log.AppendLine($"盾耐久 {shieldItem.Durability.Current}，胸甲耐久 {chestItem.Durability.Current}");
            log.AppendLine($"守卫生命 {shot.HitPointsBefore} → {shot.HitPointsAfter}，躯干伤势 +{shot.InjuryApplied}（其中破绽额外 +{shot.ExtraInjury}）");
            if (shot.ConsumedOpening.HasValue)
                log.AppendLine($"原躯干破绽已消耗，当前目标破绽{(manager.GetOpening(guard.InstanceId).HasValue ? "存在" : "为空")}");
            if (shot.Counterattack != null)
            {
                var counter = shot.Counterattack;
                log.AppendLine($"物理反击率 {counter.PhysicalChancePercent}%，d200 掷出 {counter.PhysicalRoll}，{(counter.Triggered ? "触发" : "未触发")}");
                if (counter.Triggered)
                {
                    var partName = counter.BodyPart switch
                    {
                        BodyPart.Head => "头部", BodyPart.Torso => "躯干", BodyPart.Hands => "手部",
                        BodyPart.Feet => "足部", BodyPart.Tail => "尾部", _ => "未知"
                    };
                    log.AppendLine($"反击部位 {partName}，武器骰 [{string.Join(", ", counter.DamageRolls)}]，物理伤害 {counter.PhysicalRawDamage}");
                    log.AppendLine($"猎人生命 {counter.HitPointsBefore} → {counter.HitPointsAfter}，猎人伤势进度合计 {hunter.Injuries.Sum(i => i.InjuryProgress)}");
                }
            }
            Debug.Log(log.ToString());
            manager.EndBattle();
        }
    }
}
