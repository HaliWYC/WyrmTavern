using System.Linq;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;
using BodyPart = WyrmTavern.Characters.BodyPart;

namespace WyrmTavern.Combat.Editor
{
    internal static class BattleCounterattackChecks
    {
        internal static void Run(BattleRegressionSuite suite)
        {
            suite.Case("反击恰好打中破绽，盾甲照常减伤且不连锁", CounterHitsOpening);
            suite.Case("单独由反击扣血不会产生轮末破绽检定", CounterDamageDoesNotRevealOpening);
            suite.Case("反击伤害不会盖过此前的主动伤害来源", CounterPreservesPriorDamageSource);
            suite.Case("反击距离、落空、解锁门槛与检定失败", CheckCounterEligibility);
            suite.Case("同一轮连续两次主动命中可以各自反击", CheckMultipleCounters);
            suite.Case("混合攻击引发一次物法回击", CheckMixedCounter);
            suite.Case("纯法术受击只掷法术反击骰", CheckMagicCounter);
            suite.Case("双持取最大、均值及主手，保留固定加值和效果", CheckCounterWeapon);
            suite.Case("主动伤害击倒目标与被动反击击倒攻击者", CheckKnockouts);
        }

        private static void CounterHitsOpening(BattleRegressionCase c)
        {
            var hunter = c.Character("猎人", strength: 30, intelligence: 30, perception: 20, constitution: 25);
            var guard = c.Character("守卫", strength: 30, dexterity: 30, intelligence: 30, constitution: 30);
            var hunterShield = c.Shield(physical: 1);
            var hunterArmor = c.Armor(ArmorSlot.Torso, physical: 1);
            var guardShield = c.Shield(physical: 20);

            // Seed 146 hits and counters, rolls Torso, and would also pass a second counter roll if one were made.
            c.Start(146, BattleParticipant.ForScriptedLoadout(hunter, "猎人方", weapon: c.Weapon(bonus: 1),
                protection: new BattleProtection(hunterShield, new[] { hunterArmor }), cell: Vector2Int.zero,
                physicalCounterBonus: 120),
                BattleParticipant.ForScriptedLoadout(guard, "守卫方", weapon: c.Weapon(sides: 6, bonus: 2),
                    protection: new BattleProtection(guardShield), cell: new Vector2Int(2, 2),
                    openingIntel: new BattleOpeningIntel(hunter.InstanceId, BodyPart.Torso)));

            c.AdvanceTo(hunter);
            var opening = c.Manager.GetOpening(hunter.InstanceId);
            c.Expect(opening?.BodyPart == BodyPart.Torso && opening.Value.FromIntel, "猎人躯干已有破绽");
            var attack = c.Attack(hunter, guard);
            c.Expect(attack.Hit && attack.HitPointsBefore == attack.HitPointsAfter && attack.InjuryApplied == 0,
                "主动攻击被盾完全挡住");
            c.Equal(99, guardShield.Durability.Current, "主动命中仍磨损守卫的盾牌");

            var counter = attack.Counterattack;
            c.Expect(counter?.PhysicalTriggered == true && counter.BodyPart == opening.Value.BodyPart,
                "守卫触发物理反击且随机选到已有破绽的部位");
            c.Equal<int?>(30, counter.PhysicalRoll, "反击骰点");
            c.Equal(7, counter.PhysicalRawDamage, "武器骰 5 + 固定 2，力量物攻未计入");
            c.Equal(1, counter.PhysicalProtection.Value.Shield.PhysicalBlocked, "反击照常读取盾牌");
            c.Equal(1, counter.PhysicalProtection.Value.Armor.PhysicalBlocked, "反击照常读取破绽所在部位的护甲");
            c.Equal(3, counter.PhysicalProtection.Value.SelfDefenseApplied, "反击照常读取自身物防");
            c.Equal(2, counter.HitPointsBefore - counter.HitPointsAfter, "反击实际扣血");
            c.Equal(58, hunter.CurrentHitPoints, "反击生命变化已写入角色");
            c.Equal(100, hunterShield.Durability.Current, "反击不磨盾牌");
            c.Equal(100, hunterArmor.Durability.Current, "反击不磨护甲");
            c.Expect(hunter.Injuries.All(injury => injury.InjuryProgress == 0 && injury.InjuryStackCount == 0), "反击不累计伤势");
            c.Expect(guard.CurrentHitPoints == guard.MaxHitPoints && c.Manager.InBattle, "高伤害的第二次反击没有连锁");
            c.Expect(c.Manager.GetOpening(hunter.InstanceId)?.SourceId == opening.Value.SourceId &&
                     c.Manager.GetOpening(hunter.InstanceId)?.ExpiresAfterRound == opening.Value.ExpiresAfterRound,
                "原破绽的发现者与到期轮均保留");
            c.Note("守卫的反击骰为 30，抽中已有破绽的躯干。7 点原伤经盾 1、胸甲 1、自身物防 3 后扣猎人 2 点生命。盾甲耐久仍各 100，伤势 0，破绽保留。");
        }

