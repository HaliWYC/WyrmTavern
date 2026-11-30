using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WyrmTavern.FerryLanding;
using WyrmTavern.Items;
using WyrmTavern.UI;

namespace WyrmTavern.Combat.Editor
{
    internal static class ItemQualityChecks
    {
        internal static void Register(BattleRegressionSuite suite)
        {
            suite.Case("同款物品独立保存六色品质与成色", IndependentQualityAndScore);
            suite.Case("在款式 Inspector 编辑默认品质与成色", InspectorDefaults);
            suite.Case("旧存档中的品质分数作为成色读入", SaveCompatibility);
            suite.Case("餐饮批次使用款式品质并接受实物覆盖", FoodBatches);
            suite.Case("物品信息卡分别展示品质和成色", Tooltip);
            suite.Case("皮甲的品质成色和款式参考价独立于实物磨损", ArmorCondition);
            suite.Case("材料信息卡以纯度或新鲜度展示当前状态", MaterialCondition);
        }

        private static void IndependentQualityAndScore(BattleRegressionCase c)
        {
            var standard = c.Definition<ArrowDefinitionDataSO>().CreateItem();
            c.Equal(ItemQuality.Common, standard.Quality, "未配置款式默认普遍");
            c.Equal(50, standard.QualityScore, "默认成色为 50");
            var definition = c.Definition<ArrowDefinitionDataSO>(("defaultQuality", (int)ItemQuality.Uncommon));
            foreach (int score in new[] { 0, 20, 21, 50, 80, 81, 100 })
            {
                var arrow = definition.CreateItem(score);
                c.Equal(ItemQuality.Uncommon, arrow.Quality, "成色变化时保留款式品质");
                c.Equal(score, arrow.QualityScore, "保留完整整数成色");
            }

            var exceptional = definition.CreateItem(ItemQuality.Peerless, 21);
            c.Equal(ItemQuality.Peerless, exceptional.Quality, "同款同分的特殊实物可以有独立品质");
            c.Equal(21, exceptional.QualityScore, "最高品质也能保存较低成色");
            c.Equal(ItemQuality.Uncommon, definition.DefaultQuality, "实物覆盖只作用于该实物");
            c.Equal(0, definition.CreateItem(-1).QualityScore, "最低成色为零");
            c.Equal(100, definition.CreateItem(101).QualityScore, "最高成色为一百");
        }

        private static void SaveCompatibility(BattleRegressionCase c)
        {
            var legacy = JsonUtility.FromJson<ArrowItemDetails>("{\"instanceId\":\"legacy-arrow\",\"quality\":96}");
            c.Equal("legacy-arrow", legacy.InstanceId, "旧实物编号保留");
            c.Equal(96, legacy.QualityScore, "旧分数完整读入成色");
            c.Equal(ItemQuality.Common, legacy.Quality, "旧分数不推导六色品质");

            var definition = c.Definition<ArrowDefinitionDataSO>();
            var arrow = definition.CreateItem(ItemQuality.Precious, 73);
            var restored = JsonUtility.FromJson<ArrowItemDetails>(JsonUtility.ToJson(arrow));
            c.Equal(arrow.InstanceId, restored.InstanceId, "新存档保留实物身份");
            c.Equal(ItemQuality.Precious, restored.Quality, "新存档保留独立品质");
            c.Equal(73, restored.QualityScore, "新存档保留独立成色");
        }

        private static void InspectorDefaults(BattleRegressionCase c)
        {
            var definition = c.Definition<ArmorDefinitionDataSO>();
            var first = definition.CreateItem();
            var inspector = UnityEditor.Editor.CreateEditor(definition);
            try
            {
                c.Expect(inspector is WyrmTavern.Items.Editor.ItemDefinitionEditor, "护甲使用展示默认品质和成色的物品 Inspector");
                var serialized = inspector.serializedObject;
                serialized.FindProperty("defaultQuality").enumValueIndex = (int)ItemQuality.Precious;
                serialized.FindProperty("defaultQualityScore").intValue = 83;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var next = definition.CreateItem();
                c.Equal(ItemQuality.Precious, next.Quality, "新的实物使用 Inspector 所选品质");
                c.Equal(83, next.QualityScore, "新的实物使用 Inspector 填写的成色");
                c.Equal(ItemQuality.Common, first.Quality, "已生成实物保留原品质");
                c.Equal(50, first.QualityScore, "已生成实物保留原成色");
                c.Equal(83, definition.CreateItem(ItemQuality.Rare).QualityScore, "仅覆盖品质仍继承款式成色");
                c.Equal(0, definition.CreateItem(0).QualityScore, "制作结果可以覆盖成色为零");
                serialized.FindProperty("defaultQualityScore").intValue = 0;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                c.Equal(0, definition.CreateItem().QualityScore, "Inspector 设定的零成色被保留");
            }
            finally
            {
                Object.DestroyImmediate(inspector);
            }
        }

