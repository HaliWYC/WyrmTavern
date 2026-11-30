using System.Linq;
using UnityEditor;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.Combat.Editor
{
    internal static class BattleSpecializationChecks
    {
        private const SpecializationId Bow = SpecializationId.Bow;

        internal static void Run(BattleRegressionSuite suite)
        {
            suite.Case("300 级后熟练继续成长，节点层数与预算保持末档", CheckMilestones);
            suite.Case("专注软上限、跨级倍率与角色原始经验各自结算", CheckTraining);
            suite.Case("同款角色可分别培养，空树仍可累计点数", CheckCharacterTemplate);
            suite.Case("未具名的测试流派验证逐层学习、预算、顶层归属与保存", CheckLearning);
            suite.Case("300 级弓术在暴击中只加三点，随后正常结算盾甲", c => CheckAttack(c, Bow, 3));
            suite.Case("熟练弓手换用未受训的剑，原有固定加值照常结算",
                c => CheckAttack(c, SpecializationId.Sword, 0));
            suite.Case("325 弓术实战验证命中奖励、未触发和射偏", CheckMasteryShots);
        }

        private static void CheckMilestones(BattleRegressionCase c)
        {
            var skills = c.Character("猎人").Specializations;
            var milestones = new (int level, int points, int tier, int damage)[]
            {
                (0, 0, 0, 0), (49, 0, 0, 0), (50, 6, 1, 0), (99, 6, 1, 0),
                (100, 14, 2, 1), (149, 14, 2, 1), (150, 24, 3, 1), (199, 24, 3, 1),
                (200, 36, 4, 2), (249, 36, 4, 2), (250, 52, 5, 2), (299, 52, 5, 2),
                (300, 60, 5, 3), (301, 60, 5, 3), (325, 60, 5, 3), (350, 60, 5, 3),
                (400, 60, 5, 4), (500, 60, 5, 5)
            };
            foreach (var (level, points, tier, damage) in milestones)
            {
                if (level > 0) c.Expect(skills.TryRaiseLevel(Bow, level), $"可进阶到 {level} 级");
                c.Equal(level, skills.GetLevel(Bow), "实际熟练度");
                c.Equal(points, skills.GetAvailablePoints(Bow), $"{level} 级累计专精点");
                c.Equal(tier, SpecializationRules.GetUnlockedTier(level), $"{level} 级开放层数");
                c.Equal(damage, skills.GetWeaponDamageBonus(Bow), $"{level} 级武器熟练伤害");
                c.Equal(level > 300 ? level % 100 : 0, skills.GetWeaponBonusChancePercent(Bow),
                    $"{level} 级熟练额外一点的触发率");
            }
            c.Expect(!skills.TryRaiseLevel(Bow, 500) && !skills.TryRaiseLevel(Bow, 300), "重放或降级申请被拒绝");
            c.Equal(60, skills.GetAvailablePoints(Bow), "拒绝后点数不变");
            c.Expect(skills.TryRaiseLevel(SpecializationId.Shield, 300), "盾术可练至 300 级");
            c.Equal(0, skills.GetWeaponDamageBonus(SpecializationId.Shield), "盾术不提供普攻伤害");
        }

        private static void CheckTraining(BattleRegressionCase c)
        {
            var hunter = c.Character("训练中的猎人");
            var skills = hunter.Specializations;
            c.Expect(skills.TryRaiseLevel(Bow, 50), "初始化 50 级的猎人");
            c.Equal(0.25d, hunter.GetTrainingMultiplier(Bow), "无专注到软上限时保留四分之一速度");
            c.Expect(hunter.CanInvestFocus(Bow) && !hunter.CanInvestFocus(Bow, 2) &&
                !hunter.CanInvestFocus(SpecializationId.None) && hunter.AvailableFocusPoints == 1,
                "预览合法门类和可用预算时不扣专注点");
            c.Expect(hunter.TryInvestFocus(Bow) && !hunter.CanInvestFocus(Bow), "开局专注投入弓术且不能重复花费");
            c.Equal(0.75d, hunter.GetTrainingMultiplier(Bow), "首点专注将当前速度提高到 75%");
            c.Expect(!hunter.TryInvestFocus(SpecializationId.Cooking), "同一自由点不能再投烹饪");
            c.Expect(hunter.TryTrain(Bow, 14d), "登记一次实扣七血的射击");
            c.Equal(10.5d, skills.GetExperienceIntoLevel(Bow), "按训练倍率保留半点熟练经验");
            c.Equal(14d, hunter.Progression.TotalExperience, "人物获得完整原始经验");
            c.Expect(hunter.TryTrain(Bow, 20d), "单笔训练跨越 50→51");
            c.Equal(51, skills.GetLevel(Bow), "进入 51 级");
            double expected = (20d - 9.5d / 0.75d) * 0.74d;
            c.Expect(System.Math.Abs(expected - skills.GetExperienceIntoLevel(Bow)) < 1e-8,
                "跨级余下的原始经验按新等级速度结算");
            c.Expect(skills.TryRaiseLevel(Bow, 110) && hunter.TryTrain(Bow, 100d), "停练时行动仍有原始经验");
            c.Equal(0d, skills.GetExperienceIntoLevel(Bow), "无速度时不产生熟练进度");
            c.Equal(134d, hunter.Progression.TotalExperience, "停练后仍累计人物经验");
            c.Equal(0.25d, SpecializationRules.GetTrainingMultiplier(500, 5, 200), "额外上限可服务 500 级专精");
            c.Equal(65d, SpecializationRules.GetExperienceForNextLevel(500), "500→501 的经验门槛");
            c.Equal(0d, SpecializationRules.GetTrainingMultiplier(310, 5), "普通五点专注在 310 级停练");
        }

        private static void CheckCharacterTemplate(BattleRegressionCase c)
        {
            var template = c.Definition<CharacterDefinitionDataSO>();
            using (var data = new SerializedObject(template))
            {
                data.FindProperty("identity.displayName").stringValue = "学徒";
                var entries = data.FindProperty("startingSpecializations");
                entries.arraySize = 1;
                var start = entries.GetArrayElementAtIndex(0);
                start.FindPropertyRelative("specialization").intValue = (int)Bow;
                start.FindPropertyRelative("level").intValue = 100;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            var first = template.CreateCharacter().Specializations;
            var second = template.CreateCharacter().Specializations;
            c.Expect(first.TryRaiseLevel(Bow, 200), "第一个学徒获得实战成长");
            c.Equal(100, second.GetLevel(Bow), "第二个学徒沿用模板初始等级");
            c.Equal(14, second.GetAvailablePoints(Bow), "第二个学徒保有独立点数");
            var emptyTree = c.Definition<SpecializationTreeDataSO>(("specialization", (int)Bow));
            c.Expect(!first.TryLearn(emptyTree, "not-authored"), "空树无法学习未创作的节点");
            c.Equal(36, first.GetAvailablePoints(Bow), "内容暂空时可以积攒点数");
            c.Equal(0, first.GetAvailablePoints(SpecializationId.Cooking), "弓术点数只属于弓术");

            var oldCharacter = JsonUtility.FromJson<CharacterDetails>("{\"identity\":{\"displayName\":\"旧角色\"}}");
            c.Equal(0, oldCharacter.Specializations.GetLevel(Bow), "旧存档缺少专精时熟练度默认为零");
            c.Expect(oldCharacter.Specializations.TryRaiseLevel(Bow, 50), "从旧存档读取的人物可以开始练习");
            c.Equal(6, oldCharacter.Specializations.GetAvailablePoints(Bow), "第一次达标后正常发点");
        }

        private static void CheckLearning(BattleRegressionCase c)
        {
            var character = c.Character("学徒");
            var skills = character.Specializations;
            var learnedAction = c.Action("spec-bow-test", BattleActionKind.PhysicalDamage, 4);
            var tree = CreateTestTree(c, learnedAction);
            var apprentice = c.Character("初学者").Specializations;
            c.Expect(apprentice.TryRaiseLevel(Bow, 50) && apprentice.TryLearn(tree, "one") &&
                apprentice.TryLearn(tree, "another"), "50 级可以同时尝试同层的两个选项");
            c.Equal(0, apprentice.GetAvailablePoints(Bow), "两个入门选项共花 6 点");
            c.Expect(skills.TryRaiseLevel(Bow, 200), "升到第四层门槛");
            c.Expect(skills.CanLearn(tree, "one") && !skills.HasLearned(Bow, "one") &&
                skills.GetAvailablePoints(Bow) == 36 && !skills.CanLearn(tree, "two") &&
                !skills.CanLearn(null, "one"), "浏览节点只读取资格，空树和缺少前置的节点不可选");
            c.Expect(!skills.TryLearn(tree, "two"), "尚未学习上层");
            c.Expect(!skills.TryLearn(tree, "last-a"), "不能提前学习顶层");
            c.Expect(skills.TryLearn(tree, "one") && skills.TryLearn(tree, "two") &&
                skills.TryLearn(tree, "three") && skills.TryLearn(tree, "core-a"), "逐层学习到第四层");
            c.Equal(8, skills.GetAvailablePoints(Bow), "第四层主修共花 28 点");
            c.Expect(!skills.CanLearn(tree, "one") && !skills.CanLearn(tree, "core-b"),
                "节点学过或余额不足时，预览与购买一致");
            c.Expect(!skills.TryLearn(tree, "one") && !skills.TryLearn(tree, "core-b"),
                "拒绝重复购买和余额不足的选项");
            c.Equal(8, skills.GetAvailablePoints(Bow), "拒绝后余额不变");
            c.Expect(skills.TryRaiseLevel(Bow, 250), "250 级取得顶层资格");
            c.Expect(!skills.TryLearn(tree, "last-b"), "余额足够也必须有该流派的第四层核心");
            c.Expect(skills.TryLearn(tree, "last-a"), "可在 250 级完成主修");
            c.Expect(character.KnowsAction(learnedAction.ActionId) &&
                character.TryGetKnownAction(learnedAction.ActionId, out var granted) && granted == learnedAction &&
                character.TryPrepareAction(0, learnedAction.ActionId), "顶层可授予行动并进入战前准备");
            var rival = c.Character("对手");
            c.Start(6, new BattleParticipant(character, "student"), new BattleParticipant(rival, "rival"));
            c.AdvanceTo(character);
            c.Expect(c.Use(character, rival, learnedAction).Accepted, "战斗管理器接受本门节点授予的已准备行动");
            c.Manager.EndBattle();
            var replacement = c.Action(learnedAction.ActionId, BattleActionKind.PhysicalDamage, 4);
            using (var renamed = new SerializedObject(learnedAction))
            {
                renamed.FindProperty("actionId").stringValue = "changed-after-teaching";
                renamed.ApplyModifiedPropertiesWithoutUndo();
            }
            c.Expect(!c.Manager.TryBeginBattle(new[] { new BattleParticipant(character, "student", new[] { replacement }),
                new BattleParticipant(rival, "rival") }, out _), "已改名的节点授予引用不可用目录中另一对象冒充");
            c.Equal(8, skills.GetAvailablePoints(Bow), "完成一条流派最低花 44 点");
            var restored = JsonUtility.FromJson<CharacterDetails>(JsonUtility.ToJson(character)).Specializations;
            c.Expect(restored.HasLearned(Bow, "last-a") && !restored.HasLearned(SpecializationId.Cooking, "last-a"),
                "读取存档后节点仍归所属分支");
            var reloadedTree = CreateTestTree(c);
            c.Expect(restored.TryRaiseLevel(Bow, 300) && restored.TryLearn(reloadedTree, "core-b"),
                "重新载入款式后仍可用稳定编号回补另一流派的第四层");
            c.Expect(!restored.TryLearn(reloadedTree, "last-b") && !restored.HasLearned(Bow, "last-b"),
                "全门保留一项顶级专精");
            c.Equal(4, restored.GetAvailablePoints(Bow), "保存、读取及补学后余额正确");
        }

        private static SpecializationTreeDataSO CreateTestTree(BattleRegressionCase c, BattleActionDataSO grantedAction = null)
        {
            // Only the optional capstone action belongs to this test tree.
            var tree = c.Definition<SpecializationTreeDataSO>(("specialization", (int)Bow));
            using var data = new SerializedObject(tree);
            var styles = data.FindProperty("styles");
            string[] styleIds = { "a", "b" };
            styles.arraySize = styleIds.Length;
            for (int i = 0; i < styleIds.Length; i++)
            {
                var entry = styles.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("styleId").stringValue = styleIds[i];
                entry.FindPropertyRelative("displayName").stringValue = styleIds[i];
            }
            var nodes = data.FindProperty("nodes");
            var entries = new (string id, int tier, string style)[]
            {
                ("one", 1, ""), ("another", 1, ""), ("two", 2, ""), ("three", 3, ""),
                ("core-a", 4, "a"), ("core-b", 4, "b"), ("last-a", 5, "a"), ("last-b", 5, "b")
            };
            nodes.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                var entry = nodes.GetArrayElementAtIndex(i);
                var (id, tier, style) = entries[i];
                entry.FindPropertyRelative("nodeId").stringValue = id;
                entry.FindPropertyRelative("displayName").stringValue = id;
                entry.FindPropertyRelative("tier").intValue = tier;
                entry.FindPropertyRelative("styleId").stringValue = style;
                if (id == "last-a") entry.FindPropertyRelative("grantedAction").objectReferenceValue = grantedAction;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            return tree;
        }

        private static void CheckAttack(BattleRegressionCase c, SpecializationId weaponSkill, int expectedBonus)
        {
            var hunter = c.Character("猎人", strength: 16, perception: 20);
            var guard = c.Character("持盾守卫", constitution: 14);
            var weapon = c.Weapon(bonus: 1, category: weaponSkill == Bow ? WeaponCategory.Ranged : WeaponCategory.Melee,
                specialization: weaponSkill, bowKind: weaponSkill == Bow ? BowKind.Longbow : BowKind.None);
            c.Expect(hunter.Specializations.TryRaiseLevel(Bow, 300), "猎人只有弓术达到 300 级");
            c.Expect(hunter.Equipment.TryEquip(weaponSkill == Bow ? CharacterEquipmentSlot.OffHand : CharacterEquipmentSlot.MainHand, weapon),
                "使用实际装备训练武器");
            if (weaponSkill == Bow) HunterAttackExample.LoadQuiver(hunter, 1);
            c.Start(6, new BattleParticipant(hunter, "hunters"),
                BattleParticipant.ForScriptedLoadout(guard, "guards", protection: new BattleProtection(c.Shield(physical: 2),
                    new[] { c.Armor(ArmorSlot.Torso, physical: 3) })));
            c.AdvanceTo(hunter);
            var shot = c.Attack(hunter, guard);
            c.Expect(shot.Critical && shot.DamageRolls.SequenceEqual(new[] { 7, 5 }), "种子 6 的暴击为 7 + 5");
            c.Equal(weaponSkill, shot.WeaponSpecialization, "战报记录实际出手的武器类别");
            c.Equal(expectedBonus, shot.SpecializationDamageBonus, "只读取实际武器的熟练度");
            c.Equal(16 + expectedBonus, shot.RawDamage, "武器、力量和熟练固定项各加一次");
            c.Equal(28 - expectedBonus, guard.CurrentHitPoints, "经盾甲及自身防御后实际扣血");
        }

        private static void CheckMasteryShots(BattleRegressionCase c)
        {
            foreach (int seed in new[] { 11, 6, 4 })
            {
                var hunter = c.Character("猎人", strength: 16, perception: 20);
                var guard = c.Character("守卫", constitution: 14);
                var bow = c.Weapon(category: WeaponCategory.Ranged, specialization: Bow, bonus: 1, bowKind: BowKind.Longbow);
                c.Expect(hunter.Specializations.TryRaiseLevel(Bow, 325), "设定 325 弓术的猎人");
                c.Expect(hunter.Equipment.TryEquip(CharacterEquipmentSlot.OffHand, bow), "装备猎弓");
                HunterAttackExample.LoadQuiver(hunter, 1);
                c.Start(seed, new BattleParticipant(hunter, "hunter"),
                    BattleParticipant.ForScriptedLoadout(guard, "guard", protection: new BattleProtection(c.Shield(physical: 2))));
                c.AdvanceTo(hunter);
                var shot = c.Attack(hunter, guard);
                c.Equal(25, shot.SpecializationBonusChancePercent, "325 级有 25% 余数收益");
                if (seed == 4)
                {
                    c.Expect(!shot.Hit && !shot.SpecializationBonusRoll.HasValue && shot.RawDamage == 0,
                        "射偏跳过熟练奖励检定");
                }
                else
                {
                    c.Expect(shot.Hit && shot.Critical && shot.SpecializationBonusRoll.HasValue,
                        "暴击后仍只掷一次熟练奖励骰");
                    int fixedBonus = seed == 11 ? 4 : 3;
                    c.Equal(seed == 11, shot.SpecializationBonusRoll.Value <= 25, "固定种子覆盖触发与未触发");
                    c.Equal(fixedBonus, shot.SpecializationDamageBonus, "逐次计算的固定熟练加值");
                    c.Equal(shot.DamageRolls.Sum() + 3 + 1 + fixedBonus, shot.RawDamage, "暴击对熟练额外奖励也只加一次");
                }
                c.Manager.EndBattle();
            }
        }
    }
}