        private static void CounterDamageDoesNotRevealOpening(BattleRegressionCase c)
        {
            var hunter = c.Character("猎人", strength: 30, perception: 20);
            var guard = c.Character("守卫", dexterity: 30, perception: 30, constitution: 30);
            c.Start(146, BattleParticipant.ForScriptedLoadout(hunter, "猎人方", weapon: c.Weapon(), cell: Vector2Int.zero),
                BattleParticipant.ForScriptedLoadout(guard, "守卫方", weapon: c.Weapon(sides: 6),
                    protection: new BattleProtection(c.Shield(physical: 20)), cell: Vector2Int.one));
            var attack = c.Attack(hunter, guard);
            c.Equal(0, attack.HitPointsBefore - attack.HitPointsAfter, "正向攻击没有实际伤害");
            c.Expect(attack.Counterattack?.Triggered == true && hunter.CurrentHitPoints < hunter.MaxHitPoints,
                "持有弱点发现能力的守卫通过反击扣血");
            c.Pass(guard);
            c.Equal(2, c.Manager.Round, "已完成本轮");
            c.Equal(0, c.Manager.LastOpeningChecks.Count, "反击扣血未登记为自然破绽伤害来源");
            c.Expect(c.Manager.GetOpening(hunter.InstanceId) == null, "没有为猎人揭示开场外的破绽");
        }

        private static void CounterPreservesPriorDamageSource(BattleRegressionCase c)
        {
            var hunter = c.Character("猎人", strength: 30, perception: 20);
            var striker = c.Character("守卫队友", strength: 30, perception: 25);
            var guard = c.Character("守卫", perception: 30, constitution: 30);
            var strike = c.Action("固定打击", BattleActionKind.PhysicalDamage, 3);
            c.Prepare(striker, strike);
            c.Start(5, new BattleParticipant(striker, "守卫方", actions: new[] { strike }, cell: Vector2Int.up),
                BattleParticipant.ForScriptedLoadout(hunter, "猎人方", weapon: c.Weapon(), cell: Vector2Int.zero),
                BattleParticipant.ForScriptedLoadout(guard, "守卫方", weapon: c.Weapon(sides: 6),
                    protection: new BattleProtection(c.Shield(physical: 20)), cell: Vector2Int.right));
            c.Equal(-8, c.Use(striker, hunter, strike).HealthDelta, "守卫队友先主动扣血");
            var hit = c.Attack(hunter, guard);
            c.Expect(hit.Hit && hit.HitPointsBefore == hit.HitPointsAfter && hit.Counterattack?.PhysicalTriggered == true,
                "守卫全挡后反击");
            c.Equal(18, hunter.CurrentHitPoints, "猎人又因守卫的反击失去 4 点生命");
            c.Pass(guard);
            var check = c.Manager.LastOpeningChecks.Single();
            c.Equal(hunter.InstanceId, check.TargetId, "轮末检查受伤的猎人");
            c.Equal(striker.InstanceId, check.SourceId, "沿用先前的主动伤害者");
            c.Equal(25, check.ChancePercent, "采用主动伤害者而非反击者的感知");
            c.Expect(check.RevealedPart.HasValue && c.Manager.GetOpening(hunter.InstanceId)?.SourceId == striker.InstanceId,
                "破绽记录主动伤害者");
        }

