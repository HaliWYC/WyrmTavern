using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;
using BodyPart = WyrmTavern.Characters.BodyPart;

namespace WyrmTavern.Combat.Editor
{
    internal static class BattleAmbushChecks
    {
        internal static void Run(BattleRegressionSuite suite)
        {
            suite.Case("正面开战，猎人赢先攻，守卫首次行动前出手一次",
                test => CheckGuardFirstAction(test, ambush: false, hunterFirst: true, seed: 1, expectedAttacks: 1));
            suite.Case("伏击成功，猎人赢先攻，守卫首次行动前出手两次",
                test => CheckGuardFirstAction(test, ambush: true, hunterFirst: true, seed: 1, expectedAttacks: 2));
            suite.Case("伏击成功，守卫赢先攻，守卫首次行动前出手一次",
                test => CheckGuardFirstAction(test, ambush: true, hunterFirst: false, seed: 8, expectedAttacks: 1));
            suite.Case("伏击成功但开场一击失手，仍进入正常先攻", CheckMissedAmbush);
            suite.Case("受惊者跳过伏击反击，免受惊者当场按规则反击", CheckSurpriseImmunity);
            suite.Case("无效伏击在改变伤势、生命或装备前被拒绝", CheckInvalidAmbush);
            suite.Case("伏击结果先提交再通知，事件与客户端都不能重复结算", CheckAmbushReplay);
            suite.Case("伏击击倒最后一名敌人，直接结束而不掷先攻", CheckLethalAmbush);
            suite.Case("只有伏击造成了伤害，第一个正常回合不因此判定自然破绽", CheckOpeningDamageDoesNotCountForFirstRound);
        }

        private static void CheckGuardFirstAction(BattleRegressionCase test, bool ambush, bool hunterFirst, int seed, int expectedAttacks)
        {
            var duel = CreateDuel(test);
            var manager = test.Manager;
            var resolved = new List<BattleActionResult>();
            manager.ActionResolved += resolved.Add;

            if (ambush)
            {
                var opened = StartAmbush(test, duel, seed);
                test.Expect(opened.TargetSurprised, "普通守卫在伏击阶段受惊");
                test.Equal(0, opened.Attack.Request.TurnNumber, "开场一击属于独立的第 0 行动");
                test.Equal(hunterFirst ? 5 : 19, opened.Attack.NormalAttack.HitRoll, "开场命中骰在先攻之前消耗");
                test.Equal(hunterFirst ? -2 : -1, opened.Attack.HealthDelta, "开场一击使用正常盾甲和自身物防");
                test.Equal(99, duel.Shield.Durability.Current, "开场一击磨损盾牌");
                test.Equal(hunterFirst ? 97 : 98, duel.Armor.Durability.Current, "开场一击磨损胸甲");
            }
            else
            {
                test.Start(seed, duel.Roster);
                test.Expect(!manager.OpeningAmbush.HasValue, "正面开战没有额外开场攻击");
                test.Equal(100, duel.Shield.Durability.Current, "正面开战前盾未受损");
            }

            test.Equal(1, manager.TurnNumber, "进入第一个正常行动位");
            test.Equal(1, manager.Round, "醒来时仍在第 1 轮");
            test.Equal(2, manager.InitiativeOrder.Count, "存活双方都掷先攻");
            var hunterInitiative = manager.InitiativeOrder.Single(roll => roll.ActorId == duel.Hunter.InstanceId);
            var guardInitiative = manager.InitiativeOrder.Single(roll => roll.ActorId == duel.Guard.InstanceId);
            test.Equal(1, hunterInitiative.Bonus, "猎人力量提供 1 点先攻");
            test.Equal(0, guardInitiative.Bonus, "守卫没有先攻加值");
            test.Equal(ambush && hunterFirst ? 6 : 3, hunterInitiative.Total, "猎人的固定种子先攻");
            test.Equal(ambush ? hunterFirst ? 4 : 5 : 1, guardInitiative.Total, "守卫的固定种子先攻");
            var firstActor = hunterFirst ? duel.Hunter : duel.Guard;
            test.Equal(firstActor.InstanceId, manager.CurrentActorId, "普通阶段按实际先攻排定");

            if (hunterFirst)
            {
                var shot = test.Attack(duel.Hunter, duel.Guard);
                test.Equal(ambush ? 9 : 10, shot.HitRoll, "猎人的第 1 轮武器攻击使用下一个命中骰");
            }

            test.Equal(duel.Guard.InstanceId, manager.CurrentActorId, "守卫首次可行动");
            int hunterAttacks = resolved.Count(result => result.NormalAttack != null && result.Request.ActorId == duel.Hunter.InstanceId);
            test.Equal(expectedAttacks, hunterAttacks, "截至守卫首次可行动的有效出手数");
            test.Equal(1, manager.Round, "守卫不跳过第 1 个正常回合");
            test.Pass(duel.Guard);
        }

