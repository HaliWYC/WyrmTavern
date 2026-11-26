using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.Combat.Editor
{
    internal static class BattleProtectionChecks
    {
        internal static void Run(BattleRegressionSuite suite)
        {
            suite.Case("全盾挡：没有余伤交给胸甲或负物防", FullShieldBlock);
            suite.Case("胸甲全挡：分项取整为零仍扣基础耐久", FullArmorBlock);
            suite.Case("零对应抗性：伤害穿过盾和甲，两件装备都不磨损", MissingResistance);
            suite.Case("混合伤害：一个分量被盾全挡，另一个单独参与胸甲磨损", MixedLayerParticipation);
            suite.Case("盾牌覆盖实际可攻击的每个部位", ShieldCoversEachPart);
            suite.Case("混合伤害：各分量先取整，盾和甲各扣一次基础磨损",
                c => MixedWear(c, strength: 10, intelligence: 10, weaponBonus: 1, expectedWear: 3));
            suite.Case("混合伤害：双修 25 点在分项取整后合并增幅",
                c => MixedWear(c, strength: 25, intelligence: 25, weaponBonus: -4, expectedWear: 4));
            suite.Case("混合伤害：双修 30 点达到三倍，额外磨损只作用于胸甲",
                c => MixedWear(c, strength: 30, intelligence: 30, weaponBonus: -4, expectedWear: 7));
            suite.Case("破甲成长：19/20 点的基础档与单修对应分量",
                c => CheckArmorBreak(c, strength: 19, intelligence: 20, physicalBase: 10, magicBase: 9, expectedPhysical: 4, expectedMagic: 4));
            suite.Case("力量 30、智力 20：只增加物理磨损",
                c => CheckArmorBreak(c, strength: 30, intelligence: 20, physicalBase: 9, magicBase: 9, expectedPhysical: 7, expectedMagic: 4));
            suite.Case("力量 20、智力 30：只增加法术磨损",
                c => CheckArmorBreak(c, strength: 20, intelligence: 30, physicalBase: 9, magicBase: 4, expectedPhysical: 4, expectedMagic: 7));
            suite.Case("盾和甲跨 50%、25% 与零耐久：变化从下一击生效", WearTierBoundaries);
            suite.Case("降档的正抗性至少仍抵挡一点", MinimumRemainingResistance);
        }

        private static void FullShieldBlock(BattleRegressionCase c)
        {
            var defender = c.Character("持盾守卫", constitution: 0);
            var shield = c.Shield(physical: 3);
            var chest = c.Armor(ArmorSlot.Torso, physical: 4);
            var result = UseFixed(c, defender, shield, chest, BattleActionKind.PhysicalDamage, 2);
            var protection = result.AttackImpact.Protection.Value;

            c.Equal(2, protection.Shield.PhysicalBlocked, "盾挡住全部伤害");
            c.Equal(99, shield.Durability.Current, "盾磨损一点");
            c.Equal(0, protection.Armor.PhysicalBlocked, "胸甲未参与拦截");
            c.Equal(100, chest.Durability.Current, "胸甲保持耐久");
            c.Equal(0, protection.SelfDefenseApplied, "零余伤不触发负物防增伤");
            c.Equal(0, result.HealthDelta, "守卫没有实伤");
            c.Equal(0, c.Injury(defender, BodyPart.Torso).InjuryProgress, "躯干部位无伤势");
        }

        private static void FullArmorBlock(BattleRegressionCase c)
        {
            var defender = c.Character("守卫");
            var chest = c.Armor(ArmorSlot.Torso, physical: 5);
            var result = UseFixed(c, defender, null, chest, BattleActionKind.PhysicalDamage, 2);

            c.Equal(2, result.AttackImpact.Protection.Value.Armor.PhysicalBlocked, "胸甲挡住全部伤害");
            c.Equal(99, chest.Durability.Current, "2 ÷ 5 向下取整为零，仍扣基础磨损 1");
            c.Equal(0, result.HealthDelta, "全挡时生命无变化");
            c.Equal(0, c.Injury(defender, BodyPart.Torso).InjuryProgress, "全挡时没有伤势");
        }

        private static void MissingResistance(BattleRegressionCase c)
        {
            var defender = c.Character("守卫", willpower: 14);
            var shield = c.Shield(physical: 3);
            var chest = c.Armor(ArmorSlot.Torso, physical: 4);
            var result = UseFixed(c, defender, shield, chest, BattleActionKind.MagicDamage, 4);
            var protection = result.AttackImpact.Protection.Value;

            c.Equal(0, protection.Shield.MagicBlocked, "盾无法抵抗没有对应抗性的伤害");
            c.Equal(0, protection.Armor.MagicBlocked, "胸甲无法抵抗没有对应抗性的伤害");
            c.Equal(100, shield.Durability.Current, "盾未磨损");
            c.Equal(100, chest.Durability.Current, "胸甲未磨损");
            c.Equal(1, protection.MagicResistanceApplied, "只由守卫自身法防抵消一点");
            c.Equal(-3, result.HealthDelta, "实际扣血三点");
            c.Equal(3, c.Injury(defender, BodyPart.Torso).InjuryProgress, "伤势只记录实际失血");
        }

        private static void ShieldCoversEachPart(BattleRegressionCase c)
        {
            var attacker = c.Character("冒险者");
            var defender = c.Character("带尾守卫", hasTail: true);
            var shield = c.Shield(physical: 2);
            var chest = c.Armor(ArmorSlot.Torso, physical: 3);
            var action = c.Action("shield-coverage", BattleActionKind.PhysicalDamage, 6);
            c.Prepare(attacker, action);
            c.Start(1, new BattleParticipant(attacker, "party", actions: new[] { action }),
                BattleParticipant.ForScriptedLoadout(defender, "guard", protection: new BattleProtection(shield, new[] { chest })));

            var parts = new[] { BodyPart.Head, BodyPart.Torso, BodyPart.Hands, BodyPart.Feet, BodyPart.Tail };
            foreach (var part in parts)
            {
                c.AdvanceTo(attacker);
                var impact = c.Use(attacker, defender, action, part).AttackImpact;
                c.Equal(shield.InstanceId, impact.Protection.Value.Shield.ItemId, $"{part} 共用同一件盾");
                c.Equal(2, impact.Protection.Value.Shield.PhysicalBlocked, $"{part} 盾挡物理伤害");
                long expectedInjury = part == BodyPart.Torso ? 1 : 4;
                c.Equal(expectedInjury, impact.InjuryApplied, $"{part} 只读取该部位护甲");
            }
            c.Equal(95, shield.Durability.Current, "五个部位各命中一次，盾磨损五点");
            c.Equal(98, chest.Durability.Current, "只有躯干命中磨损胸甲");
        }

        private static void MixedLayerParticipation(BattleRegressionCase c)
        {
            var attacker = c.Character("冒险者");
            var defender = c.Character("守卫", willpower: 14);
            var shield = c.Shield(physical: 7);
            var chest = c.Armor(ArmorSlot.Torso, physical: 4, magic: 3);
            c.Start(1, BattleParticipant.ForScriptedLoadout(attacker, "party", weapon: c.Weapon(bonus: 1), normalAttackMagicBonus: 7),
                BattleParticipant.ForScriptedLoadout(defender, "guard", protection: new BattleProtection(shield, new[] { chest })));

            c.AdvanceTo(attacker);
            var attack = c.Attack(attacker, defender);
            var protection = attack.Protection.Value;
            c.Equal(7, protection.Shield.PhysicalBlocked, "物理分量被盾全挡");
            c.Equal(0, protection.Shield.MagicBlocked, "法术分量绕过无对应抗性的盾");
            c.Equal(0, protection.Armor.PhysicalBlocked, "没有物理余伤交给胸甲");
            c.Equal(3, protection.Armor.MagicBlocked, "胸甲只挡法术分量");
            c.Equal(99, shield.Durability.Current, "盾只记基础磨损");
            c.Equal(97, chest.Durability.Current, "只有法术分量产生额外磨损");
            c.Equal(0, protection.PhysicalDamageAfterDefense, "没有物理实伤");
            c.Equal(3, protection.MagicDamageAfterDefense, "法术余伤扣除自带的一点法抗");
            c.Equal(3L, attack.InjuryApplied, "只累计法术实伤");
        }

        private static void MixedWear(BattleRegressionCase c, int strength, int intelligence, int weaponBonus, int expectedWear)
        {
            var attacker = c.Character("混合攻击者", strength: strength, intelligence: intelligence);
            var defender = c.Character("持盾守卫");
            var shield = c.Shield(physical: 1, magic: 1);
            var chest = c.Armor(ArmorSlot.Torso, physical: 4, magic: 4);
            c.Start(1, BattleParticipant.ForScriptedLoadout(attacker, "party", weapon: c.Weapon(bonus: weaponBonus), normalAttackMagicBonus: 7),
                BattleParticipant.ForScriptedLoadout(defender, "guard", protection: new BattleProtection(shield, new[] { chest })));

            c.AdvanceTo(attacker);
            var attack = c.Attack(attacker, defender);
            c.Equal(7, attack.PhysicalRawDamage, "固定骰的物理原伤");
            c.Equal(7, attack.MagicRawDamage, "附加魔法原伤");
            var protection = attack.Protection.Value;
            c.Equal(1, protection.Shield.PhysicalBlocked, "盾抵挡物理分量");
            c.Equal(1, protection.Shield.MagicBlocked, "盾抵挡魔法分量");
            c.Equal(99, shield.Durability.Current, "同一击的两类分量共用一点盾磨损");
            c.Equal(0, protection.Shield.ArmorBreakExtraWear, "盾没有破甲额外磨损");
            c.Equal(100 - expectedWear, chest.Durability.Current, "先分项向下取整，再算破甲倍率和基础磨损");
            c.Equal(expectedWear - 3, protection.Armor.ArmorBreakExtraWear, "破甲额外磨损");
            c.Equal(2, protection.PhysicalDamageAfterDefense, "盾和胸甲之后的物理伤害");
            c.Equal(2, protection.MagicDamageAfterDefense, "盾和胸甲之后的魔法伤害");
            c.Equal(26, defender.CurrentHitPoints, "两类伤害合计四点");
            c.Equal(4, c.Injury(defender, BodyPart.Torso).InjuryProgress, "同一击记一次合计伤势");
            c.Note($"原伤物理 7、法术 7，盾磨损 1，胸甲磨损 {expectedWear}，实际扣血 4。");
        }

        private static void CheckArmorBreak(BattleRegressionCase c, int strength, int intelligence, int physicalBase,
            int magicBase, int expectedPhysical, int expectedMagic)
        {
            var attacker = c.Character("冒险者", strength: strength, intelligence: intelligence);
            var defender = c.Character("持盾守卫");
            var shield = c.Shield(physical: 2, magic: 2);
            var chest = c.Armor(ArmorSlot.Torso, physical: 4, magic: 4);
            var physical = c.Action("physical-wear", BattleActionKind.PhysicalDamage, physicalBase);
            var magic = c.Action("magic-wear", BattleActionKind.MagicDamage, magicBase);
            c.Prepare(attacker, physical, magic);
            c.Start(1, new BattleParticipant(attacker, "party", actions: new[] { physical, magic }),
                BattleParticipant.ForScriptedLoadout(defender, "guard", protection: new BattleProtection(shield, new[] { chest })));

            c.AdvanceTo(attacker);
            var physicalHit = c.Use(attacker, defender, physical).AttackImpact.Protection.Value;
            c.AdvanceTo(attacker);
            var magicHit = c.Use(attacker, defender, magic).AttackImpact.Protection.Value;
            c.Equal(8, physicalHit.PhysicalDamageAfterDefense, "物理原伤 14 先过盾 2 再过甲 4");
            c.Equal(8, magicHit.MagicDamageAfterDefense, "魔法原伤 14 先过盾 2 再过甲 4");
            c.Equal(expectedPhysical, physicalHit.Armor.DurabilityBefore - physicalHit.Armor.DurabilityAfter, "本次物理磨损");
            c.Equal(expectedMagic, magicHit.Armor.DurabilityBefore - magicHit.Armor.DurabilityAfter, "本次魔法磨损");
            c.Equal(98, shield.Durability.Current, "只给盾记两次基础磨损");
        }

        private static void WearTierBoundaries(BattleRegressionCase c)
        {
            var attacker = c.Character("冒险者");
            var defender = c.Character("持盾守卫");
            var shield = c.Shield(physical: 4, durability: 4);
            var chest = c.Armor(ArmorSlot.Torso, physical: 4, durability: 4);
            var action = c.Action("wear-tier", BattleActionKind.PhysicalDamage, 6);
            c.Prepare(attacker, action);
            c.Start(1, new BattleParticipant(attacker, "party", actions: new[] { action }),
                BattleParticipant.ForScriptedLoadout(defender, "guard", protection: new BattleProtection(shield, new[] { chest })));

            var expectedTiers = new[] { 100, 100, 75, 50, 0, 0 };
            var expectedShieldBlocks = new[] { 4, 4, 3, 2, 0 };
            var expectedArmorBlocks = new[] { 2, 2, 3, 2, 0 };
            var expectedDamage = new[] { 0, 0, 0, 2, 6 };
            for (int i = 0; i < expectedShieldBlocks.Length; i++)
            {
                c.AdvanceTo(attacker);
                var result = c.Use(attacker, defender, action);
                var protection = result.AttackImpact.Protection.Value;
                c.Equal(expectedTiers[i], protection.Shield.ProtectionPercentBefore, $"第 {i + 1} 击按受击前盾档减伤");
                c.Equal(expectedTiers[i + 1], protection.Shield.ProtectionPercentAfter, $"第 {i + 1} 击结算后的盾档");
                c.Equal(expectedTiers[i], protection.Armor.ProtectionPercentBefore, $"第 {i + 1} 击按受击前甲档减伤");
                c.Equal(expectedTiers[i + 1], protection.Armor.ProtectionPercentAfter, $"第 {i + 1} 击结算后的甲档");
                c.Equal(expectedShieldBlocks[i], protection.Shield.PhysicalBlocked, $"第 {i + 1} 击盾抵挡量");
                c.Equal(expectedArmorBlocks[i], protection.Armor.PhysicalBlocked, $"第 {i + 1} 击甲抵挡量");
                c.Equal(-expectedDamage[i], result.HealthDelta, $"第 {i + 1} 击实际生命变化");
            }
            c.Equal(0, shield.Durability.Current, "盾耐久最低为零");
            c.Equal(0, chest.Durability.Current, "胸甲耐久最低为零");
            c.Equal(8, c.Injury(defender, BodyPart.Torso).InjuryProgress, "只有最后两击的实伤计入伤势");
            c.Note("盾甲在跨档当击沿用原档。连续五击的实际扣血为 0、0、0、2、6。");
        }

        private static void MinimumRemainingResistance(BattleRegressionCase c)
        {
            var attacker = c.Character("冒险者");
            var defender = c.Character("守卫");
            var chest = c.Armor(ArmorSlot.Torso, physical: 1, durability: 4);
            var action = c.Action("low-resistance", BattleActionKind.PhysicalDamage, 2);
            c.Prepare(attacker, action);
            c.Start(1, new BattleParticipant(attacker, "party", actions: new[] { action }),
                BattleParticipant.ForScriptedLoadout(defender, "guard", protection: new BattleProtection(armor: new[] { chest })));

            c.AdvanceTo(attacker);
            c.Use(attacker, defender, action);
            c.AdvanceTo(attacker);
            var atQuarter = c.Use(attacker, defender, action).AttackImpact.Protection.Value;
            c.Equal(50, atQuarter.Armor.ProtectionPercentBefore, "这一击以 25% 耐久进入 50% 防护档");
            c.Equal(1, atQuarter.Armor.PhysicalBlocked, "完好时一点抗性降档后仍保留一点");
            c.Equal(0, chest.Durability.Current, "本次磨损后胸甲损毁");
            c.AdvanceTo(attacker);
            var broken = c.Use(attacker, defender, action).AttackImpact.Protection.Value;
            c.Equal(chest.InstanceId, broken.Armor.ItemId, "回执仍可识别损毁装备");
            c.Equal(0, broken.Armor.PhysicalBlocked, "装备损毁后不再挡伤");
        }

        private static BattleActionResult UseFixed(BattleRegressionCase c, CharacterDetails defender, ShieldItemDetails shield,
            ArmorItemDetails chest, BattleActionKind kind, int amount)
        {
            var attacker = c.Character("冒险者");
            var action = c.Action("fixed-hit", kind, amount);
            c.Prepare(attacker, action);
            c.Start(1, new BattleParticipant(attacker, "party", actions: new[] { action }),
                BattleParticipant.ForScriptedLoadout(defender, "guard", protection: new BattleProtection(shield, new[] { chest })));
            c.AdvanceTo(attacker);
            return c.Use(attacker, defender, action);
        }
    }
}
