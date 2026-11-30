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
    internal static class RoundOpeningExample
    {
        private const string MenuPath = "Tools/Wyrm Tavern/Combat/两人攻击持盾守卫的轮末破绽";
        private const int Seed = 92;

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(MenuPath)]
        public static void Run()
        {
            var host = EditorUtility.CreateGameObjectWithHideFlags("Round opening example", HideFlags.HideAndDontSave,
                typeof(BattleManager));
            var bow = ScriptableObject.CreateInstance<WeaponDefinitionDataSO>();
            var blade = ScriptableObject.CreateInstance<WeaponDefinitionDataSO>();
            var shield = ScriptableObject.CreateInstance<ShieldDefinitionDataSO>();
            var chest = ScriptableObject.CreateInstance<ArmorDefinitionDataSO>();
            var helmet = ScriptableObject.CreateInstance<ArmorDefinitionDataSO>();
            try
            {
                HunterAttackExample.SetWeapon(bow, WeaponCategory.Ranged, WeaponGrip.OneHanded, 8, 1, bowKind: BowKind.Longbow);
                HunterAttackExample.SetProtection(shield, 2);
                HunterAttackExample.SetProtection(chest, 3);
                HunterAttackExample.SetProtection(helmet, 4, ArmorSlot.Head);
                var manager = host.GetComponent<BattleManager>();
                foreach (int weaponBonus in new[] { 6, 0 })
                {
                    HunterAttackExample.SetWeapon(blade, WeaponCategory.Melee, WeaponGrip.OneHanded, 4, weaponBonus);
                    RunEncounter(manager, bow, blade, shield, chest);
                    manager.EndBattle();
                }

                HunterAttackExample.SetWeapon(blade, WeaponCategory.Melee, WeaponGrip.OneHanded, 4, 6);
                foreach (var followUpPart in new[] { BodyPart.Head, BodyPart.Torso })
                {
                    RunEncounter(manager, bow, blade, shield, chest, helmet, followUpPart);
                    manager.EndBattle();
                }
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(bow);
                Object.DestroyImmediate(blade);
                Object.DestroyImmediate(shield);
                Object.DestroyImmediate(chest);
                Object.DestroyImmediate(helmet);
            }
        }

        private static void RunEncounter(BattleManager manager, WeaponDefinitionDataSO bow, WeaponDefinitionDataSO blade,
            ShieldDefinitionDataSO shield, ArmorDefinitionDataSO chest, ArmorDefinitionDataSO helmet = null,
            BodyPart? followUpPart = null)
        {
            var hunter = new CharacterDetails("猎人", new CharacterAttributes(16, followUpPart.HasValue ? 30 : 10, 10, 20, 10, 10));
            var adventurer = new CharacterDetails("冒险者", new CharacterAttributes(10, 10, 10, 30, 10, 10));
            var guard = new CharacterDetails("守卫", new CharacterAttributes(10, 10, 10, 10, 14, 10));
            var chestItem = (ArmorItemDetails)chest.CreateItem();
            var helmetItem = helmet ? (ArmorItemDetails)helmet.CreateItem() : null;
            if (!hunter.Equipment.TryEquip(CharacterEquipmentSlot.OffHand, (WeaponItemDetails)bow.CreateItem()) ||
                !adventurer.Equipment.TryEquip(CharacterEquipmentSlot.MainHand, (WeaponItemDetails)blade.CreateItem()) ||
                !guard.Equipment.TryEquip(CharacterEquipmentSlot.OffHand, (ShieldItemDetails)shield.CreateItem()) ||
                !guard.Equipment.TryEquip(CharacterEquipmentSlot.Torso, chestItem) ||
                (helmetItem != null && !guard.Equipment.TryEquip(CharacterEquipmentSlot.Head, helmetItem)))
                throw new InvalidOperationException("参与破绽测试的角色装备有误。");
            HunterAttackExample.LoadQuiver(hunter, 2);
            var roster = new[] {
                new BattleParticipant(hunter, "party"),
                new BattleParticipant(adventurer, "party"),
                new BattleParticipant(guard, "guard")
            };
            if (!manager.TryBeginBattle(roster, out var reason, Seed)) throw new InvalidOperationException(reason);
            var log = new StringBuilder($"无酒馆情报 · 冒险者武器 1d4 + {blade.AttackDamageBonus} · 种子 {Seed}\n");
            if (followUpPart.HasValue)
                log.AppendLine($"队友利用破绽对照 · 猎人灵巧 {hunter.Attributes.Dexterity} · 冒险者灵巧 {adventurer.Attributes.Dexterity} · 守卫头盔物抗 {helmet.Protection.PhysicalResistance}");
            log.AppendLine($"第1轮开场，守卫破绽{Describe(manager.GetOpening(guard.InstanceId))}");
            foreach (var attacker in new[] { hunter, adventurer })
            {
                var shot = Attack(manager, attacker, guard, BodyPart.Torso);
                AppendImpact(log, attacker.DisplayName, shot, "胸甲");
            }
            Pass(manager, guard.InstanceId);

            var check = manager.LastOpeningChecks.Single(c => c.TargetId == guard.InstanceId);
            var source = roster.Single(p => p.Character.InstanceId == check.SourceId).Character;
            var opening = manager.GetOpening(guard.InstanceId);
            string outcome = opening.HasValue ? $"发现{Describe(opening)}破绽" : "未发现破绽";
            log.AppendLine($"第{check.Round}轮末由{source.DisplayName}判定，感知 {check.Perception}，" +
                $"概率 {check.ChancePercent}%，d100 掷出 {check.Roll}，{outcome}");
            if (followUpPart is BodyPart part)
            {
                if (opening?.BodyPart != BodyPart.Head || opening?.SourceId != adventurer.InstanceId)
                    throw new InvalidOperationException("示例需要冒险者在第1轮末发现守卫的头部破绽。");
                AppendFollowUp(log, manager, hunter, guard, part, helmetItem, chestItem);
            }
            else if (opening.HasValue)
            {
                // Inspect the live state before each of the three actors passes, including the last turn in round four.
                for (int round = 2; round <= 4; round++)
                {
                    if (manager.Round != round) throw new InvalidOperationException("轮次与演示出手顺序不一致。");
                    log.Append($"第{round}轮各人等待前");
                    foreach (var seat in roster)
                    {
                        log.Append($"　{seat.Character.DisplayName}：{Describe(manager.GetOpening(guard.InstanceId))}");
                        Pass(manager, seat.Character.InstanceId);
                    }
                    log.AppendLine();
                }
                log.Append($"第{manager.Round}轮开始，守卫破绽{Describe(manager.GetOpening(guard.InstanceId))}");
            }
            Debug.Log(log.ToString());
        }

        private static void AppendFollowUp(StringBuilder log, BattleManager manager, CharacterDetails hunter,
            CharacterDetails guard, BodyPart part, ArmorItemDetails helmet, ArmorItemDetails chest)
        {
            int helmetBefore = helmet.Durability.Current;
            int chestBefore = chest.Durability.Current;
            int injuryBefore = guard.Injuries.Single(injury => injury.BodyPart == part).InjuryProgress;
            var shot = Attack(manager, hunter, guard, part);
            log.AppendLine($"第2轮猎人瞄准{DescribePart(part)}，暴击骰 {shot.CriticalRoll}，伤害骰 [{string.Join(", ", shot.DamageRolls)}]");
            AppendImpact(log, hunter.DisplayName, shot, part == BodyPart.Head ? "头盔" : "胸甲");
            if (shot.ExploitedOpening)
                log.AppendLine("头部破绽命中，该击绕过头盔。");
            int injuryAfter = guard.Injuries.Single(injury => injury.BodyPart == part).InjuryProgress;
            log.AppendLine($"头盔耐久 {helmetBefore}→{helmet.Durability.Current}，胸甲耐久 {chestBefore}→{chest.Durability.Current}");
            log.AppendLine($"{DescribePart(part)}伤势进度 {injuryBefore}→{injuryAfter}（额外 +{shot.ExtraInjury}）");
            log.Append($"消耗的破绽：{Describe(shot.ConsumedOpening)}。第{manager.Round}轮内查询，守卫破绽{Describe(manager.GetOpening(guard.InstanceId))}。");
        }

        private static void AppendImpact(StringBuilder log, string attackerName, NormalAttackResult shot, string armorName)
        {
            var protection = shot.Protection ?? throw new InvalidOperationException("示例期望攻击命中。");
            log.AppendLine($"{attackerName}命中骰 {shot.HitRoll}，原伤 {shot.RawDamage}，" +
                $"盾挡 {protection.Shield.PhysicalBlocked}（耐久 {protection.Shield.DurabilityBefore}→{protection.Shield.DurabilityAfter}），" +
                $"{armorName}挡 {protection.Armor.PhysicalBlocked}（耐久 {protection.Armor.DurabilityBefore}→{protection.Armor.DurabilityAfter}），" +
                $"自身物防挡 {protection.SelfDefenseApplied}，守卫生命 {shot.HitPointsBefore}→{shot.HitPointsAfter}");
        }

        private static string Describe(BattleOpening? opening) =>
            opening.HasValue ? DescribePart(opening.Value.BodyPart) : "为空";

        private static string DescribePart(BodyPart part) => part switch
        {
            BodyPart.Head => "头部", BodyPart.Torso => "躯干", BodyPart.Hands => "手部",
            BodyPart.Feet => "足部", BodyPart.Tail => "尾部", _ => "未知部位"
        };

        private static NormalAttackResult Attack(BattleManager manager, CharacterDetails attacker, CharacterDetails target,
            BodyPart part) => Submit(manager, new BattleActionRequest(manager.BattleId, manager.TurnNumber,
                attacker.InstanceId, target.InstanceId, BattleManager.NormalAttackActionId, part)).NormalAttack;

        private static void Pass(BattleManager manager, string actorId) => Submit(manager,
            new BattleActionRequest(manager.BattleId, manager.TurnNumber, actorId, null, BattleManager.PassActionId));

        private static BattleActionResult Submit(BattleManager manager, BattleActionRequest request)
        {
            var result = manager.Submit(request);
            if (!result.Accepted) throw new InvalidOperationException(result.Reason);
            return result;
        }
    }
}
