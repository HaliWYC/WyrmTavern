using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.Combat.Editor
{
    internal static class BattleOpeningChecks
    {
        private const int Seed = 92;

        internal static void Run(BattleRegressionSuite suite)
        {
            suite.Case("无情报，最后实际伤害者发现破绽并持续三个整轮",
                test => LastDamage(test, 6, 30, 10, 0, 1, true, true));
            suite.Case("后手全被盾挡，仍由前一名实际伤害者判定",
                test => LastDamage(test, 0, 30, 10, 0, 0, true, false));
            suite.Case("后手落空，保留此前实际伤害者",
                test => LastDamage(test, 6, 30, 10, -20, 0, true, false));
            suite.Case("两击全被盾挡，轮末没有破绽检定",
                test => LastDamage(test, 0, 30, 10, 0, -1, false, false));
            suite.Case("最后伤害者不合资格，轮末不会改用前一人",
                test => LastDamage(test, 6, 19, 19, 2, -1, true, false));
            suite.Case("灵巧达到20也能判定，感知仍决定成功率",
                test => LastDamage(test, 6, 10, 20, 3, 1, true, false));
            suite.Case("同一来源一轮只判定一个目标，首次失败也计入", OneCheckPerSource);
            suite.Case("首次用酒馆情报揭示的破绽，属性不足也能绕过部位甲",
                test => IntelAttack(test, BodyPart.Head, 0, 2, 2));
            suite.Case("瞄准破绽但全被盾挡，破绽照样消耗且无伤势",
                test => IntelAttack(test, BodyPart.Head, 3, 2, 0));
            suite.Case("瞄准破绽射偏，破绽照样消耗且装备无损",
                test => IntelAttack(test, BodyPart.Head, 0, -20, 0));
            suite.Case("默认躯干部位会消耗躯干破绽，显式瞄准才穿甲",
                test => IntelAttack(test, null, 0, 2, 0));
            suite.Case("开场情报占用首轮一次发现机会", IntelUsesOpportunity);
            suite.Case("攻击其他人、治疗与等待不会消耗现有标记", NonAttackKeepsOpening);
            suite.Case("开场情报必须指向真实存在的身体部位", IntelRequiresExistingPart);
            suite.Case("队友瞄准头部破绽绕过头盔，按自己的灵巧累计伤势",
                test => AllyFollowUp(test, BodyPart.Head, 30, 10, 8));
            suite.Case("互换队友灵巧，伤势增幅跟随打出这一击的人",
                test => AllyFollowUp(test, BodyPart.Head, 10, 30, 4));
            suite.Case("队友改打躯干，原头部破绽立即消失",
                test => AllyFollowUp(test, BodyPart.Torso, 30, 10, 0));
        }

        private static void LastDamage(BattleRegressionCase test, int bonus, int perception, int dexterity,
            int accuracy, int expectedSource, bool hunterDealsDamage, bool waitForExpiry)
        {
            var hunter = test.Character("猎人", strength: 16, perception: 20);
            var adventurer = test.Character("冒险者", perception: perception, dexterity: dexterity);
            var guard = test.Character("守卫", constitution: 14);
            var shield = test.Shield(physical: 2);
            var armor = test.Armor(ArmorSlot.Torso, physical: 3);
            test.Start(Seed,
                BattleParticipant.ForScriptedLoadout(hunter, "party", weapon: test.Weapon(bonus: hunterDealsDamage ? 1 : -9)),
                BattleParticipant.ForScriptedLoadout(adventurer, "party", weapon: test.Weapon(sides: 4, bonus: bonus, accuracy: accuracy)),
                BattleParticipant.ForScriptedLoadout(guard, "guard", protection: new BattleProtection(shield, new[] { armor })));

            test.Expect(test.Manager.GetOpening(guard.InstanceId) == null, "无情报时开场没有破绽");
            var first = test.Attack(hunter, guard);
            test.Expect(first.Hit && first.ConsumedOpening == null && !first.ExploitedOpening, "首箭正常命中");
            test.Equal(hunterDealsDamage ? 6 : 0, Damage(first), "猎人实际扣血");

            int shieldBefore = shield.Durability.Current;
            int armorBefore = armor.Durability.Current;
            var last = test.Attack(adventurer, guard);
            if (accuracy == -20)
            {
                test.Expect(!last.Hit && !last.Protection.HasValue, "后手落空未结算防护");
                test.Equal(shieldBefore, shield.Durability.Current, "落空不磨损盾牌");
            }
            else if (bonus == 0)
            {
                test.Expect(last.Hit && last.RawDamage == last.Protection.Value.Shield.PhysicalBlocked,
                    "后手的全部伤害由盾牌挡住");
                test.Equal(shieldBefore - 1, shield.Durability.Current, "全挡仍磨损盾牌");
                test.Equal(armorBefore, armor.Durability.Current, "全挡没有打到胸甲");
            }
            else
            {
                test.Equal(2, Damage(last), "后手打穿防护，实际扣血");
            }
            test.Expect(test.Manager.Round == 1 && test.Manager.GetOpening(guard.InstanceId) == null &&
                test.Manager.LastOpeningChecks.Count == 0, "出手结束后等整轮结算");

            test.Pass(guard);
            test.Equal(2, test.Manager.Round, "守卫结束后进入下一整轮");
            var checks = test.Manager.LastOpeningChecks;
            test.Equal(expectedSource < 0 ? 0 : 1, checks.Count, "轮末实际 d100 次数");
            if (expectedSource < 0)
            {
                test.Expect(test.Manager.GetOpening(guard.InstanceId) == null, "无人符合条件时没有标记");
                return;
            }

            var check = checks[0];
            var source = expectedSource == 0 ? hunter : adventurer;
            test.Equal(source.InstanceId, check.SourceId, "检定读取最后造成生命损失的人");
            test.Equal(source.Attributes.Perception, check.Perception, "检定读取实际来源的感知");
            int chance = perception == 30 && expectedSource == 1 ? 35 : 15;
            test.Equal(chance, check.ChancePercent, "检定成功率");
            if (accuracy != -20)
                test.Equal(20, check.Roll, "命中分支使用同一个轮末骰点");
            test.Equal(check.Roll <= chance, check.RevealedPart.HasValue, "发现结果与轮末骰点一致");
            test.Equal(check.RevealedPart, test.Manager.GetOpening(guard.InstanceId)?.BodyPart, "战报与实际标记一致");

            if (!waitForExpiry) return;

            test.Expect(check.Round == 1 && check.TargetId == guard.InstanceId && check.RevealedPart == BodyPart.Head,
                "第1轮末 d100 成功发现头部破绽");
            foreach (int round in new[] { 2, 3, 4 })
            {
                foreach (var actor in new[] { hunter, adventurer, guard })
                {
                    var marker = test.Manager.GetOpening(guard.InstanceId);
                    test.Expect(test.Manager.Round == round && marker?.BodyPart == BodyPart.Head &&
                        marker?.SourceId == source.InstanceId && marker?.FromIntel == false && marker?.ExpiresAfterRound == 4,
                        "三个整轮中每人行动前均保留同一个破绽");
                    test.Pass(actor);
                }
                test.Equal(0, test.Manager.LastOpeningChecks.Count, "没有新伤害时不会重新检定");
            }
            test.Expect(test.Manager.Round == 5 && test.Manager.GetOpening(guard.InstanceId) == null, "第5轮开始时破绽消失");
            test.Expect(checks.Count == 1 && checks[0].RevealedPart == BodyPart.Head, "之前的轮末检查历史仍可复核");
        }

        private static void IntelAttack(BattleRegressionCase test, BodyPart? aim, int shieldResistance, int accuracy,
            int expectedDamage)
        {
            var hunter = test.Character("猎人", strength: 16);
            var spare = test.Character("同行者");
            var guard = test.Character("守卫", constitution: 14);
            var shield = test.Shield(physical: shieldResistance);
            var slot = aim.HasValue ? ArmorSlot.Head : ArmorSlot.Torso;
            var armor = test.Armor(slot, physical: 10);
            var markedPart = aim ?? BodyPart.Torso;
            test.Start(Seed,
                BattleParticipant.ForScriptedLoadout(hunter, "party",
                    weapon: test.Weapon(sides: 2, bonus: -2, accuracy: accuracy),
                    openingIntel: new BattleOpeningIntel(guard.InstanceId, markedPart)),
                new BattleParticipant(spare, "party"),
                BattleParticipant.ForScriptedLoadout(guard, "guard", protection: new BattleProtection(shield, new[] { armor })));

            var before = test.Manager.GetOpening(guard.InstanceId);
            test.Expect(before?.FromIntel == true && before?.BodyPart == markedPart &&
                before?.SourceId == hunter.InstanceId && before?.ExpiresAfterRound == 3,
                "未出手前即可读取开场情报，截止第3整轮");
            var invalidRequest = new BattleActionRequest(test.Manager.BattleId, test.Manager.TurnNumber, hunter.InstanceId,
                guard.InstanceId, BattleManager.NormalAttackActionId, BodyPart.Tail);
            test.Expect(!test.Manager.Submit(invalidRequest).Accepted && test.Manager.GetOpening(guard.InstanceId).HasValue,
                "无效攻击申请不消耗破绽");

            var shot = test.Attack(hunter, guard, aim);
            test.Equal(accuracy >= 0, shot.Hit, "测试箭的命中结果");
            test.Equal(expectedDamage, Damage(shot), "测试箭实际扣血");
            test.Expect(shot.ConsumedOpening?.BodyPart == markedPart && test.Manager.GetOpening(guard.InstanceId) == null,
                "一次获准的攻击当场移除标记");
            test.Equal(shot.Hit && aim.HasValue, shot.ExploitedOpening, "仅显式瞄准且命中的攻击利用破绽");
            test.Equal(expectedDamage / 2, shot.ExtraInjury, "情报攻击的额外伤势只依据实际扣血");
            test.Equal(expectedDamage + expectedDamage / 2, test.Injury(guard, markedPart).InjuryProgress,
                "人物部位的实际伤势进度");
            test.Equal(shot.Hit && shieldResistance > 0 ? 99 : 100, shield.Durability.Current, "仅抵挡来袭时磨损盾牌");
            test.Equal(shot.Hit && !aim.HasValue ? 99 : 100, armor.Durability.Current, "未利用破绽时才磨损部位甲");
        }

        private static void IntelUsesOpportunity(BattleRegressionCase test)
        {
            var hunter = test.Character("猎人", strength: 16, perception: 20);
            var companion = test.Character("同行者");
            var guard = test.Character("守卫");
            var strike = test.Action("opening-strike", BattleActionKind.PhysicalDamage, 1);
            test.Prepare(hunter, strike);
            test.Start(Seed,
                new BattleParticipant(hunter, "party", actions: new[] { strike },
                    openingIntel: new BattleOpeningIntel(guard.InstanceId, BodyPart.Torso)),
                new BattleParticipant(companion, "party"),
                new BattleParticipant(guard, "guard"));

            test.Expect(test.Use(hunter, guard, strike, BodyPart.Torso).HealthDelta < 0, "第一轮实际打伤守卫");
            test.AdvanceTo(hunter);
            test.Expect(test.Manager.Round == 2 && test.Manager.LastOpeningChecks.Count == 0,
                "使用开场情报后当轮没有自然发现掷骰");
            test.Expect(test.Use(hunter, guard, strike, BodyPart.Torso).HealthDelta < 0, "第二轮实际打伤守卫");
            test.AdvanceTo(hunter);
            test.Expect(test.Manager.Round == 3 && test.Manager.LastOpeningChecks.Single().SourceId == hunter.InstanceId,
                "下一整轮恢复正常的发现机会");
        }

        private static void NonAttackKeepsOpening(BattleRegressionCase test)
        {
            var hunter = test.Character("猎人", strength: 16, perception: 20);
            var other = test.Character("另一名守卫");
            var guard = test.Character("守卫");
            var heal = test.Action("opening-guard-heal", BattleActionKind.Heal, 3, BattleTargetRule.Self, manaCost: 1);
            var strike = test.Action("opening-other-strike", BattleActionKind.PhysicalDamage, 1);
            test.Prepare(hunter, strike);
            test.Prepare(guard, heal);
            test.Start(Seed,
                new BattleParticipant(hunter, "party", actions: new[] { strike },
                    openingIntel: new BattleOpeningIntel(guard.InstanceId, BodyPart.Head)),
                new BattleParticipant(other, "guard"),
                new BattleParticipant(guard, "guard", actions: new[] { heal }));

            test.Expect(test.Use(hunter, other, strike, BodyPart.Head).HealthDelta < 0, "主动攻击的是另一名敌人");
            test.Expect(test.Manager.GetOpening(guard.InstanceId)?.BodyPart == BodyPart.Head, "攻击其他人保留原标记");
            test.AdvanceTo(guard);
            int manaBefore = guard.CurrentMana;
            test.Use(guard, guard, heal);
            test.Equal(manaBefore - 1, guard.CurrentMana, "守卫确实执行了治疗行动");
            for (int round = 2; round <= 3; round++)
            {
                foreach (var actor in new[] { hunter, other, guard })
                {
                    var marker = test.Manager.GetOpening(guard.InstanceId);
                    test.Expect(test.Manager.Round == round && marker?.BodyPart == BodyPart.Head && marker?.ExpiresAfterRound == 3,
                        "治疗与等待之后仍保留同一个情报标记");
                    test.Pass(actor);
                }
            }
            test.Expect(test.Manager.Round == 4 && test.Manager.GetOpening(guard.InstanceId) == null,
                "开场情报于第4轮开始消失");
        }

        private static void IntelRequiresExistingPart(BattleRegressionCase test)
        {
            var hunter = test.Character("猎人");
            var guard = test.Character("守卫");
            var beast = test.Character("有尾野兽", hasTail: true);
            var badSource = new BattleParticipant(hunter, "party",
                openingIntel: new BattleOpeningIntel(guard.InstanceId, BodyPart.Tail));
            test.Expect(!test.Manager.TryBeginBattle(new[] { badSource, new BattleParticipant(guard, "guard") }, out _, Seed),
                "开场情报不能指向不存在的尾部");
            test.Expect(!test.Manager.InBattle, "无效情报不会创建战斗");
            test.Start(Seed,
                new BattleParticipant(hunter, "party", openingIntel: new BattleOpeningIntel(beast.InstanceId, BodyPart.Tail)),
                new BattleParticipant(beast, "guard"));
            test.Equal<BodyPart?>(BodyPart.Tail, test.Manager.GetOpening(beast.InstanceId)?.BodyPart, "有尾角色可以被标记尾部");
        }

        private static void AllyFollowUp(BattleRegressionCase test, BodyPart aim, int hunterDexterity,
            int adventurerDexterity, int extra)
        {
            var hunter = test.Character("猎人", strength: 16, perception: 20, dexterity: hunterDexterity);
            var adventurer = test.Character("冒险者", perception: 30, dexterity: adventurerDexterity);
            var guard = test.Character("守卫", constitution: 14);
            var shield = test.Shield(physical: 2);
            var chest = test.Armor(ArmorSlot.Torso, physical: 3);
            var helmet = test.Armor(ArmorSlot.Head, physical: 4);
            test.Start(Seed,
                BattleParticipant.ForScriptedLoadout(hunter, "party", weapon: test.Weapon(bonus: 1)),
                BattleParticipant.ForScriptedLoadout(adventurer, "party", weapon: test.Weapon(sides: 4, bonus: 6)),
                BattleParticipant.ForScriptedLoadout(guard, "guard", protection: new BattleProtection(shield, new[] { chest, helmet })));
            test.Attack(hunter, guard);
            test.Attack(adventurer, guard);
            test.Pass(guard);
            var marked = test.Manager.GetOpening(guard.InstanceId);
            test.Expect(marked?.BodyPart == BodyPart.Head && marked?.SourceId == adventurer.InstanceId && marked?.FromIntel == false,
                "队友在整轮结束时发现头部破绽");

            var shot = test.Attack(hunter, guard, aim);
            bool head = aim == BodyPart.Head;
            int actual = head ? 8 : 5;
            var protection = shot.Protection.Value;
            test.Expect(shot.Critical && shot.RawDamage == 11 && shot.DamageRolls.SequenceEqual(new[] { 3, 4 }), "不同瞄准方案使用相同骰点");
            test.Equal(actual, Damage(shot), "不同瞄准方案的实际扣血");
            test.Equal(extra, shot.ExtraInjury, "额外伤势按实际配对的灵巧计算");
            test.Equal(100, helmet.Durability.Current, "头盔本次不磨损");
            test.Expect(protection.Shield.PhysicalBlocked == 2 && shield.Durability.Current == 97, "盾牌照常挡伤害和磨损");
            test.Expect(shot.ExploitedOpening == head && shot.ConsumedOpening?.SourceId == adventurer.InstanceId &&
                test.Manager.GetOpening(guard.InstanceId) == null && test.Manager.Round == 2,
                "队友的头部标记两种出手都会即时消耗");
            test.Equal(head ? 0 : 3, protection.Armor.PhysicalBlocked, "只有瞄准破绽才绕过对应部位甲");
            test.Equal(head ? helmet.InstanceId : chest.InstanceId, protection.Armor.ItemId, "解析的是目标身上对应部位的实物");
            test.Equal(head ? 93 : 89, chest.Durability.Current, "胸甲随实际受击部位磨损");
            test.Equal(head ? actual + extra : 0, test.Injury(guard, BodyPart.Head).InjuryProgress, "头部伤势只累计头部受击");
            test.Equal(head ? 8 : 13, test.Injury(guard, BodyPart.Torso).InjuryProgress, "躯干保留此前与本击累计伤势");
        }

        private static void OneCheckPerSource(BattleRegressionCase test)
        {
            // 当前公开的主动行动都是单目标。直接给轮末裁决一份多目标伤害记录，
            // 复核以后多段攻击采用现有裁决时仍只消耗一次判定机会。
            var source = test.Character("猎人", perception: 20);
            var first = test.Character("守卫甲");
            var second = test.Character("守卫乙");
            var roster = new[]
            {
                new BattleParticipant(source, "party"),
                new BattleParticipant(first, "guard"),
                new BattleParticipant(second, "guard")
            };
            var openingType = typeof(BattleManager).Assembly.GetType("WyrmTavern.Combat.BattleOpenings", true);
            var args = new object[] { roster, null, null };
            const BindingFlags internalStatic = BindingFlags.NonPublic | BindingFlags.Static;
            const BindingFlags internalInstance = BindingFlags.NonPublic | BindingFlags.Instance;
            test.Expect((bool)openingType.GetMethod("TryCreate", internalStatic).Invoke(null, args), "创建轮末裁决的已验证名单");
            object openings = args[1];
            var record = openingType.GetMethod("RecordDamage", internalInstance);
            var finish = openingType.GetMethod("FinishRound", internalInstance);

            record.Invoke(openings, new object[] { source, second, 5 });
            record.Invoke(openings, new object[] { source, first, 5 });
            var checks = (IReadOnlyList<BattleOpeningCheck>)finish.Invoke(openings, new object[] { 1, new Random(1) });
            test.Equal(1, checks.Count, "首个目标失败后也不会对第二个目标再掷");
            test.Expect(checks[0].TargetId == first.InstanceId && checks[0].Roll > checks[0].ChancePercent &&
                !checks[0].RevealedPart.HasValue, "按名单先后尝试且失败仍消耗机会");

            record.Invoke(openings, new object[] { source, second, 5 });
            checks = (IReadOnlyList<BattleOpeningCheck>)finish.Invoke(openings, new object[] { 2, new Random(1) });
            test.Expect(checks.Count == 1 && checks[0].TargetId == second.InstanceId, "下一整轮重新获得一次机会");
        }

        private static int Damage(NormalAttackResult shot) => shot.HitPointsBefore - shot.HitPointsAfter;
    }
}