        private static void CheckMissedAmbush(BattleRegressionCase test)
        {
            var duel = CreateDuel(test);
            var opened = StartAmbush(test, duel, seed: 14);
            var shot = opened.Attack.NormalAttack;
            test.Expect(opened.Attack.Accepted && opened.TargetSurprised && !shot.Hit, "已成功发动伏击，开场一箭仍可落空");
            test.Equal(1, shot.HitRoll, "掷出自然 1");
            test.Expect(!shot.CriticalRoll.HasValue && shot.DamageRolls.Count == 0 && shot.Protection == null,
                "失手跳过暴击、伤害骰与防具结算");
            test.Equal(38, duel.Guard.CurrentHitPoints, "未扣血");
            test.Equal(100, duel.Shield.Durability.Current, "未磨损盾");
            test.Equal(100, duel.Armor.Durability.Current, "未磨损胸甲");
            test.Equal(7, test.Manager.InitiativeOrder[0].Total, "伏击落空后正常掷先攻");
            test.Equal(4, test.Manager.InitiativeOrder[1].Total, "守卫先攻");
            test.Equal(duel.Hunter.InstanceId, test.Manager.CurrentActorId, "不消耗猎人第 1 轮行动");
        }

        private static void CheckSurpriseImmunity(BattleRegressionCase test)
        {
            const int seed = BattleAmbushExample.AlertComparisonSeed;
            var surprisedDuel = CreateDuel(test, guardCanCounter: true);
            var surprised = StartAmbush(test, surprisedDuel, seed);
            test.Expect(surprised.TargetSurprised && surprised.Attack.NormalAttack.Counterattack == null,
                "受惊守卫跳过伏击中的被动回击");
            test.Equal(30, surprisedDuel.Hunter.CurrentHitPoints, "受惊守卫没有反击伤害");
            var surprisedInitiative = test.Manager.InitiativeOrder.Select(roll => roll.DieRoll).ToArray();
            CheckAlertFirstRound(test, surprisedDuel);
            test.Manager.EndBattle();

            var alertDuel = CreateDuel(test, guardCanCounter: true, resistsSurprise: true);
            var alert = StartAmbush(test, alertDuel, seed);
            var previousShot = surprised.Attack.NormalAttack;
            var alertShot = alert.Attack.NormalAttack;
            test.Equal(12, alertShot.HitRoll, "两次命中骰均为 12");
            test.Equal(previousShot.HitRoll, alertShot.HitRoll, "同一开场命中骰");
            test.Equal(previousShot.CriticalRoll, alertShot.CriticalRoll, "同一开场暴击骰");
            test.Expect(previousShot.DamageRolls.SequenceEqual(alertShot.DamageRolls), "同一开场伤害骰");
            test.Equal(-2, surprised.Attack.HealthDelta, "无警觉守卫受到 2 点开场伤害");
            test.Equal(surprised.Attack.HealthDelta, alert.Attack.HealthDelta, "警觉守卫受到同样的开场伤害");
            var counter = alert.Attack.NormalAttack.Counterattack;
            test.Expect(!alert.TargetSurprised && counter != null && counter.PhysicalTriggered, "免受惊的守卫可当场反击");
            test.Equal(25f, counter.PhysicalChancePercent, "警觉守卫沿用体魄提供的反击率");
            test.Equal(15, counter.PhysicalRoll, "反击在先攻前掷出 d200 的 15");
            test.Equal(BodyPart.Torso, counter.BodyPart, "反击部位由骰点决定");
            test.Equal(28, alertDuel.Hunter.CurrentHitPoints, "开场被动回击造成 2 点伤害");
            test.Expect(surprisedInitiative.SequenceEqual(test.Manager.InitiativeOrder.Select(roll => roll.DieRoll)),
                "固定种子对照中，两组实际先攻骰也相同");
            CheckAlertFirstRound(test, alertDuel);
        }