        private static void FoodBatches(BattleRegressionCase c)
        {
            var recipe = c.Definition<FoodAndDrinkDefinitionDataSO>(("defaultQuality", (int)ItemQuality.Rare),
                ("defaultQualityScore", 84));
            c.Equal(84, recipe.CreateBatch(6).QualityScore, "整批餐饮默认使用配方成色");
            c.Equal(84, recipe.CreateBatch(6, ItemQuality.Common).QualityScore, "仅覆写批次品质时沿用配方成色");
            var batch = recipe.CreateBatch(6, 37);
            c.Equal(ItemQuality.Rare, batch.Quality, "制作批次继承款式品质");
            c.Equal(37, batch.QualityScore, "批次保存制作得到的分数");
            var special = recipe.CreateBatch(6, ItemQuality.Legendary, 37);
            c.Equal(ItemQuality.Legendary, special.Quality, "特殊批次保存覆盖品质");
            c.Equal(37, special.QualityScore, "两个同分批次可有不同品质");
            c.Equal(6, special.RemainingServings, "指定品质时保持整批份数");
        }

        private static void Tooltip(BattleRegressionCase c)
        {
            var definition = c.Definition<ArrowDefinitionDataSO>();
            var grades = new[]
            {
                (ItemQuality.Common, "普遍"), (ItemQuality.Uncommon, "稀有"), (ItemQuality.Rare, "罕见"),
                (ItemQuality.Precious, "珍贵"), (ItemQuality.Legendary, "传说"), (ItemQuality.Peerless, "稀世")
            };
            var colors = new HashSet<Color32>();
            foreach (var (quality, label) in grades)
            {
                var arrow = definition.CreateItem(quality, 83);
                var basic = ItemTooltipContent.Build(arrow);
                var expanded = ItemTooltipContent.Build(arrow, true);
                c.Expect(basic.Body.Contains("品质　" + label) && expanded.Body.Contains("品质　" + label),
                    "两种信息卡均列出品质 " + label);
                c.Expect(basic.Body.Contains("成色　83 / 100") && expanded.Body.Contains("成色　83 / 100"),
                    "基础和展开信息都显示成色");
                c.Expect(colors.Add(basic.QualityColor), "每种品质有独立色标");
                c.Equal(basic.QualityColor, expanded.QualityColor, "展开信息卡时保持品质颜色");
            }

            var ware = JsonUtility.FromJson<TradeScreenPlan.Item>(
                "{\"id\":\"test-ware\",\"label\":\"柜台珍品\",\"qualityTier\":3,\"quality\":17,\"price\":15}");
            var tradeCard = ItemTooltipContent.Build(ware);
            c.Expect(tradeCard.Body.Contains("品质　珍贵") && tradeCard.Body.Contains("成色　17 / 100") &&
                tradeCard.Body.Contains("报价　15 金币"), "柜台沿用实物的两维标记并保留报价");
            c.Equal(string.Empty, tradeCard.Condition, "柜台货物缺少状态记录时省略耐久");
            c.Equal(string.Empty, ItemTooltipContent.Build(definition.CreateItem()).Condition, "普通箭矢没有耐久");
        }

        private static void ArmorCondition(BattleRegressionCase c)
        {
            var definition = AssetDatabase.LoadAssetAtPath<ArmorDefinitionDataSO>("Assets/GameData/Item/Equipment/HunterJerkin.asset");
            var jerkin = (ArmorItemDetails)definition.CreateItem(ItemQuality.Uncommon, 87);
            int maximum = jerkin.Durability.Max;
            var fresh = ItemTooltipContent.Build(jerkin);
            c.Equal($"耐久　{maximum} / {maximum}", fresh.Condition, "完整皮甲的耐久直接显示在基础卡");
            c.Expect(fresh.Facts.Contains($"参考价　{definition.BasePrice} 金币"), "皮甲显示款式参考价");

            int remaining = maximum / 2;
            JsonUtility.FromJsonOverwrite($"{{\"current\":{remaining}}}", jerkin.Durability);
            var worn = ItemTooltipContent.Build(jerkin, true);
            c.Equal($"耐久　{remaining} / {maximum}", worn.Condition, "同一件皮甲的状态读取磨损后的实物耐久");
            c.Equal(ItemQuality.Uncommon, jerkin.Quality, "磨损后仍是稀有皮甲");
            c.Equal(87, jerkin.QualityScore, "耐久损耗保留实物成色");
            c.Equal(fresh.Facts, worn.Facts, "实物磨损保留原款式的参考价");
            c.Expect(!worn.Details.Contains("耐久"), "展开详情不重复实物耐久");
        }

        private static void MaterialCondition(BattleRegressionCase c)
        {
            var ore = (OreDetails)c.Definition<OreDefinitionDataSO>().CreateItem(ItemQuality.Rare, 72);
            JsonUtility.FromJsonOverwrite("{\"purity\":64}", ore);
            var kidney = (BiologicalMaterialDetails)AssetDatabase.LoadAssetAtPath<BiologicalMaterialDefinitionDataSO>(
                "Assets/GameData/Item/Material/OxKidney.asset").CreateItem(ItemQuality.Rare, 72);
            JsonUtility.FromJsonOverwrite("{\"freshness\":39}", kidney.Freshness);

            foreach (var expanded in new[] { false, true })
            {
                var oreCard = ItemTooltipContent.Build(ore, expanded);
                var kidneyCard = ItemTooltipContent.Build(kidney, expanded);
                c.Equal("纯度　64%", oreCard.Condition, "矿石状态读取实际纯度");
                c.Equal("新鲜度　39%", kidneyCard.Condition, "牛肾状态读取实际新鲜度");
                c.Expect(!oreCard.Details.Contains("纯度") && !kidneyCard.Details.Contains("新鲜度"),
                    "专属详情只保留状态以外的内容");
            }
        }
    }
}