        private static void CheckCounterEligibility(BattleRegressionCase c)
        {
            var cases = new (Vector2Int? Cell, int Seed, int Constitution, int Willpower, bool Hit,
                float? Chance, int? Roll, bool Triggered)[]
            {
                (Vector2Int.right, 3, 30, 10, true, 25f, 37, true),
                (new Vector2Int(2, 2), 3, 35, 10, true, 25f, 37, true),
                (new Vector2Int(3, 1), 3, 30, 10, true, null, null, false),
                (null, 3, 30, 10, true, null, null, false),
                (Vector2Int.zero, 3, 30, 10, true, null, null, false),
                (Vector2Int.right, 19, 30, 10, false, null, null, false),
                (Vector2Int.right, 3, 19, 19, true, null, null, false),
                (Vector2Int.right, 3, 25, 10, true, 17.5f, 37, false),
                (Vector2Int.right, 3, 10, 20, true, 10f, 37, false)
            };
            foreach (var sample in cases)
            {
                var hunter = c.Character("猎人", strength: 30, perception: 20);
                var guard = c.Character("守卫", constitution: sample.Constitution, willpower: sample.Willpower);
                c.Start(sample.Seed, BattleParticipant.ForScriptedLoadout(hunter, "猎人方", weapon: c.Weapon(), cell: Vector2Int.zero),
                    BattleParticipant.ForScriptedLoadout(guard, "守卫方", weapon: c.Weapon(sides: 6), cell: sample.Cell));
                c.AdvanceTo(hunter);
                var hit = c.Attack(hunter, guard);
                string label = $"格位 {sample.Cell}，体魄 {sample.Constitution}，意志 {sample.Willpower}，种子 {sample.Seed}";
                c.Equal(sample.Hit, hit.Hit, $"{label} 的主动命中");
                c.Equal(sample.Chance, hit.Counterattack?.PhysicalChancePercent, $"{label} 的反击概率");
                c.Equal(sample.Roll, hit.Counterattack?.PhysicalRoll, $"{label} 的反击骰");
                c.Equal(sample.Triggered, hit.Counterattack?.Triggered == true, $"{label} 的反击结果");
                c.Expect(hit.Counterattack?.MagicRoll == null, $"{label} 纯物理攻击没有法术反击骰");
                c.Manager.EndBattle();
            }
        }

        private static void CheckMultipleCounters(BattleRegressionCase c)
        {
            var hunter = c.Character("猎人", strength: 30, perception: 20);
            var ally = c.Character("冒险者", strength: 30, perception: 20);
            var guard = c.Character("守卫", constitution: 30);
            var shield = c.Shield(physical: 20);
            c.Start(168, BattleParticipant.ForScriptedLoadout(hunter, "猎人方", weapon: c.Weapon(bonus: 1), cell: Vector2Int.zero),
                BattleParticipant.ForScriptedLoadout(ally, "猎人方", weapon: c.Weapon(bonus: 1), cell: Vector2Int.up),
                BattleParticipant.ForScriptedLoadout(guard, "守卫方", weapon: c.Weapon(sides: 6),
                    protection: new BattleProtection(shield), cell: Vector2Int.right));
            var first = c.Attack(hunter, guard);
            var second = c.Attack(ally, guard);
            c.Expect(first.Counterattack?.PhysicalRoll == 36 && first.Counterattack.PhysicalTriggered &&
                second.Counterattack?.PhysicalRoll == 25 && second.Counterattack.PhysicalTriggered, "同一轮两次独立反击都成功");
            c.Equal(1, c.Manager.Round, "两次回击发生在同一个战斗轮");
            c.Equal(25, hunter.CurrentHitPoints, "第一名攻击者受到回击");
            c.Equal(26, ally.CurrentHitPoints, "第二名攻击者受到回击");
            c.Equal(70, guard.CurrentHitPoints, "两次来袭均由守卫的盾挡住");
            c.Equal(98, shield.Durability.Current, "盾为两次主动攻击各磨损一点");
        }

