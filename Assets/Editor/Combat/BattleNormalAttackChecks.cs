using System.Linq;
using UnityEditor;
using WyrmTavern.Items;
using BodyPart = WyrmTavern.Characters.BodyPart;

namespace WyrmTavern.Combat.Editor
{
    internal static class BattleNormalAttackChecks
    {
        internal static void Run(BattleRegressionSuite suite)
        {
            suite.Case("命中后独立判暴击，确认成功时只翻倍伤害骰", c =>
            {
                var hunter = c.Character("猎人", strength: 16, perception: 20);
                var guard = c.Character("守卫", constitution: 14);
                var shield = c.Shield(physical: 2);
                var chest = c.Armor(ArmorSlot.Torso, physical: 3);
                c.Start(6, BattleParticipant.ForScriptedLoadout(hunter, "party", weapon: c.Weapon(bonus: 1)),
                    BattleParticipant.ForScriptedLoadout(guard, "guard", protection: new BattleProtection(shield, new[] { chest })));
                c.AdvanceTo(hunter);
                var shot = c.Attack(hunter, guard);
                c.Equal(20, shot.HitRoll, "自然 20 命中");
                c.Equal(17, shot.CriticalRoll, "单独的暴击骰");
                c.Equal(19, shot.ConfirmationRoll, "临界确认");
                c.Expect(shot.Critical && shot.DamageRolls.SequenceEqual(new[] { 7, 5 }), "暴击掷了两颗独立的 d8");
                c.Equal(16, shot.RawDamage, "物攻 +3 和武器 +1 各算一次");
                c.Equal(99, shield.Durability.Current, "盾耐久");
                c.Equal(95, chest.Durability.Current, "甲耐久");
                c.Equal(28, guard.CurrentHitPoints, "守卫剩余生命");
                c.Equal(10, c.Injury(guard, BodyPart.Torso).InjuryProgress, "只累计实际扣血");
            });

            suite.Case("临界暴击确认失败，仍用正常骰数", c =>
            {
                var hunter = c.Character("猎人", strength: 16, perception: 20);
                var guard = c.Character("守卫");
                c.Start(20, BattleParticipant.ForScriptedLoadout(hunter, "party", weapon: c.Weapon(bonus: 1)),
                    new BattleParticipant(guard, "guard"));
                c.AdvanceTo(hunter);
                var shot = c.Attack(hunter, guard);
                c.Expect(shot.Hit && !shot.Critical, "命中但未暴击");
                c.Equal(17, shot.CriticalRoll, "临界骰面");
                c.Equal(5, shot.ConfirmationRoll, "确认骰低于门槛");
                c.Equal(1, shot.DamageRolls.Count, "一颗正常伤害骰");
            });

            Aim(cases: suite, name: "95% 上限，自然 1 落空", seed: 4, perception: 1000, evasion: 10,
                part: BodyPart.Torso, accuracy: 0, threshold: 2, roll: 1, hit: false);
            Aim(cases: suite, name: "5% 下限，自然 20 只保证命中", seed: 69, perception: 20, evasion: 1000,
                part: BodyPart.Torso, accuracy: 0, threshold: 20, roll: 20, hit: true);
            Aim(cases: suite, name: "命中恰好达到门槛", seed: 12, perception: 20, evasion: 10,
                part: BodyPart.Torso, accuracy: 0, threshold: 4, roll: 4, hit: true);
            Aim(cases: suite, name: "瞄准脚部、武器修正与负差向零取整", seed: 1, perception: 11, evasion: 15,
                part: BodyPart.Feet, accuracy: 1, threshold: 7, roll: 10, hit: true);

            suite.Case("越权、无效部位和重放无法改变战斗状态", c =>
            {
                var hunter = c.Character("猎人", strength: 16, perception: 20);
                var guard = c.Character("守卫", constitution: 14);
                var shield = c.Shield(physical: 2);
                c.Start(1, BattleParticipant.ForScriptedLoadout(hunter, "party", weapon: c.Weapon(bonus: 1), controllerId: "owner"),
                    BattleParticipant.ForScriptedLoadout(guard, "guard", protection: new BattleProtection(shield)));
                c.AdvanceTo(hunter);
                var manager = c.Manager;
                int turn = manager.TurnNumber;
                var legal = new BattleActionRequest(manager.BattleId, turn, hunter.InstanceId, guard.InstanceId,
                    BattleManager.NormalAttackActionId, BodyPart.Torso);
                var missingPart = new BattleActionRequest(manager.BattleId, turn, hunter.InstanceId, guard.InstanceId,
                    BattleManager.NormalAttackActionId, BodyPart.Tail);
                c.Expect(!manager.Submit(legal).Accepted, "本地不能冒充已绑定的控制者");
                c.Expect(!manager.SubmitFromController("other", legal).Accepted, "其他控制者不能替对方出手");
                c.Expect(!manager.SubmitFromController("owner", missingPart).Accepted, "不能瞄准不存在的尾巴");
                c.Equal(turn, manager.TurnNumber, "拒绝时行动序号不变");
                c.Equal(38, guard.CurrentHitPoints, "拒绝时没有扣血");
                c.Equal(100, shield.Durability.Current, "拒绝时没有装备磨损");
                var accepted = manager.SubmitFromController("owner", legal);
                c.Expect(accepted.Accepted, "授权控制者可以出手");
                c.Equal(10, accepted.NormalAttack.HitRoll, "无效请求未提前消耗骰点");
                c.Equal(31, guard.CurrentHitPoints, "合法请求只扣一次生命");
                c.Equal(99, shield.Durability.Current, "合法请求只扣一次盾耐久");
                c.Expect(!manager.SubmitFromController("owner", legal).Accepted, "接受过的请求不可重放");
                c.Equal(31, guard.CurrentHitPoints, "重放后生命不变");
                c.Equal(99, shield.Durability.Current, "重放后盾耐久不变");
            });

            suite.Case("过量伤害只按实际掉血累计伤势，倒地只扣一次健康", c =>
            {
                using (var settings = new SerializedObject(c.Manager))
                {
                    settings.FindProperty("injuryPointsPerLayer").intValue = 10;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
                var hunter = c.Character("猎人", strength: 16, perception: 20);
                var guard = c.Character("守卫", constitution: 14);
                c.Start(1, BattleParticipant.ForScriptedLoadout(hunter, "party", weapon: c.Weapon(bonus: 200)),
                    new BattleParticipant(guard, "guard"));
                c.AdvanceTo(hunter);
                var shot = c.Attack(hunter, guard);
                c.Expect(guard.IsDown && !guard.IsDead, "守卫生命清零并倒地");
                c.Equal(38L, shot.InjuryApplied, "过量伤害只取 38 点剩余生命");
                c.Equal(3, c.Injury(guard, BodyPart.Torso).InjuryStackCount, "依测试门槛换三层");
                c.Equal(8, c.Injury(guard, BodyPart.Torso).InjuryProgress, "保留进度余数");
                c.Equal(99, guard.Health, "扣一次长期健康");
                c.Equal("party", c.Manager.WinningTeamId, "最后一名对手倒地时结束战斗");
            });
        }

        private static void Aim(BattleRegressionSuite cases, string name, int seed, int perception, int evasion,
            BodyPart part, int accuracy, int threshold, int roll, bool hit)
        {
            cases.Case(name, c =>
            {
                var hunter = c.Character("猎人", strength: 16, perception: perception);
                var guard = c.Character("守卫", dexterity: evasion);
                var shield = c.Shield(physical: 2);
                c.Start(seed, BattleParticipant.ForScriptedLoadout(hunter, "party", weapon: c.Weapon(bonus: 1, accuracy: accuracy)),
                    BattleParticipant.ForScriptedLoadout(guard, "guard", protection: new BattleProtection(shield)));
                c.AdvanceTo(hunter);
                var shot = c.Attack(hunter, guard, part);
                c.Equal(threshold, shot.HitTargetRoll, "该部位的实际命中门槛");
                c.Equal(roll, shot.HitRoll, "实掷命中骰");
                c.Equal(hit, shot.Hit, "命中结果");
                if (hit) c.Expect(shot.CriticalRoll.HasValue && !shot.Critical, "命中后才另判暴击");
                else
                {
                    c.Expect(shot.CriticalRoll == null && shot.DamageRolls.Count == 0 && shot.Protection == null,
                        "落空后跳过暴击、伤害和防具结算");
                    c.Equal(100, shield.Durability.Current, "落空没有盾耐久损耗");
                    c.Equal(30, guard.CurrentHitPoints, "落空没有生命损耗");
                    c.Equal(0, c.Injury(guard, part).InjuryProgress, "落空没有伤势");
                }
            });
        }
    }
}
