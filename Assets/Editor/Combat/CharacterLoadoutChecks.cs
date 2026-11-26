using System.Linq;
using UnityEditor;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.Combat.Editor
{
    internal static class CharacterLoadoutChecks
    {
        internal static void Run(BattleRegressionSuite suite)
        {
            suite.Case("天赋的多个来源、面板和战斗条件各自结算", CheckTraits);
            suite.Case("装备的部位、双手占格、实物保存及独占戒指", CheckEquipment);
            suite.Case("一件饰品不能同时交给敌我双方，入战锁定装备", CheckEquipmentAtEntry);
        }

        private static void CheckTraits(BattleRegressionCase c)
        {
            var trait = c.Definition<CharacterTraitDefinitionDataSO>();
            using (var data = new SerializedObject(trait))
            {
                data.FindProperty("traitId").stringValue = "test.field-experience";
                var effects = data.FindProperty("effects");
                effects.arraySize = 5;
                var attack = effects.GetArrayElementAtIndex(0);
                attack.FindPropertyRelative("stat").intValue = (int)CharacterTraitStat.PhysicalAttack;
                attack.FindPropertyRelative("amount").intValue = 3;
                var critical = effects.GetArrayElementAtIndex(1);
                critical.FindPropertyRelative("trigger").intValue = (int)CharacterTraitTrigger.OnCriticalHit;
                critical.FindPropertyRelative("stat").intValue = (int)CharacterTraitStat.PhysicalAttack;
                critical.FindPropertyRelative("amount").intValue = 2;
                var focus = effects.GetArrayElementAtIndex(2);
                focus.FindPropertyRelative("kind").intValue = (int)TraitEffectKind.Focus;
                focus.FindPropertyRelative("specialization").intValue = (int)SpecializationId.Bow;
                focus.FindPropertyRelative("amount").intValue = 1;
                var limit = effects.GetArrayElementAtIndex(3);
                limit.FindPropertyRelative("kind").intValue = (int)TraitEffectKind.TrainingLimit;
                limit.FindPropertyRelative("specialization").intValue = (int)SpecializationId.Bow;
                limit.FindPropertyRelative("amount").intValue = 25;
                var alert = effects.GetArrayElementAtIndex(4);
                alert.FindPropertyRelative("kind").intValue = (int)TraitEffectKind.Rule;
                alert.FindPropertyRelative("rule").intValue = (int)CharacterTraitRule.ResistSurprise;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            var character = c.Character("猎人");
            var traits = character.Traits;
            c.Expect(traits.TryGrant(trait, TraitSourceKind.Bloodline, "line") &&
                traits.TryGrant(trait, TraitSourceKind.Profession, "hunter"), "同一词条可保留两个独立来源");
            c.Expect(!traits.TryGrant(trait, TraitSourceKind.Profession, "hunter"), "重复授予同一来源不产生额外效果");
            c.Equal(3, character.PhysicalAttack, "两个来源的常驻物攻只计一次");
            c.Equal(2, traits.GetBonus(CharacterTraitStat.PhysicalAttack, CharacterTraitTrigger.OnCriticalHit),
                "条件物攻在暴击时单独生效");
            c.Equal(0, traits.GetBonus(CharacterTraitStat.PhysicalAttack, CharacterTraitTrigger.OnHit),
                "普通命中没有额外固定值");
            c.Equal(1, traits.GetFocusBonus(SpecializationId.Bow), "定向的弓术专注");
            c.Equal(25, traits.GetTrainingLimitBonus(SpecializationId.Bow), "定向的训练上限修正");
            c.Equal(0, traits.GetFocusBonus(SpecializationId.Cooking), "弓术天赋不加成烹饪");
            var restored = JsonUtility.FromJson<CharacterDetails>(JsonUtility.ToJson(character)).Traits;
            c.Equal(2, restored.Entries.Count, "读取角色后保留两个授予来源");
            c.Expect(restored.TryRevoke(trait.TraitId, TraitSourceKind.Bloodline, "line") && restored.ResistsSurprise,
                "移除一个来源，另一个来源仍授予警觉");
            c.Expect(restored.TryRevoke(trait.TraitId, TraitSourceKind.Profession, "hunter") && !restored.ResistsSurprise,
                "移除最后来源后警觉失效");
        }

        private static void CheckEquipment(BattleRegressionCase c)
        {
            var character = c.Character("战士");
            var equipment = character.Equipment;
            var weapon = c.Weapon(grip: WeaponGrip.TwoHanded);
            var shield = c.Shield(physical: 2);
            var armor = c.Armor(ArmorSlot.Head);
            c.Expect(equipment.TryEquip(CharacterEquipmentSlot.MainHand, weapon), "大剑可以双手握持");
            c.Equal(weapon, equipment.GetItem(CharacterEquipmentSlot.OffHand), "双手握同一把剑");
            c.Expect(!equipment.TryEquip(CharacterEquipmentSlot.OffHand, shield), "握大剑时不能再拿盾");
            c.Expect(!equipment.TryEquip(CharacterEquipmentSlot.Torso, armor) && equipment.TryEquip(CharacterEquipmentSlot.Head, armor),
                "只有头部可以戴头盔");
            var restored = JsonUtility.FromJson<CharacterDetails>(JsonUtility.ToJson(character)).Equipment;
            c.Expect(restored.IsValid && restored.MainHandWeapon != null &&
                restored.MainHandWeapon.InstanceId == weapon.InstanceId && restored.GetArmor().Single().InstanceId == armor.InstanceId,
                "读回双手武器与头盔的实物编号和类型");
            c.Equal(restored.GetItem(CharacterEquipmentSlot.OffHand), restored.GetItem(CharacterEquipmentSlot.MainHand),
                "两手读回同一实物");
            c.Equal(2, restored.EquippedItemIds.Count(), "两件穿戴实物各被统计一次");
            c.Expect(restored.TryUnequip(CharacterEquipmentSlot.OffHand) && restored.TryEquip(CharacterEquipmentSlot.MainHand, shield),
                "从任一手卸下双手武器，原占据的两手都能使用");
            var exclusive = c.Definition<AccessoryDefinitionDataSO>(("ringRule", (int)RingEquipRule.OccupiesBothSlots));
            var first = (AccessoryItemDetails)exclusive.CreateItem();
            var second = (AccessoryItemDetails)exclusive.CreateItem();
            c.Expect(restored.TryEquip(CharacterEquipmentSlot.Ring1, first) &&
                !restored.TryEquip(CharacterEquipmentSlot.Ring2, second), "只能同时戴一枚独占两格的戒指");
        }

        private static void CheckEquipmentAtEntry(BattleRegressionCase c)
        {
            var hunter = c.Character("猎人");
            var guard = c.Character("守卫");
            var ring = (AccessoryItemDetails)c.Definition<AccessoryDefinitionDataSO>().CreateItem();
            c.Expect(hunter.Equipment.TryEquip(CharacterEquipmentSlot.Ring1, ring) &&
                guard.Equipment.TryEquip(CharacterEquipmentSlot.Ring2, ring), "构造跨人物重复的同一枚戒指");
            var roster = new[] { new BattleParticipant(hunter, "hunters"), new BattleParticipant(guard, "guards") };
            c.Expect(!c.Manager.TryBeginBattle(roster, out _, 1), "权威端拒绝参战者重复装备同一件饰品");
            c.Expect(guard.Equipment.TryUnequip(CharacterEquipmentSlot.Ring2), "拒绝开战后仍可整理装备");
            c.Start(1, roster);
            c.Expect(!hunter.Equipment.TryUnequip(CharacterEquipmentSlot.Ring1), "入战锁定装备");
            c.Manager.EndBattle();
            c.Expect(hunter.Equipment.TryUnequip(CharacterEquipmentSlot.Ring1), "脱战释放装备锁定");
        }
    }
}