        private static void CheckMixedCounter(BattleRegressionCase c)
        {
            foreach (int magicBonus in new[] { 0, 6 })
            {
                var hunter = c.Character("猎人", strength: 30, dexterity: 50, intelligence: 30, perception: 20, willpower: 14);
                var guard = c.Character("守卫", intelligence: 30, constitution: 30, willpower: 30);
                var shield = c.Shield(physical: 2, magic: 2);
                var chest = c.Armor(ArmorSlot.Torso, physical: 3, magic: 3);
                var boots = c.Armor(ArmorSlot.Feet, magic: 1);
                c.Start(27, BattleParticipant.ForScriptedLoadout(hunter, "猎人方", weapon: c.Weapon(bonus: 1),
                    protection: new BattleProtection(c.Shield(physical: 1, magic: 1), new[] { boots }),
                    normalAttackMagicBonus: 9, cell: Vector2Int.zero),
                    BattleParticipant.ForScriptedLoadout(guard, "守卫方", weapon: c.Weapon(sides: 6, bonus: 2),
                        protection: new BattleProtection(shield, new[] { chest }),
                        magicCounterBonus: magicBonus, cell: Vector2Int.right));

                var attack = c.Attack(hunter, guard);
                c.Equal(0, attack.HitPointsBefore - attack.HitPointsAfter, "物理与魔法分量均被防御吸收");
                c.Equal(99, shield.Durability.Current, "主动混伤附带的盾磨损只计算一次");
                var counter = attack.Counterattack;
                c.Expect(counter?.PhysicalTriggered == true && counter.MagicTriggered &&
                    counter.PhysicalRoll == 31 && counter.MagicRoll == 1, "两个伤害分量各自掷骰并同时触发");
                c.Expect(counter.DamageRolls.SequenceEqual(new[] { 2 }), "直接命中且只掷一次正常物理伤害骰");
                c.Equal<BodyPart?>(BodyPart.Feet, counter.BodyPart, "两个分量共享同一回击部位");
                c.Equal(3, counter.PhysicalProtection.Value.DamageAfterDefense, "物理分量单独减伤");
                c.Equal(magicBonus, counter.MagicRawDamage, "智力法强不进入法术反击");
                int expectedMagicDamage = magicBonus == 0 ? 0 : 3;
                c.Equal(expectedMagicDamage, counter.MagicProtection.Value.DamageAfterDefense, "法术分量单独经过盾、脚部甲与魔抗");
                c.Equal(30 - 3 - expectedMagicDamage, hunter.CurrentHitPoints, "两分量的净伤害在同一个动作中结算");
                c.Equal(100, boots.Durability.Current, "混合回击不降低护具耐久");
                c.Manager.EndBattle();
            }
        }

        private static void CheckMagicCounter(BattleRegressionCase c)
        {
            var hunter = c.Character("猎人", strength: 30);
            var guard = c.Character("守卫", constitution: 19, willpower: 25);
            var spell = c.Action("固定魔法攻击", BattleActionKind.MagicDamage, 6);
            c.Prepare(hunter, spell);
            c.Start(95, new BattleParticipant(hunter, "猎人方", actions: new[] { spell }, cell: Vector2Int.zero),
                new BattleParticipant(guard, "守卫方", magicCounterBonus: 5, cell: Vector2Int.right));
            c.AdvanceTo(hunter);
            var action = c.Use(hunter, guard, spell);
            var counter = action.AttackImpact.Counterattack;
            c.Expect(counter?.MagicTriggered == true && counter.PhysicalRoll == null && !counter.PhysicalTriggered,
                "纯法术伤害仅触发法术反击");
            c.Equal(17.5f, counter.MagicChancePercent, "意志 25 的法术反击率");
            c.Equal<int?>(35, counter.MagicRoll, "半百分点概率的最后一个成功骰面");
            c.Equal(25, hunter.CurrentHitPoints, "无实体武器也能施加固定法术反击");
        }

