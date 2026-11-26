using UnityEditor;
using UnityEngine;
using WyrmTavern.Characters;

namespace WyrmTavern.Combat.Editor
{
    internal static class CharacterDataChecks
    {
        internal static void Run(BattleRegressionSuite suite)
        {
            suite.Case("词条改变上限时同步生命、魔力与耐力", c =>
            {
                var character = c.Character("守卫");
                var exhaustion = c.Definition<CharacterTraitDefinitionDataSO>();
                using (var data = new SerializedObject(exhaustion))
                {
                    data.FindProperty("traitId").stringValue = "test.exhaustion";
                    var effects = data.FindProperty("effects");
                    var stats = new[] { CharacterTraitStat.MaxHitPoints, CharacterTraitStat.MaxMana, CharacterTraitStat.MaxStamina };
                    effects.arraySize = stats.Length;
                    for (int i = 0; i < stats.Length; i++)
                    {
                        var effect = effects.GetArrayElementAtIndex(i);
                        effect.FindPropertyRelative("stat").intValue = (int)stats[i];
                        effect.FindPropertyRelative("amount").intValue = -4;
                    }
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                int hp = character.CurrentHitPoints, mana = character.CurrentMana, stamina = character.CurrentStamina;
                c.Expect(character.Traits.TryGrant(exhaustion, TraitSourceKind.Acquired, "test"), "获得词条");
                c.Equal(hp - 4, character.CurrentHitPoints, "生命降至新上限");
                c.Equal(mana - 4, character.CurrentMana, "魔力降至新上限");
                c.Equal(stamina - 4, character.CurrentStamina, "耐力降至新上限");
                c.Expect(character.Traits.TryRevoke(exhaustion.TraitId, TraitSourceKind.Acquired, "test"), "移除词条");
                c.Equal(hp - 4, character.CurrentHitPoints, "上限恢复后保留实际生命");
                c.Equal(mana - 4, character.CurrentMana, "上限恢复后保留实际魔力");
                c.Equal(stamina - 4, character.CurrentStamina, "上限恢复后保留实际耐力");
            });
            suite.Case("人物成长、烹饪与战斗专精共用预算", c =>
            {
                var owner = c.Character("酒馆老板");
                c.Equal(1, owner.CharacterLevel, "新角色等级");
                c.Expect(owner.TryInvestFocus(SpecializationId.Bow), "投入起始专注");
                c.Expect(!owner.TryInvestFocus(SpecializationId.Cooking), "不能透支共同预算");
                c.Expect(owner.TryTrain(SpecializationId.Cooking, 100), "做饭取得原始经验");
                c.Equal(2, owner.CharacterLevel, "默认表 100 原始经验达二级");
                c.Equal(1, owner.AvailableFocusPoints, "升级新增一自由点");
                c.Equal(0, owner.Specializations.GetLevel(SpecializationId.Bow), "加点及做饭没有练弓");
                c.Expect(owner.TryInvestFocus(SpecializationId.Cooking) && owner.MaxStamina == 11, "耐力上限随角色等级增长");
                owner.Specializations.TryRaiseLevel(SpecializationId.Bow, 110);
                double before = owner.Progression.TotalExperience;
                c.Expect(owner.TryTrain(SpecializationId.Bow, 17.5d), "已到个人训练极限仍获得角色经验");
                c.Equal(before + 17.5d, owner.Progression.TotalExperience, "原始经验只记一次");
                c.Equal(0d, owner.Specializations.GetExperienceIntoLevel(SpecializationId.Bow), "训练倍率为零时没有专精经验");
            });
            suite.Case("读者、关系、模板准备和存档", c =>
            {
                var teacher = c.Definition<CharacterDefinitionDataSO>();
                var chant = c.Action("life.chant", BattleActionKind.Heal, 2, BattleTargetRule.Ally);
                using (var data = new SerializedObject(teacher))
                {
                    data.FindProperty("identity.displayName").stringValue = "药师";
                    data.FindProperty("startingCharacterLevel").intValue = 5;
                    var known = data.FindProperty("startingKnowledgeRefs");
                    known.arraySize = 1;
                    known.GetArrayElementAtIndex(0).FindPropertyRelative("action").objectReferenceValue = chant;
                    data.FindProperty("startingPreparedActionIds").GetArrayElementAtIndex(1).stringValue = chant.ActionId;
                    var favorites = data.FindProperty("favoriteItemDefinitionIds");
                    favorites.arraySize = 1;
                    favorites.GetArrayElementAtIndex(0).stringValue = "copper-ring";
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                var first = teacher.CreateCharacter();
                var second = teacher.CreateCharacter();
                c.Equal(5, first.AvailableFocusPoints, "模板等级决定可投入点数");
                c.Equal(chant.ActionId, first.PreparedActionIds[1], "模板起始准备");
                c.Expect(first.TryPrepareAction(1, null) && second.PreparedActionIds[1] == chant.ActionId, "同款角色的准备互相独立");
                c.Equal("copper-ring", first.FavoriteItemDefinitionIds[0], "长期偏好款式");
                c.Expect(first.TrySetAffinity(second.InstanceId, 10), "按实例设置关系");
                c.Equal(0, second.Relationships.GetAffinity(first.InstanceId), "反向关系独立");
                c.Expect(first.Knowledge.TryStudy("ironworking", 2d, 5d), "记录个人阅读进度");
                c.Equal(0d, second.Knowledge.GetStudyProgress("ironworking"), "读者独立");
                var stored = JsonUtility.FromJson<CharacterDetails>(JsonUtility.ToJson(first));
                c.Equal(5, stored.CharacterLevel, "读取后还原等级");
                c.Equal(10, stored.Relationships.GetAffinity(second.InstanceId), "关系保存");
                c.Expect(stored.Knowledge.TryStudy("ironworking", 3d, 5d) && stored.Knowledge.Knows("ironworking"), "读档后接着读完");
                c.Equal(0d, stored.Knowledge.GetStudyProgress("ironworking"), "已掌握知识不再占研习进度");
                var migrated = JsonUtility.FromJson<CharacterDetails>("{\"identity\":{\"displayName\":\"旧老板\"}}");
                c.Equal(6, migrated.PreparedActionIds.Count, "旧角色补全六个空位");
                c.Equal(migrated.MaxStamina, migrated.CurrentStamina, "旧角色首次读取补满耐力");
            });
        }
    }
}
