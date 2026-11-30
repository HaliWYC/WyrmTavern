using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.FerryLanding;
using WyrmTavern.Items;

namespace WyrmTavern.UI
{
    public readonly struct ItemTooltipContent
    {
        public string Title { get; }
        public string Subtitle { get; }
        public string QualityLabel { get; }
        public string Condition { get; }
        public string Primary { get; }
        public string RollFormula { get; }
        public string EquipmentFeatures { get; }
        public string Facts { get; }
        public string Details { get; }
        public string Body { get; }
        public Color32 QualityColor { get; }

        private ItemTooltipContent(ItemDetails item, string subtitle, string facts,
            string condition = "", string primary = "", string details = "", string rollFormula = "", string equipmentFeatures = "")
        {
            var quality = QualityAppearance(item.Quality);
            Title = item.DisplayName;
            Subtitle = subtitle;
            QualityLabel = quality.label;
            QualityColor = quality.color;
            Condition = condition;
            Primary = primary;
            RollFormula = rollFormula;
            EquipmentFeatures = equipmentFeatures;
            Facts = item.IsAppraised ? $"已鉴定\n{facts}" : facts;
            Details = details;
            var rows = new List<string> { $"品质　{QualityLabel}", $"成色　{item.QualityScore} / 100" };
            if (Condition.Length > 0) rows.Add(Condition);
            if (Primary.Length > 0) rows.Add(Primary);
            if (RollFormula.Length > 0) rows.Add(RollFormula);
            if (EquipmentFeatures.Length > 0) rows.Add(EquipmentFeatures);
            if (Facts.Length > 0) rows.Add(Facts);
            if (Details.Length > 0) rows.Add(Details);
            Body = string.Join("\n", rows);
        }

        private static (string label, Color32 color) QualityAppearance(ItemQuality quality) => quality switch
        {
            ItemQuality.Common => ("普遍", new Color32(249, 247, 238, 255)),
            ItemQuality.Uncommon => ("稀有", new Color32(76, 142, 71, 255)),
            ItemQuality.Rare => ("罕见", new Color32(61, 124, 187, 255)),
            ItemQuality.Precious => ("珍贵", new Color32(148, 88, 170, 255)),
            ItemQuality.Legendary => ("传说", new Color32(246, 199, 58, 255)),
            ItemQuality.Peerless => ("稀世", new Color32(190, 59, 54, 255)),
            _ => throw new System.ArgumentOutOfRangeException(nameof(quality), quality, null)
        };

        public static ItemTooltipContent Build(ItemDetails item, bool expanded = false, int quarterTurns = 0)
        {
            if (item == null) return default;
            if (item is TradeScreenPlan.Item goods) return TradeContent(goods, expanded);

            var size = item.GetOccupiedSize(quarterTurns);
            string footprint = $"占格　{size.x} × {size.y}";
            var definition = item.Definition;
            if (!definition) return new ItemTooltipContent(item, string.Empty, footprint);

            string kilograms = (item.WeightGrams / 1000m).ToString("0.###", CultureInfo.InvariantCulture);
            string price = item.CanTrade ? $"参考价　{definition.BasePrice} 金币" : "不可交易";
            string facts = $"{footprint}　　重量　{kilograms} kg\n{price}";
            string primary = PrimaryText(item, out string rollFormula);
            return new ItemTooltipContent(item, Classification(definition), facts, ConditionText(item),
                primary, expanded ? DetailText(item) : string.Empty, rollFormula,
                EquipmentFeatureText(definition as EquipmentDefinitionDataSO, expanded, item as ShieldItemDetails));
        }

        private static string PrimaryText(ItemDetails item, out string rollFormula)
        {
            rollFormula = string.Empty;
            switch (item)
            {
                case WeaponItemDetails weapon when weapon.WeaponDefinition.HasNormalAttack:
                    return WeaponDamageText(weapon.WeaponDefinition, out rollFormula);
                case ArmorItemDetails armor:
                    return ProtectionText(armor.CurrentProtection);
                case ShieldItemDetails shield:
                    return ProtectionText(shield.CurrentProtection);
                case QuiverItemDetails quiver:
                    return $"装填　{quiver.Count} / {quiver.Capacity} 支";
                default:
                    return string.Empty;
            }
        }

        private static string WeaponDamageText(WeaponDefinitionDataSO attack, out string rollFormula)
        {
            string bonus = attack.AttackDamageBonus == 0 ? string.Empty : Signed(attack.AttackDamageBonus);
            rollFormula = $"{attack.AttackDiceCount}d{attack.AttackDieSides}{bonus} · 物理";
            long minimum = Math.Clamp((long)attack.AttackDiceCount + attack.AttackDamageBonus, 0L, int.MaxValue);
            long maximum = Math.Clamp((long)attack.AttackDiceCount * attack.AttackDieSides + attack.AttackDamageBonus, 0L, int.MaxValue);
            return minimum == maximum ? $"武器伤害　{minimum}" : $"武器伤害　{minimum}–{maximum}";
        }

        private static string EquipmentFeatureText(EquipmentDefinitionDataSO equipment, bool expanded, ShieldItemDetails shield = null)
        {
            if (!equipment) return string.Empty;
            var rows = new List<string>();
            if (equipment is WeaponDefinitionDataSO weapon && weapon.HasNormalAttack)
            {
                int accuracy = weapon.AccuracyModifier;
                if (accuracy != 0) rows.Add($"命中修正　{Signed(accuracy)}");
            }
            if (equipment is ShieldDefinitionDataSO shieldType &&
                (shieldType.Protection.PhysicalResistance > 0 || shieldType.Protection.MagicResistance > 0))
            {
                if (shield == null) rows.Add("款式被动　全身格挡");
                else if (shield.Durability.Current == 0) rows.Add("全身格挡（盾牌已损毁）");
                else rows.Add(expanded ? "全身格挡　任一部位受击时，先由盾牌抵挡。" : "被动　全身格挡");
            }
            foreach (var action in equipment.RelatedActions)
            {
                if (!action || !action.CanPrepare || string.IsNullOrWhiteSpace(action.DisplayName)) continue;
                rows.Add($"关联招式　{action.DisplayName}");
                if (expanded && !string.IsNullOrWhiteSpace(action.Description))
                    rows.Add(action.Description);
            }
            return string.Join("\n", rows);
        }

        private static ItemTooltipContent TradeContent(TradeScreenPlan.Item item, bool expanded)
        {
            var rows = new List<string> { $"占格　{item.OccupiedCols} × {item.OccupiedRows}" };
            if (item.price > 0 && item.CanTrade) rows.Add($"报价　{item.price} 金币");
            if (!item.CanTrade) rows.Add("不可交易");
            rows.Add(item.guestItem || item.delivered ? "归属　客人" : "归属　老板");
            string details = string.Empty;
            if (expanded)
            {
                string location = item.Zone switch
                {
                    TradeZone.GuestStock => "客人待交易区",
                    TradeZone.Cabinet => "老板下柜",
                    _ => "交易台面"
                };
                details = item.delivered ? "已交付" : $"位置　{location}";
            }
            string category = item.category == TradeCategory.Any ? string.Empty : TradeDeal.CategoryLabel(item.category);
            string formula = string.Empty;
            string primary = item.ReferenceDefinition switch
            {
                ArmorDefinitionDataSO armor => ProtectionText(armor.Protection, true),
                ShieldDefinitionDataSO shield => ProtectionText(shield.Protection, true),
                WeaponDefinitionDataSO weapon when weapon.HasNormalAttack => WeaponDamageText(weapon, out formula),
                _ => string.Empty
            };
            return new ItemTooltipContent(item, category, string.Join("\n", rows), primary: primary, details: details,
                rollFormula: formula, equipmentFeatures: EquipmentFeatureText(item.ReferenceDefinition as EquipmentDefinitionDataSO, expanded));
        }

        private static string Signed(int number) =>
            number.ToString("+0;-0;0", CultureInfo.InvariantCulture);

        private static string ProtectionText(ProtectionValues protection, bool catalogue = false) => catalogue
            ? $"款式物抗　{protection.PhysicalResistance}　　款式魔抗　{protection.MagicResistance}"
            : $"物抗　{protection.PhysicalResistance}　　魔抗　{protection.MagicResistance}";

        private static string ConditionText(ItemDetails item)
        {
            var rows = new List<string>();
            var durability = item switch
            {
                EquipmentItemDetails equipment => equipment.Durability,
                ToolDetails tool => tool.Durability,
                BookDetails book => book.Durability,
                PotionDetails potion => potion.Durability,
                CastScrollDetails scroll => scroll.Durability,
                _ => null
            };
            if (durability != null) rows.Add($"耐久　{durability.Current} / {durability.Max}");
            var freshness = item switch
            {
                BiologicalMaterialDetails material => material.Freshness,
                FoodAndDrinkDetails food => food.Freshness,
                PotionDetails potion => potion.Freshness,
                _ => null
            };
            if (freshness != null) rows.Add($"新鲜度　{freshness.Freshness}%");
            if (item is OreDetails ore) rows.Add($"纯度　{ore.Purity}%");
            return string.Join("\n", rows);
        }

        private static string DetailText(ItemDetails item)
        {
            var rows = new List<string>();
            switch (item)
            {
                case WeaponItemDetails weapon:
                    AddWeaponDetails(rows, weapon);
                    break;
                case ShieldItemDetails _:
                    rows.Add("握持　单手");
                    break;
                case QuiverItemDetails quiver:
                    rows.Add("装备位置　右手");
                    if (quiver.SelectedArrow) rows.Add($"当前箭种　{quiver.SelectedArrow.DisplayName}");
                    var seen = new HashSet<ArrowDefinitionDataSO>();
                    foreach (var arrow in quiver.LoadedArrows)
                        if (arrow?.Definition is ArrowDefinitionDataSO kind && seen.Add(kind))
                            rows.Add($"{kind.DisplayName}　× {quiver.CountOf(kind)}");
                    break;
                case ArrowItemDetails _:
                    rows.Add("用于弓射击，每次消耗 1 支。");
                    break;
                case FoodAndDrinkDetails food:
                    rows.Add($"剩余份数　{food.RemainingServings}");
                    break;
                case PotionDetails potion:
                    rows.Add($"剩余剂量　{potion.RemainingDoses}");
                    break;
                case CastScrollDetails scroll:
                    rows.Add($"剩余充能　{scroll.RemainingCharges}");
                    break;
                case BookDetails book:
                    rows.Add($"完整度　{book.ContentCompleteness}%");
                    break;
            }

            switch (item.Definition)
            {
                case ArmorDefinitionDataSO armor:
                    string slot = armor.EquipSlot switch
                    {
                        ArmorSlot.Head => "头部", ArmorSlot.Torso => "躯干", ArmorSlot.Hands => "手部", _ => "足部"
                    };
                    string weight = armor.WeightClass switch
                    {
                        ArmorWeightClass.Light => "轻甲", ArmorWeightClass.Heavy => "重甲", _ => "中甲"
                    };
                    rows.Add($"穿戴　{slot} · {weight}");
                    break;
                case AccessoryDefinitionDataSO accessory:
                    string accessorySlot = accessory.AccessoryKind switch
                    {
                        AccessoryKind.Ring when accessory.RingRule == RingEquipRule.OccupiesBothSlots => "双戒指位",
                        AccessoryKind.Ring => "戒指", AccessoryKind.Necklace => "项链", AccessoryKind.Belt => "腰带",
                        AccessoryKind.Bracelet => "手环", _ => "佩饰"
                    };
                    rows.Add($"穿戴　{accessorySlot}");
                    break;
                case BiologicalMaterialDefinitionDataSO biological when !string.IsNullOrWhiteSpace(biological.Part):
                    rows.Add($"部位　{biological.Part}");
                    break;
                case IntermediateMaterialDefinitionDataSO product:
                    string kind = product.ProductKind switch
                    {
                        IntermediateMaterialKind.Metal => "金属制品", IntermediateMaterialKind.Hide => "毛皮制品",
                        IntermediateMaterialKind.Plant => "草木制品", IntermediateMaterialKind.Magic => "魔法制品", _ => null
                    };
                    if (kind != null) rows.Add($"制品种类　{kind}");
                    break;
                case StorageContainerDefinitionDataSO storage:
                    rows.Add($"收纳空间　{storage.CapacityGridSize.x} × {storage.CapacityGridSize.y}");
                    break;
                case ServingContainerDefinitionDataSO vessel:
                    rows.Add($"容量　{vessel.CapacityServings} 份");
                    break;
            }
            return string.Join("\n", rows);
        }

        private static void AddWeaponDetails(List<string> rows, WeaponItemDetails weapon)
        {
            var definition = weapon.WeaponDefinition;
            if (definition.IsBow) rows.Add("装备位置　左手　　配用　右手箭袋");
            else
            {
                string grip = definition.GripModes switch
                {
                    WeaponGrip.OneHanded => "单手", WeaponGrip.TwoHanded => "双手",
                    WeaponGrip.OneHanded | WeaponGrip.TwoHanded => "单手或双手", _ => null
                };
                if (grip != null) rows.Add($"握持　{grip}");
            }
            if (definition.HasNormalAttack)
            {
                if (definition.NormalAttackSpecialization != SpecializationId.None)
                    rows.Add($"对应专精　{CharacterSheetView.SpecializationName(definition.NormalAttackSpecialization)}");
            }
            if (definition.MaxCharges > 0) rows.Add($"充能　{weapon.CurrentCharges} / {definition.MaxCharges}");
        }

        private static string Classification(ItemDefinitionDataSO definition)
        {
            string category = definition.Category switch
            {
                ItemCategory.Equipment => "装备", ItemCategory.Supply => "补给品", ItemCategory.Material => "材料",
                ItemCategory.Tool => "工具", ItemCategory.Miscellaneous => "杂物与容器", _ => "凭证与遗物"
            };
            string branch = definition.Branch switch
            {
                ItemBranch.Weapon => "武器", ItemBranch.Armor => "护甲", ItemBranch.Shield => "盾牌",
                ItemBranch.Accessory => "饰品", ItemBranch.Quiver => "箭袋",
                ItemBranch.Ammunition => definition is ArrowDefinitionDataSO ? "弹药 · 箭矢" : "弹药",
                ItemBranch.FoodAndDrink => "餐饮", ItemBranch.Potion => "药水", ItemBranch.CastScroll => "施法卷轴",
                ItemBranch.Book => "书籍", ItemBranch.AnimalMaterial => "动物材料", ItemBranch.PlantMaterial => "植物材料",
                ItemBranch.Ore => "矿石", ItemBranch.IntermediateMaterial => "半成品", ItemBranch.MagicMaterial => "魔法材料",
                ItemBranch.AppraisalTool => "鉴定工具", ItemBranch.GatheringAndHuntingTool => "采集与狩猎工具",
                ItemBranch.CraftingAndMaintenanceTool => "制作与维护工具", ItemBranch.ServingContainer => "日用容器",
                ItemBranch.Miscellaneous => "普通杂物", ItemBranch.Decoration => "装饰品", ItemBranch.StorageContainer => "收纳容器",
                ItemBranch.KeyAndPass => "钥匙与通行凭证", ItemBranch.LetterAndDeed => "信件与契据", ItemBranch.Relic => "遗物",
                _ => string.Empty
            };
            return string.IsNullOrEmpty(branch) ? category : $"{category} · {branch}";
        }
    }
}