        private static void CheckAlertFirstRound(BattleRegressionCase test, Duel duel)
        {
            var manager = test.Manager;
            test.Equal(1, manager.Round, "按正常先攻进入第 1 轮");
            test.Equal(1, manager.TurnNumber, "开场阶段没有占用普通行动");
            test.Equal(2, manager.InitiativeOrder.Count, "双方都掷正常先攻");
            test.Equal(duel.Guard.InstanceId, manager.CurrentActorId, "守卫以 3 点先攻首先行动");
            test.Equal(3, manager.InitiativeOrder[0].Total, "守卫先攻 d6=3 +0");
            test.Equal(2, manager.InitiativeOrder[1].Total, "猎人先攻 d6=1 +1");
            test.Pass(duel.Guard);
            test.Equal(duel.Hunter.InstanceId, manager.CurrentActorId, "守卫行动后仍在第 1 轮轮到猎人");
            test.Equal(1, manager.Round, "猎人也能在第 1 轮行动");
            test.Pass(duel.Hunter);
            test.Equal(2, manager.Round, "双方各完成一次正常行动后才进入第 2 轮");
        }

        private static void CheckInvalidAmbush(BattleRegressionCase test)
        {
            var duel = CreateDuel(test);
            var manager = test.Manager;
            var stranger = test.Character("路人");
            var plans = new[]
            {
                new BattleAmbush(stranger.InstanceId, duel.Guard.InstanceId, BodyPart.Torso),
                new BattleAmbush(duel.Hunter.InstanceId, stranger.InstanceId, BodyPart.Torso),
                new BattleAmbush(duel.Hunter.InstanceId, duel.Hunter.InstanceId, BodyPart.Torso),
                new BattleAmbush(duel.Hunter.InstanceId, duel.Guard.InstanceId, BodyPart.Tail),
                new BattleAmbush(duel.Guard.InstanceId, duel.Hunter.InstanceId, BodyPart.Torso)
            };
            int notices = 0;
            manager.ActionResolved += _ => notices++;
            foreach (var plan in plans)
            {
                test.Expect(!manager.TryBeginBattle(duel.Roster, plan, out var reason, 1), "拒绝无效发起者、目标、部位或无武器");
                test.Expect(!string.IsNullOrEmpty(reason), "无效计划返回拒绝原因");
            }
            test.Expect(!manager.InBattle && !manager.OpeningAmbush.HasValue, "拒绝后没有创建战斗与开场结果");
            test.Equal(0, notices, "无效开场没有结算事件");
            test.Equal(38, duel.Guard.CurrentHitPoints, "拒绝后生命不变");
            test.Equal(100, duel.Shield.Durability.Current, "拒绝后盾耐久不变");
            test.Equal(100, duel.Armor.Durability.Current, "拒绝后甲耐久不变");
            test.Equal(0, test.Injury(duel.Guard, BodyPart.Torso).InjuryProgress, "拒绝后伤势不变");
            test.Equal(5, StartAmbush(test, duel, 1).Attack.NormalAttack.HitRoll, "此前无效请求没有消耗后续开场掷骰");
        }

        private static void CheckAmbushReplay(BattleRegressionCase test)
        {
            const string owner = "hunter-owner";
            var duel = CreateDuel(test, controllerId: owner);
            var manager = test.Manager;
            int notices = 0;
            bool committedDuringNotice = false;
            bool reentrantAccepted = false;
            manager.ActionResolved += result =>
            {
                notices++;
                committedDuringNotice = manager.OpeningAmbush?.Attack.NormalAttack == result.NormalAttack &&
                    manager.CurrentActorId == duel.Hunter.InstanceId && manager.TurnNumber == 1 &&
                    duel.Guard.CurrentHitPoints == 36 && duel.Shield.Durability.Current == 99;
                var followUp = new BattleActionRequest(manager.BattleId, manager.TurnNumber, duel.Hunter.InstanceId,
                    duel.Guard.InstanceId, BattleManager.NormalAttackActionId, BodyPart.Torso);
                if (notices == 1) reentrantAccepted = manager.SubmitFromController(owner, followUp).Accepted;
            };
            var opened = StartAmbush(test, duel, 1);
            test.Expect(committedDuringNotice && !reentrantAccepted && notices == 1, "先提交状态再通知，回调期间拒绝重入");
            test.Expect(!manager.Submit(opened.Attack.Request).Accepted, "本地不能提交开场行动号");
            test.Expect(!manager.SubmitFromController(owner, opened.Attack.Request).Accepted, "授权控制者也不能重放开场");
            test.Equal(36, duel.Guard.CurrentHitPoints, "重复开场没有扣第二次血");
            test.Equal(99, duel.Shield.Durability.Current, "重复开场没有扣第二次盾耐久");
            test.Equal(1, manager.TurnNumber, "拒绝重放后保留首次正常行动");
        }

