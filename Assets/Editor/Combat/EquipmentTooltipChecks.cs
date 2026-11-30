using System.Linq;
using UnityEditor;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.FerryLanding;
using WyrmTavern.FerryLanding.Editor;
using WyrmTavern.Items;
using WyrmTavern.UI;

namespace WyrmTavern.Combat.Editor
{
    internal static class EquipmentTooltipChecks
    {
        internal static void Register(BattleRegressionSuite suite)
        {
            suite.Case("武器的基础范围和骰式使用同一组数据", WeaponRoll);
            suite.Case("盾牌卡读取当前格挡与磨损防护", WornShield);
            suite.Case("装备关联的招式从行动款式读取且不写入所学", RelatedAction);
            suite.Case("柜台皮甲引用同款基础防护并保留各自的报价", TradeCatalogue);
        }

        private static void WeaponRoll(BattleRegressionCase c)
        {
            var card = ItemTooltipContent.Build(c.Weapon(sides: 6, bonus: 3, diceCount: 2, accuracy: 1));
            c.Equal("武器伤害　5–15", card.Primary, "固定加成在上下限都只加一次");
            c.Equal("2d6+3 · 物理", card.RollFormula, "保留伤害来源与骰式");
            c.Equal("命中修正　+1", card.EquipmentFeatures, "反映武器实际的命中加值");
            var reduced = ItemTooltipContent.Build(c.Weapon(sides: 6, bonus: -4));
            c.Equal("武器伤害　0–2", reduced.Primary, "武器自身的伤害范围最低为零");
            c.Equal("1d6-4 · 物理", reduced.RollFormula, "负修正在骰式中保留");
            c.Equal(string.Empty, reduced.EquipmentFeatures, "没有特殊效果的武器省略效果区");
        }

        private static void WornShield(BattleRegressionCase c)
        {
            var shield = c.Shield(physical: 8, magic: 4);
            JsonUtility.FromJsonOverwrite("{\"current\":50}", shield.Durability);
            var card = ItemTooltipContent.Build(shield);
            c.Equal("物抗　6　　魔抗　3", card.Primary, "半耐久时显示盾牌提供的实际抗性");
            c.Equal("被动　全身格挡", card.EquipmentFeatures, "基础卡展示全身保护");
            c.Expect(ItemTooltipContent.Build(shield, true).EquipmentFeatures.Contains("任一部位"), "展开解释格挡范围");
            JsonUtility.FromJsonOverwrite("{\"current\":0}", shield.Durability);
            var broken = ItemTooltipContent.Build(shield);
            c.Equal("物抗　0　　魔抗　0", broken.Primary, "损毁的盾牌不再提供减伤");
            c.Expect(broken.EquipmentFeatures.Contains("已损毁"), "明确当前格挡已失效");
        }

        private static void RelatedAction(BattleRegressionCase c)
        {
            var sword = c.Weapon(specialization: SpecializationId.Sword);
            var action = c.Action("test.parry", BattleActionKind.PhysicalDamage, 3);
            using (var serialized = new SerializedObject(action))
            {
                serialized.FindProperty("displayName").stringValue = "拨剑";
                serialized.FindProperty("description").stringValue = "用剑拨开目标的防守。";
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            using (var serialized = new SerializedObject(sword.Definition))
            {
                var actions = serialized.FindProperty("relatedActions");
                actions.arraySize = 1;
                actions.GetArrayElementAtIndex(0).objectReferenceValue = action;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            c.Equal("关联招式　拨剑", ItemTooltipContent.Build(sword).EquipmentFeatures, "基础卡只显示行动的名称");
            c.Expect(ItemTooltipContent.Build(sword, true).EquipmentFeatures.Contains(action.Description), "展开时显示行动本身的说明");
            var wearer = c.Character("守卫");
            c.Expect(wearer.Equipment.TryEquip(CharacterEquipmentSlot.MainHand, sword), "穿戴实际装备");
            c.Expect(!wearer.KnowsAction(action.ActionId) && !wearer.TryPrepareAction(0, action.ActionId),
                "查看或穿戴关联装备都不授予永久所学或战斗权限");
        }

        private static void TradeCatalogue(BattleRegressionCase c)
        {
            var layout = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/GameData/Trade/FerryTavern/scene.json");
            var plan = JsonUtility.FromJson<TradeScreenPlan>(layout.text);
            var definitions = ManagementMapBuilder.ResolveTradeDefinitions(plan);
            plan.BindItemDefinitions(definitions);
            var customer = plan.items.Single(item => item.id == "jerkin");
            var keeper = plan.items.Single(item => item.id == "spare-jerkin");
            c.Expect(customer.ReferenceDefinition is ArmorDefinitionDataSO && customer.ReferenceDefinition == keeper.ReferenceDefinition,
                "重建场景可将两件皮甲解析到同一个护甲款式");
            c.Expect(AssetDatabase.GetDependencies(ManagementMapBuilder.EntranceScenePath, false)
                .Contains(AssetDatabase.GetAssetPath(customer.ReferenceDefinition)), "现有入口场景保存该款式的直接引用");
            var armor = (ArmorDefinitionDataSO)customer.ReferenceDefinition;
            string rated = $"款式物抗　{armor.Protection.PhysicalResistance}　　款式魔抗　{armor.Protection.MagicResistance}";
            var customerCard = ItemTooltipContent.Build(customer);
            var keeperCard = ItemTooltipContent.Build(keeper, true);
            c.Equal(rated, customerCard.Primary, "基础卡展示款式防护");
            c.Equal(rated, keeperCard.Primary, "展开仍使用同一款式数据");
            c.Expect(customerCard.Facts.Contains("报价　15 金币") && customerCard.Facts.Contains("归属　客人") &&
                keeperCard.Facts.Contains("报价　32 金币") && keeperCard.Facts.Contains("归属　老板"), "两件货物各自保留 JSON 报价和归属");
            c.Expect(customerCard.Condition == string.Empty && keeperCard.Condition == string.Empty, "未录入实物耐久时不推算状态");
            plan.BindItemDefinitions(null);
            c.Equal(string.Empty, ItemTooltipContent.Build(customer).Primary, "款式不可用时只显示已有交易资料");
        }
    }
}
