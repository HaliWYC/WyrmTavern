using System.Linq;
using UnityEditor;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.Combat.Editor
{
    internal static class BattlePreparationChecks
    {
        internal static void Run(BattleRegressionSuite suite)
        {
            suite.Case("七招选六：开战锁定准备，行动目录不能授予第七招", CheckPreparedSlots);
            suite.Case("空准备、损坏的准备及同名冲突均无法额外授权", CheckAuthority);
            suite.Case("从角色装备匹配招式，失败的开场释放所有准备锁", CheckEquipment);
            suite.Case("盾牌抵挡、实际扣血、耐力与魔力各自结算", CheckResourcesAndPractice);
            suite.Case("治疗按实际回复、状态法术成功刷新仍获得完整训练经验", CheckMagicPractice);
            suite.Case("空手角色有零消耗低伤行动，结束战斗后解锁准备", CheckBasicAttack);
        }

        private static BattleActionResult Submit(BattleRegressionCase c, CharacterDetails actor, CharacterDetails target, string id) =>
            c.Manager.Submit(new BattleActionRequest(c.Manager.BattleId, c.Manager.TurnNumber, actor.InstanceId, target.InstanceId, id));

        private static void CheckPreparedSlots(BattleRegressionCase c)
        {
            var hunter = c.Character("猎人");
            var guard = c.Character("守卫");
            var actions = Enumerable.Range(1, 7).Select(i => c.Action("skill-" + i, BattleActionKind.PhysicalDamage, 2)).ToArray();
            for (int i = 0; i < actions.Length; i++)
            {
                c.Expect(hunter.Knowledge.TryLearn(actions[i].ActionId, actions[i]), "获得独立的学习记录");
                if (i < 6) c.Expect(hunter.TryPrepareAction(i, actions[i].ActionId), "前六招可准备");
            }
            c.Expect(!hunter.TryPrepareAction(6, actions[6].ActionId) &&
                !hunter.TryPrepareAction(5, actions[0].ActionId) &&
                !hunter.TryPrepareAction(5, BattleManager.BasicAttackActionId), "拒绝第七格、重复和通用行动");
            var roster = new[] { new BattleParticipant(hunter, "甲", actions), new BattleParticipant(guard, "乙") };
            c.Start(5, roster);
            c.AdvanceTo(hunter);
            int turn = c.Manager.TurnNumber;
            c.Expect(!hunter.TryPrepareAction(0, actions[6].ActionId) && !Submit(c, hunter, guard, actions[6].ActionId).Accepted,
                "遭遇目录及战中换招均无法越过已锁清单");
            c.Equal(turn, c.Manager.TurnNumber, "拒绝第七招保留行动轮次");
            c.Use(hunter, guard, actions[0]);
            c.Manager.EndBattle();
            c.Expect(hunter.TryPrepareAction(0, actions[6].ActionId), "脱战可换招");
            c.Start(5, roster);
            c.AdvanceTo(hunter);
            c.Expect(!Submit(c, hunter, guard, actions[0].ActionId).Accepted, "再次开战读取最新六格");
            c.Use(hunter, guard, actions[6]);
        }

        private static void CheckAuthority(BattleRegressionCase c)
        {
            var caster = c.Character("学徒");
            var guard = c.Character("守卫");
            var spell = c.Action("fire", BattleActionKind.MagicDamage, 3);
            var roster = new[] { new BattleParticipant(caster, "甲", new[] { spell }), new BattleParticipant(guard, "乙") };
            c.Start(2, roster);
            c.AdvanceTo(caster);
            c.Expect(!Submit(c, caster, guard, spell.ActionId).Accepted, "空准备时目录中的法术没有战斗权限");
            c.Manager.EndBattle();
            var wrong = c.Action(spell.ActionId, BattleActionKind.MagicDamage, 9);
            c.Expect(caster.Knowledge.TryLearn("book", wrong) && caster.TryPrepareAction(0, wrong.ActionId), "准备同 ID 的另一份定义");
            c.Expect(!c.Manager.TryBeginBattle(roster, out _) && !caster.IsBattlePreparationLocked,
                "权威目录与角色已学定义冲突时不锁定角色");

            JsonUtility.FromJsonOverwrite("{\"preparedActionIds\":[\"skill-never-learned\",null,null,null,null,null]}", caster);
            var direct = new[] { new BattleParticipant(caster, "甲"), new BattleParticipant(guard, "乙") };
            c.Expect(!c.Manager.TryBeginBattle(direct, out _), "加载存档的非法准备也要复验");
            JsonUtility.FromJsonOverwrite("{\"preparedActionIds\":[\"fire\",\"fire\",null,null,null,null]}", caster);
            c.Expect(!c.Manager.TryBeginBattle(direct, out _), "加载存档的重复准备也要复验");

            // Simulate an ID-only save restored on a different authority, with the matching
            // action definition supplied by a later roster entry.
            var restored = c.Character("按编号恢复的学徒");
            JsonUtility.FromJsonOverwrite("{\"preparedActionIds\":[\"fire\",null,null,null,null,null]," +
                "\"knowledge\":{\"knownActions\":[{\"actionId\":\"fire\"}]}}", restored);
            c.Expect(guard.Knowledge.TryLearn("fire-book", spell) && guard.TryPrepareAction(0, spell.ActionId), "另一角色有可信定义");
            c.Start(7, new BattleParticipant(restored, "甲"), direct[1]);
            c.AdvanceTo(restored);
            c.Use(restored, guard, spell);
        }

        private static void CheckEquipment(BattleRegressionCase c)
        {
            var hunter = c.Character("弓手");
            var guard = c.Character("守卫");
            var shot = c.Action("bow-technique", BattleActionKind.PhysicalDamage, 5);
            using (var fields = new SerializedObject(shot))
            {
                fields.FindProperty("requiredWeaponSpecialization").intValue = (int)SpecializationId.Bow;
                fields.ApplyModifiedPropertiesWithoutUndo();
            }
            c.Expect(hunter.Knowledge.TryLearn("bow-book", shot) && hunter.TryPrepareAction(0, shot.ActionId), "学会并准备弓技");
            var roster = new[] { new BattleParticipant(hunter, "甲"), new BattleParticipant(guard, "乙") };
            c.Expect(!c.Manager.TryBeginBattle(roster, out _), "未装备弓时不能匹配该套准备");
            var bow = c.Weapon(category: WeaponCategory.Ranged, specialization: SpecializationId.Bow, bowKind: BowKind.Longbow);
            var forged = new[] { new BattleParticipant(hunter, "甲", new[] { shot }, weapon: bow), roster[1] };
            c.Expect(!c.Manager.TryBeginBattle(forged, out _), "普通遭遇不能给空手角色临时伪造武器");
            c.Expect(hunter.Equipment.TryEquip(CharacterEquipmentSlot.OffHand, bow), "角色实物穿戴猎弓");
            var quiver = HunterAttackExample.LoadQuiver(hunter, 1);
            var bad = new[] { new BattleParticipant(hunter, "甲", weapon: c.Weapon()), roster[1] };
            c.Expect(!c.Manager.TryBeginBattle(bad, out _), "拒绝身份正确但实物不匹配的遭遇装备");
            var invalidAmbush = new BattleAmbush(guard.InstanceId, hunter.InstanceId);
            c.Expect(!c.Manager.TryBeginBattle(roster, invalidAmbush, out _) &&
                !hunter.IsBattlePreparationLocked && !guard.IsBattlePreparationLocked, "非法伏击释放所有已加的锁");
            c.Start(2, roster);
            c.Expect(!hunter.Equipment.TryUnequip(CharacterEquipmentSlot.OffHand), "入场后装备锁定");
            c.AdvanceTo(hunter);
            c.Expect(c.Use(hunter, guard, shot).AttackImpact.ArrowSpent?.CountAfter == 0 && quiver.Count == 0,
                "已准备的弓技从实际装备的箭袋消耗最后一支箭");
            c.AdvanceTo(hunter);
            c.Expect(!Submit(c, hunter, guard, shot.ActionId).Accepted, "弓技不能在空袋时继续射击");
        }

        private static void CheckResourcesAndPractice(BattleRegressionCase c)
        {
            var hunter = c.Character("猎人");
            var guard = c.Character("持盾守卫");
            var strike = c.Action("forceful-shot", BattleActionKind.PhysicalDamage, 8, manaCost: 2);
            int cost = hunter.MaxStamina;
            using (var fields = new SerializedObject(strike))
            {
                fields.FindProperty("staminaCost").intValue = cost;
                fields.FindProperty("trainingSpecialization").intValue = (int)SpecializationId.Bow;
                fields.ApplyModifiedPropertiesWithoutUndo();
            }
            c.Expect(hunter.Knowledge.TryLearn("shot", strike) && hunter.TryPrepareAction(0, strike.ActionId), "准备耗费耐力的攻击");
            var shield = c.Shield(physical: 3);
            c.Expect(guard.Equipment.TryEquip(CharacterEquipmentSlot.OffHand, shield), "守卫持盾");
            c.Start(8, new BattleParticipant(hunter, "甲"), new BattleParticipant(guard, "乙"));
            c.AdvanceTo(hunter);
            int mana = hunter.CurrentMana;
            var result = c.Use(hunter, guard, strike);
            c.Equal(-5, result.HealthDelta, "8 点攻击抵消 3 点后实扣 5 点");
            c.Equal(10d, hunter.Progression.TotalExperience, "按实扣 5 点生命授予 10 原始弓术经验");
            c.Equal(6d, guard.Progression.TotalExperience, "盾实际抵挡 3 点奖励 6 原始盾术经验");
            c.Equal(cost, result.StaminaSpent, "战报记录耐力支出");
            c.Equal(0, hunter.CurrentStamina, "当次动作结束后尚未恢复耐力");
            c.AdvanceTo(hunter);
            c.Equal(hunter.StaminaRecoveryPerTurn, hunter.CurrentStamina, "下次自身回合开始恢复耐力");
            c.Equal(mana - 2, hunter.CurrentMana, "回合开始没有额外回复魔力");
            int hp = guard.CurrentHitPoints;
            c.Expect(!Submit(c, hunter, guard, strike.ActionId).Accepted && guard.CurrentHitPoints == hp &&
                hunter.CurrentMana == mana - 2 && hunter.Progression.TotalExperience == 10d,
                "耐力不足不扣魔力、不增经验、不改变受击结果");
        }

        private static void CheckBasicAttack(BattleRegressionCase c)
        {
            var hunter = c.Character("空手猎人");
            var guard = c.Character("守卫");
            c.Start(6, new BattleParticipant(hunter, "甲"), new BattleParticipant(guard, "乙"));
            c.AdvanceTo(hunter);
            var basic = Submit(c, hunter, guard, BattleManager.BasicAttackActionId);
            c.Expect(basic.Accepted && basic.NormalAttack.DieSides == 2 &&
                basic.NormalAttack.WeaponInstanceId == null && basic.StaminaSpent == 0 && basic.ManaSpent == 0,
                "空手可用低伤攻击，无武器、耐力或魔力要求");
            c.Equal(0d, hunter.Progression.TotalExperience, "空手补刀不产生武器训练经验");
            c.Manager.EndBattle();
            c.Expect(!hunter.IsBattlePreparationLocked && !guard.IsBattlePreparationLocked, "脱战释放双方准备锁");
            var strike = c.Action("finish-encounter", BattleActionKind.PhysicalDamage, guard.MaxHitPoints);
            c.Expect(hunter.Knowledge.TryLearn("striking", strike) && hunter.TryPrepareAction(1, strike.ActionId), "再次入场前更换准备");
            c.Start(6, new BattleParticipant(hunter, "甲"), new BattleParticipant(guard, "乙"));
            c.AdvanceTo(hunter);
            c.Use(hunter, guard, strike);
            c.Expect(!c.Manager.InBattle && !hunter.IsBattlePreparationLocked && !guard.IsBattlePreparationLocked,
                "最后一名敌人倒地后立即自动释放所有参战者的锁");
        }

        private static void CheckMagicPractice(BattleRegressionCase c)
        {
            var hero = c.Character("施法学徒");
            var rival = c.Character("陪练");
            var heal = c.Action("heal", BattleActionKind.Heal, 30, BattleTargetRule.Self);
            var buff = c.Action("bless", BattleActionKind.ApplyBuff, 1, BattleTargetRule.Self, turns: 3);
            var hit = c.Action("practice-hit", BattleActionKind.PhysicalDamage, 3);
            foreach (var spell in new[] { heal, buff })
            {
                using var fields = new SerializedObject(spell);
                fields.FindProperty("trainingSpecialization").intValue = (int)SpecializationId.Life;
                fields.ApplyModifiedPropertiesWithoutUndo();
                c.Expect(hero.Knowledge.TryLearn(spell.ActionId, spell) &&
                    hero.TryPrepareAction(spell == heal ? 0 : 1, spell.ActionId), "准备生命系法术");
            }
            c.Expect(rival.Knowledge.TryLearn(hit.ActionId, hit) && rival.TryPrepareAction(0, hit.ActionId), "陪练学会攻击");
            c.Start(1, new BattleParticipant(hero, "甲"), new BattleParticipant(rival, "乙"));
            c.AdvanceTo(hero);
            c.Use(hero, hero, heal);
            c.Equal(0d, hero.Progression.TotalExperience, "满血治疗的实际恢复量为零");
            c.AdvanceTo(rival);
            c.Use(rival, hero, hit);
            c.AdvanceTo(hero);
            c.Use(hero, hero, heal);
            c.Equal(6d, hero.Progression.TotalExperience, "治疗上限 30、实际恢复 3，获得 6 点经验");
            c.AdvanceTo(hero);
            c.Use(hero, hero, buff);
            c.AdvanceTo(hero);
            c.Use(hero, hero, buff);
            c.Equal(30d, hero.Progression.TotalExperience, "连续两次有效施加各给固定 12 点经验");
            c.Equal(1, c.Manager.GetBuffs(hero.InstanceId).Count, "同一来源刷新持续回合");
        }
    }
}