        private static void CheckCounterWeapon(BattleRegressionCase c)
        {
            var samples = new (int MainCount, int MainSides, int OffhandCount, int OffhandSides, bool ChooseMain)[]
            {
                (1, 8, 2, 6, false),
                (1, 12, 2, 6, false),
                (2, 6, 1, 12, true),
                (2, 6, 2, 6, true)
            };
            foreach (var sample in samples)
            {
                var hunter = c.Character("猎人", strength: 30, perception: 20);
                var guard = c.Character("守卫", strength: 30, constitution: 30);
                var mainWeapon = c.Weapon(sides: sample.MainSides, diceCount: sample.MainCount, bonus: 4);
                var offhand = c.Weapon(sides: sample.OffhandSides, diceCount: sample.OffhandCount, bonus: 7);
                var buff = c.Action("临时物攻", BattleActionKind.ApplyBuff, 3, BattleTargetRule.Self);
                c.Prepare(guard, buff);
                c.Start(3, BattleParticipant.ForScriptedLoadout(hunter, "猎人方", weapon: c.Weapon(), cell: Vector2Int.zero),
                    BattleParticipant.ForScriptedLoadout(guard, "守卫方", actions: new[] { buff }, weapon: mainWeapon, offHandWeapon: offhand,
                        physicalCounterBonus: 2, cell: Vector2Int.right));
                c.Use(guard, guard, buff);
                var counter = c.Attack(hunter, guard).Counterattack;
                c.Expect(counter?.PhysicalTriggered == true, "双持反击触发");
                var selected = sample.ChooseMain ? mainWeapon : offhand;
                c.Equal(selected.InstanceId, counter.WeaponInstanceId, "先比较最大值，再比较均值，完全平手取主手");
                c.Equal(selected.WeaponDefinition.AttackDiceCount, counter.DamageRolls.Count, "只掷选中武器的伤害骰");
                c.Equal(counter.DamageRolls.Sum() + selected.WeaponDefinition.AttackDamageBonus + 2 + 3,
                    counter.PhysicalRawDamage, "加计武器固定值、反击加值与当前物攻效果，排除力量");
                c.Manager.EndBattle();
            }
        }

        private static void CheckKnockouts(BattleRegressionCase c)
        {
            var hunter = c.Character("猎人", strength: 30, perception: 20);
            var guard = c.Character("守卫", constitution: 30);
            c.Start(3, BattleParticipant.ForScriptedLoadout(hunter, "猎人方", weapon: c.Weapon(bonus: 100), cell: Vector2Int.zero),
                BattleParticipant.ForScriptedLoadout(guard, "守卫方", weapon: c.Weapon(sides: 6), cell: Vector2Int.right));
            var attack = c.Attack(hunter, guard);
            c.Expect(guard.IsDown && attack.Counterattack == null && c.Manager.WinningTeamId == "猎人方",
                "被主动伤害击倒的一方不能反击");

            hunter = c.Character("另一名猎人", strength: 30, perception: 20);
            guard = c.Character("另一名守卫", constitution: 30);
            c.Start(3, BattleParticipant.ForScriptedLoadout(hunter, "猎人方", weapon: c.Weapon(), cell: Vector2Int.zero),
                BattleParticipant.ForScriptedLoadout(guard, "守卫方", weapon: c.Weapon(sides: 6, bonus: 100), cell: Vector2Int.right));
            attack = c.Attack(hunter, guard);
            c.Expect(attack.Counterattack?.HitPointsAfter == 0 && hunter.IsDown && hunter.Health == 99,
                "致倒反击只扣除剩余生命与一次倒地损失");
            c.Expect(!c.Manager.InBattle && c.Manager.WinningTeamId == "守卫方" &&
                hunter.Injuries.All(injury => injury.InjuryProgress == 0), "反击可结束战斗，仍不累计伤势");
        }
    }
}