        private static void CheckLethalAmbush(BattleRegressionCase test)
        {
            var duel = CreateDuel(test, weaponBonus: 200);
            var opened = StartAmbush(test, duel, 1);
            var manager = test.Manager;
            test.Equal(-38, opened.Attack.HealthDelta, "开场一击伤害上限为剩余生命");
            test.Expect(duel.Guard.IsDown && !duel.Guard.IsDead, "目标倒地");
            test.Equal(99, duel.Guard.Health, "只扣一次长期健康");
            test.Expect(!manager.InBattle && manager.CurrentActorId == null, "伏击击倒最后一名敌人后没有普通回合");
            test.Equal("party", manager.WinningTeamId, "为仍存活的阵营结算胜利");
            test.Equal(0, manager.InitiativeOrder.Count, "双方未掷先攻");
            test.Expect(manager.OpeningAmbush.HasValue, "战斗关闭后仍可读取开场一击结果");
        }

        private static void CheckOpeningDamageDoesNotCountForFirstRound(BattleRegressionCase test)
        {
            var duel = CreateDuel(test);
            var opened = StartAmbush(test, duel, 1);
            test.Equal(-2, opened.Attack.HealthDelta, "伏击确有实际伤害");
            test.Pass(duel.Hunter);
            test.Pass(duel.Guard);
            test.Equal(2, test.Manager.Round, "首个正常整轮结束");
            test.Equal(0, test.Manager.LastOpeningChecks.Count, "正常回合不能借用伏击阶段的伤害判定");
            test.Equal(2, test.Injury(duel.Guard, BodyPart.Torso).InjuryProgress, "已结算的开场伤势保留");
        }

        private static BattleAmbushResult StartAmbush(BattleRegressionCase test, Duel duel, int seed)
        {
            var ambush = new BattleAmbush(duel.Hunter.InstanceId, duel.Guard.InstanceId, BodyPart.Torso);
            test.Expect(test.Manager.TryBeginBattle(duel.Roster, ambush, out var reason, seed), $"应接受成功伏击。{reason}");
            var opened = test.Manager.OpeningAmbush;
            test.Expect(opened.HasValue, "应保留开场攻击结果");
            return opened.Value;
        }

        private static Duel CreateDuel(BattleRegressionCase test, int weaponBonus = 1, bool guardCanCounter = false,
            bool resistsSurprise = false, string controllerId = null)
        {
            var hunter = test.Character("猎人", strength: 16, perception: 20);
            var guard = test.Character("持盾守卫", constitution: guardCanCounter ? 30 : 14);
            var bow = test.Weapon(bonus: weaponBonus, grip: WeaponGrip.TwoHanded, category: WeaponCategory.Ranged);
            var sword = guardCanCounter ? test.Weapon(sides: 6) : null;
            var shield = test.Shield(physical: 2);
            var armor = test.Armor(ArmorSlot.Torso, physical: 3);
            var roster = new[]
            {
                new BattleParticipant(hunter, "party", weapon: bow, cell: Vector2Int.zero, controllerId: controllerId),
                new BattleParticipant(guard, "guard", weapon: sword, cell: new Vector2Int(2, 0), resistsSurprise: resistsSurprise,
                    protection: new BattleProtection(shield, new[] { armor }))
            };
            return new Duel(hunter, guard, shield, armor, roster);
        }

        private sealed class Duel
        {
            internal CharacterDetails Hunter { get; }
            internal CharacterDetails Guard { get; }
            internal ShieldItemDetails Shield { get; }
            internal ArmorItemDetails Armor { get; }
            internal BattleParticipant[] Roster { get; }

            internal Duel(CharacterDetails hunter, CharacterDetails guard, ShieldItemDetails shield, ArmorItemDetails armor,
                BattleParticipant[] roster)
            {
                Hunter = hunter;
                Guard = guard;
                Shield = shield;
                Armor = armor;
                Roster = roster;
            }
        }
    }
}
