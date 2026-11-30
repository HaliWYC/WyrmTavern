using System.Linq;
using AssetDatabase = UnityEditor.AssetDatabase;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;
using Slot = WyrmTavern.Characters.CharacterEquipmentSlot;

namespace WyrmTavern.Combat.Editor
{
    internal static class BackpackEquipmentChecks
    {
        internal static void Run(BattleRegressionSuite suite)
        {
            suite.Case("背包穿戴、定点卸下与错误落点", EquipAndRemove);
            suite.Case("从装备栏向背包中的同部位装备交换", SwapIntoPack);
            suite.Case("正反交换都检查完整形状与剩余空间", SwapWithFragmentedSpace);
            suite.Case("双手装备的两件替换品同时入包", TwoHandedSwap);
            suite.Case("渡口守卫剑盾换猎弓的占格与盾牌减伤", FerryGuardBowSwap);
            suite.Case("长短弓共用左手，箭袋独立穿换和计重", BowAndQuiver);
            suite.Case("小箭袋替换大箭袋的背包空间预检", QuiverSwapSpace);
            suite.Case("旧双手猎弓读档后释放右手", LoadLegacyBow);
            suite.Case("参战时不能通过拖放改换装备", LockedLoadout);
            suite.Case("穿换胸甲与卸下后同一箭分别结算盾、甲与体魄", FightBeforeAndAfterRemoval);
        }

        private static ArmorItemDetails Chest(BattleRegressionCase c, int width, int height, int defense, int grams, int magic = 0) =>
            (ArmorItemDetails)c.Definition<ArmorDefinitionDataSO>(
                ("equipSlot", (int)ArmorSlot.Torso), ("gridSize.x", width), ("gridSize.y", height),
                ("protection.physicalResistance", defense), ("protection.magicResistance", magic), ("weightGrams", grams)).CreateItem();

        private static ItemDetails Block(BattleRegressionCase c, int width, int height) =>
            c.Definition<OreDefinitionDataSO>(("gridSize.x", width), ("gridSize.y", height)).CreateItem();

        private static ItemDetails FerryItem(string path) => AssetDatabase.LoadAssetAtPath<ItemDefinitionDataSO>(
            $"Assets/GameData/Item/{path}.asset").CreateItem();

        private static void EquipAndRemove(BattleRegressionCase c)
        {
            var actor = c.Character("猎人");
            var pack = actor.Backpack;
            var gear = actor.Equipment;
            var jerkin = Chest(c, 4, 5, 3, 5000);
            var cell = new Vector2Int(2, 1);
            c.Expect(!gear.TryEquipFromBackpack(Slot.Torso, jerkin), "尚未属于该背包的装备不能被取走");
            c.Expect(pack.TryPlace(jerkin, cell, 1, true), "将皮甲横放在背包中");
            c.Expect(!gear.CanEquipFromBackpack(Slot.Head, jerkin) && !gear.TryEquipFromBackpack(Slot.Head, jerkin),
                "胸甲不能穿在头部");
            var original = pack.Entries.Single();
            c.Expect(gear.CanEquipFromBackpack(Slot.Torso, jerkin) && gear.IsEmpty &&
                original.Item == jerkin && original.Cell == cell && original.QuarterTurns == 1 && original.Flipped,
                "检查可穿戴时保留实物、位置及朝向");
            c.Expect(gear.TryEquipFromBackpack(Slot.Torso, jerkin), "穿入空胸甲位");
            c.Expect(gear.GetArmor().Single() == jerkin && pack.Entries.Count == 0, "穿上原物并腾出所有包格");
            c.Equal(3, gear.GetArmor().Single().CurrentProtection.PhysicalResistance, "穿上皮甲提供三点胸部物防");
            c.Equal(6000L, actor.CarriedWeightGrams, "空包和皮甲各计重一次");
            c.Expect(!gear.TryMoveToBackpack(Slot.Torso, jerkin, new Vector2Int(4, 3), 1, false),
                "卸下时目标越界，不能擅自在别处放下");
            c.Expect(gear.CanMoveToBackpack(Slot.Torso, jerkin, cell, 1, true) && gear.GetItem(Slot.Torso) == jerkin,
                "预检定点卸下仍保留原穿戴");
            c.Expect(gear.TryMoveToBackpack(Slot.Torso, jerkin, cell, 1, true), "按玩家选择的位置、旋转和翻转卸下");
            var entry = pack.Entries.Single();
            c.Expect(entry.Item == jerkin && entry.Cells == new RectInt(2, 1, 5, 4) && entry.Flipped,
                "同一件皮甲存入指定的 5×4 区域");
            c.Expect(gear.IsEmpty && actor.CarriedWeightGrams == 6000, "卸下后清除防具来源且不误减携带重量");
        }

        private static void SwapIntoPack(BattleRegressionCase c)
        {
            var actor = c.Character("守卫");
            var pack = actor.Backpack;
            var gear = actor.Equipment;
            var oldChest = Chest(c, 2, 3, 3, 3000);
            var newChest = Chest(c, 2, 2, 8, 7000, magic: 4);
            JsonUtility.FromJsonOverwrite("{\"current\":50}", newChest.Durability);
            var helm = c.Armor(ArmorSlot.Head, 4);
            var stone = Block(c, 1, 1);
            var cell = new Vector2Int(1, 2);
            c.Expect(gear.TryEquip(Slot.Torso, oldChest) && pack.TryPlace(newChest, cell) &&
                pack.TryPlace(helm, new Vector2Int(7, 5)) && pack.TryPlace(stone, Vector2Int.zero), "准备换装");
            c.Expect(!gear.TryMoveToBackpack(Slot.Torso, oldChest, Vector2Int.zero, 0, false, stone),
                "不能把胸甲与矿石互换");
            c.Expect(!gear.TryMoveToBackpack(Slot.Torso, oldChest, new Vector2Int(7, 5), 0, false, helm),
                "不能把胸甲与头盔互换");
            c.Expect(gear.CanMoveToBackpack(Slot.Torso, oldChest, cell, 1, true, newChest) &&
                gear.GetItem(Slot.Torso) == oldChest && pack.Entries.Count == 3, "反向交换的预检不改穿戴");
            c.Expect(gear.TryMoveToBackpack(Slot.Torso, oldChest, cell, 1, true, newChest), "落在新胸甲上交换");
            var returned = pack.Entries.Single(entry => entry.Item == oldChest);
            c.Expect(returned.Cells == new RectInt(1, 2, 3, 2) && returned.Flipped, "换下的原件按拖动朝向落位");
            c.Expect(gear.GetArmor().Single() == newChest && pack.Entries.All(e => e.Item != newChest) &&
                pack.Entries.Count == 3, "新护甲只占穿戴位");
            var protection = gear.GetArmor().Single().CurrentProtection;
            c.Equal(6, protection.PhysicalResistance, "半耐久的新胸甲实际物防为六");
            c.Equal(3, protection.MagicResistance, "半耐久的新胸甲实际魔抗为三");
            c.Equal(50, newChest.Durability.Current, "换装不会修复护甲");
            c.Equal(11000L, actor.CarriedWeightGrams, "交换前后总重相同");
            c.Expect(!gear.TryMoveToBackpack(Slot.Torso, oldChest, cell, 1, true, newChest),
                "过期的拖放不能重复执行");
        }

        private static void SwapWithFragmentedSpace(BattleRegressionCase c)
        {
            var actor = c.Character("铁匠");
            var pack = actor.Backpack;
            var gear = actor.Equipment;
            var oldChest = Chest(c, 2, 2, 8, 7000);
            var newChest = Chest(c, 1, 1, 3, 3000);
            var nearCorner = new Vector2Int(6, 5);
            c.Expect(gear.TryEquip(Slot.Torso, oldChest) && pack.TryPlace(newChest, nearCorner, 3, true), "准备穿换");
            for (int x = 1; x < CharacterBackpack.Columns; x += 2)
                c.Expect(pack.TryPlace(Block(c, 1, 6), new Vector2Int(x, 0)), "隔列占满背包");
            // There are 24 available cells after the incoming item leaves, but no 2×2 rectangle.
            string before = JsonUtility.ToJson(actor);
            c.Expect(!gear.CanEquipFromBackpack(Slot.Torso, newChest) && !gear.TryEquipFromBackpack(Slot.Torso, newChest),
                "剩余面积充足但形状不足时拒绝从包中换装");
            c.Expect(!gear.CanMoveToBackpack(Slot.Torso, oldChest, nearCorner, 0, false, newChest) &&
                !gear.TryMoveToBackpack(Slot.Torso, oldChest, nearCorner, 0, false, newChest), "反向交换也拒绝相同背包形状");
            c.Equal(before, JsonUtility.ToJson(actor), "失败保留全部实物编号、位置、方向与穿戴");
            var divider = pack.Entries.Single(e => e.Cell == new Vector2Int(1, 0)).Item;
            c.Expect(pack.TryRemove(divider) && gear.TryEquipFromBackpack(Slot.Torso, newChest), "腾出连续位置后原操作成功");
            var returned = pack.Entries.Single(e => e.Item == oldChest);
            c.Expect(returned.Cells.xMax <= 3 && returned.Cells.size == new Vector2Int(2, 2) &&
                gear.GetItem(Slot.Torso) == newChest, "原位置太小时在其他空位找到完整的 2×2 区域");
        }

        private static void TwoHandedSwap(BattleRegressionCase c)
        {
            var actor = c.Character("双手试装");
            var pack = actor.Backpack;
            var gear = actor.Equipment;
            var sword = c.Weapon();
            var shield = (ShieldItemDetails)c.Definition<ShieldDefinitionDataSO>(
                ("protection.physicalResistance", 4), ("gridSize.x", 1), ("gridSize.y", 2)).CreateItem();
            var greatsword = (WeaponItemDetails)c.Definition<WeaponDefinitionDataSO>(
                ("gripModes", (int)WeaponGrip.TwoHanded), ("gridSize.x", 2), ("gridSize.y", 1)).CreateItem();
            var lastCell = new Vector2Int(7, 5);
            var lastBlock = Block(c, 1, 1);
            c.Expect(gear.TryEquip(Slot.MainHand, sword) && gear.TryEquip(Slot.OffHand, shield), "左右手分别持剑与盾");
            c.Expect(pack.TryPlace(greatsword, Vector2Int.zero) && pack.TryPlace(Block(c, 6, 1), new Vector2Int(2, 0)) &&
                pack.TryPlace(Block(c, 8, 4), Vector2Int.up) && pack.TryPlace(Block(c, 7, 1), new Vector2Int(0, 5)) &&
                pack.TryPlace(lastBlock, lastCell), "填满其余包格，换上大剑时只能腾出横向两格");
            c.Expect(!gear.TryEquipFromBackpack(Slot.MainHand, greatsword) && gear.MainHandWeapon == sword &&
                gear.Shield == shield && pack.Entries.Any(e => e.Item == greatsword), "双手换装不允许只卸下一件");
            c.Expect(pack.TryRemove(lastBlock) && gear.TryEquipFromBackpack(Slot.MainHand, greatsword), "多出一格时同时收回剑与盾");
            c.Expect(gear.GetItem(Slot.MainHand) == greatsword && gear.GetItem(Slot.OffHand) == greatsword &&
                gear.EquippedItemIds.Count() == 1 && gear.Shield == null, "双手指向同一把大剑并清除原盾");
            var swordEntry = pack.Entries.Single(e => e.Item == sword);
            var shieldEntry = pack.Entries.Single(e => e.Item == shield);
            c.Expect(swordEntry.Cell == lastCell && shieldEntry.Cells == new RectInt(0, 0, 2, 1),
                "单格的剑放进角落，自动旋转盾牌占据唯一的连续两格");
            c.Expect(gear.TryMoveToBackpack(Slot.OffHand, greatsword, shieldEntry.Cell, 0, false, shield),
                "可以从双手武器的副手显示位与包中盾牌交换");
            c.Expect(gear.Shield == shield && gear.GetItem(Slot.MainHand) == null &&
                pack.Entries.Count(e => e.Item == greatsword) == 1 && pack.Entries.Count(e => e.Item == sword) == 1,
                "大剑只入包一次，另一只手腾空，原剑仍在包里");
            c.Equal(4, gear.Shield.CurrentProtection.PhysicalResistance, "副手恢复盾牌的四点全身物防");
        }

        private static void FerryGuardBowSwap(BattleRegressionCase c)
        {
            CharacterDetails Character(string name) => AssetDatabase.LoadAssetAtPath<CharacterDefinitionDataSO>(
                $"Assets/GameData/Character/FerryTavern/{name}.asset").CreateCharacter();

            var guard = Character("Guard");
            var hunter = Character("Hunter");
            var gear = guard.Equipment;
            var pack = guard.Backpack;
            var sword = (WeaponItemDetails)FerryItem("Equipment/GuardSword");
            var shield = (ShieldItemDetails)FerryItem("Equipment/GuardShield");
            var bow = (WeaponItemDetails)FerryItem("Equipment/HunterBow");
            var shootingBow = (WeaponItemDetails)FerryItem("Equipment/HunterBow");
            var chest = (ArmorItemDetails)FerryItem("Equipment/GuardCuirass");
            c.Expect(gear.TryEquip(Slot.MainHand, sword) && gear.TryEquip(Slot.OffHand, shield) &&
                gear.TryEquip(Slot.Torso, chest) && hunter.Equipment.TryEquip(Slot.OffHand, shootingBow), "用渡口角色和正式款式试装");
            HunterAttackExample.LoadQuiver(hunter, 2);

            var antler = FerryItem("Material/RedDeerAntler");
            c.Expect(pack.TryPlace(bow, Vector2Int.zero) && pack.TryPlace(antler, new Vector2Int(2, 0), 1) &&
                pack.TryPlace(FerryItem("Equipment/HunterJerkin"), new Vector2Int(4, 0)), "放入竖弓、转向鹿角和皮甲");
            foreach (var cell in new Vector2Int[] { new(2, 4), new(0, 5), new(2, 5), new(4, 5), new(6, 5) })
                c.Expect(pack.TryPlace(FerryItem("Material/OxKidney"), cell), "用牛肾填满下方空格");
            int UsedCells() => pack.Entries.Sum(entry => entry.Cells.width * entry.Cells.height);
            c.Equal(48, UsedCells(), "第一次换装只可能收进弓腾出的 2×5 区域");
            var snapshot = JsonUtility.ToJson(guard);
            c.Expect(!gear.CanEquipFromBackpack(Slot.OffHand, bow) && !gear.TryEquipFromBackpack(Slot.OffHand, bow),
                "弓原位放得下 1×5 佩剑，放不下 3×4 或 4×3 木盾");
            c.Expect(gear.GetItem(Slot.MainHand) == sword && gear.GetItem(Slot.OffHand) == shield &&
                pack.Entries.Single(entry => entry.Item == bow).Cells == new RectInt(0, 0, 2, 5), "失败后剑、盾、弓仍在原位");
            c.Expect(!gear.CanMoveToBackpack(Slot.OffHand, shield, Vector2Int.zero, 0, false, bow) &&
                !gear.TryMoveToBackpack(Slot.OffHand, shield, Vector2Int.zero, 0, false, bow),
                "反向将左手盾拖向包内弓也须完整收下剑盾");
            c.Equal(snapshot, JsonUtility.ToJson(guard), "正反向失败预览和提交均保持所有实物状态");

            NormalAttackResult Shoot()
            {
                c.Start(6, new BattleParticipant(hunter, "猎人"), new BattleParticipant(guard, "守卫"));
                c.AdvanceTo(hunter);
                var shot = c.Attack(hunter, guard, BodyPart.Torso);
                c.Manager.EndBattle();
                c.Expect(shot.Hit && shot.WeaponInstanceId == shootingBow.InstanceId, "同一猎人用原有猎弓射中守卫躯干");
                return shot;
            }
            var withShield = Shoot();
            var firstBlock = withShield.Protection.Value;
            c.Expect(firstBlock.Shield.ItemId == shield.InstanceId && firstBlock.Shield.PhysicalBlocked == 2 &&
                firstBlock.Shield.DurabilityAfter == firstBlock.Shield.DurabilityBefore - 1, "失败后原盾仍挡两点并磨损一次");
            c.Expect(pack.TryRemove(antler) && gear.CanEquipFromBackpack(Slot.OffHand, bow), "取出鹿角后预览接受剑盾同时入包");
            long weightBeforeSwap = guard.CarriedWeightGrams;
            c.Expect(gear.TryEquipFromBackpack(Slot.OffHand, bow), "腾出足够空间后将猎弓换入左手");
            c.Expect(gear.GetItem(Slot.MainHand) == null && gear.GetItem(Slot.OffHand) == bow &&
                gear.EquippedItemIds.Count(id => id == bow.InstanceId) == 1 && gear.Shield == null,
                "猎弓仅占左手，右手腾空，盾牌已脱离穿戴栏");
            var swordCells = pack.Entries.Single(entry => entry.Item == sword).Cells;
            var shieldCells = pack.Entries.Single(entry => entry.Item == shield).Cells;
            c.Expect(!swordCells.Overlaps(shieldCells) && pack.Entries.All(entry => entry.Item != bow),
                "原剑原盾分别占格，背包里没有第二把换上的弓");
            c.Equal(47, UsedCells(), "18 格退装空间容纳 5 格剑和 12 格盾，余下一格");
            c.Equal(weightBeforeSwap, guard.CarriedWeightGrams, "换装本身不增减随身重量");

            var withoutShield = Shoot();
            var secondBlock = withoutShield.Protection.Value;
            c.Expect(withShield.HitRoll == withoutShield.HitRoll && withShield.CriticalRoll == withoutShield.CriticalRoll &&
                withShield.DamageRolls.SequenceEqual(withoutShield.DamageRolls) && withShield.RawDamage == withoutShield.RawDamage,
                "前后射击的命中、暴击和伤害骰点相同");
            c.Expect(string.IsNullOrEmpty(secondBlock.Shield.ItemId) && secondBlock.Shield.PhysicalBlocked == 0 &&
                shield.Durability.Current == firstBlock.Shield.DurabilityAfter, "换弓后盾在包里，不再挡伤和磨损");
            c.Expect(firstBlock.Armor.ItemId == chest.InstanceId && secondBlock.Armor.ItemId == chest.InstanceId &&
                firstBlock.Armor.PhysicalBlocked == 5 && secondBlock.Armor.PhysicalBlocked == 5 &&
                firstBlock.PhysicalDefenseApplied == 1 && secondBlock.PhysicalDefenseApplied == 1, "两箭的胸甲与体魄减伤一致");
            int firstLoss = withShield.HitPointsBefore - withShield.HitPointsAfter;
            int secondLoss = withoutShield.HitPointsBefore - withoutShield.HitPointsAfter;
            c.Equal(firstLoss + 2, secondLoss, "换弓后同一箭多扣两点生命");
            c.Note($"原始物伤 {withShield.RawDamage}，持盾减伤 2、扣血 {firstLoss}；换弓后盾减伤 0、扣血 {secondLoss}。");
        }

        private static void BowAndQuiver(BattleRegressionCase c)
        {
            var hunter = c.Character("箭袋试装");
            var gear = hunter.Equipment;
            var pack = hunter.Backpack;
            var longbow = (WeaponItemDetails)FerryItem("Equipment/HunterBow");
            var shortbow = (WeaponItemDetails)FerryItem("Equipment/HunterShortbow");
            var quiver = (EquipmentItemDetails)FerryItem("Equipment/HunterQuiver");
            var shield = c.Shield(physical: 2);
            var sword = c.Weapon();

            c.Expect(longbow.WeaponDefinition.IsBow && shortbow.WeaponDefinition.IsBow &&
                quiver.Definition is QuiverDefinitionDataSO, "两种弓和独立箭袋款式可读取");
            c.Expect(!gear.TryEquip(Slot.MainHand, longbow) && !gear.TryEquip(Slot.MainHand, shortbow) &&
                !gear.TryEquip(Slot.OffHand, quiver), "左右手放反时拒绝穿戴");
            c.Expect(pack.TryAdd(quiver) && pack.TryAdd(longbow) && pack.TryAdd(shortbow), "三件装备分别入包");
            long weight = CharacterBackpack.EmptyWeightGrams + quiver.WeightGrams + longbow.WeightGrams + shortbow.WeightGrams;
            c.Equal(weight, hunter.CarriedWeightGrams, "独立按三件实物称重");
            c.Expect(gear.TryEquipFromBackpack(Slot.MainHand, quiver) && gear.GetItem(Slot.OffHand) == null &&
                gear.TryEquipFromBackpack(Slot.OffHand, longbow), "可以先装右手箭袋，再装左手长弓");
            c.Expect(gear.TryEquipFromBackpack(Slot.OffHand, shortbow) && gear.GetItem(Slot.MainHand) == quiver &&
                gear.GetItem(Slot.OffHand) == shortbow && pack.Entries.Single().Item == longbow,
                "长弓换短弓只收回原弓，右手仍是原箭袋");
            c.Equal(weight, hunter.CarriedWeightGrams, "连续换弓不重复计重");
            var rival = c.Character("对练");
            HunterAttackExample.LoadQuiver(hunter, 1);
            c.Start(6, new BattleParticipant(hunter, "猎人"), new BattleParticipant(rival, "对练"));
            c.AdvanceTo(hunter);
            c.Expect(!gear.TryUnequip(Slot.MainHand) &&
                c.Attack(hunter, rival).WeaponInstanceId == shortbow.InstanceId,
                "右手箭袋随角色入战锁定，普通攻击读取左手的短弓");
            c.Manager.EndBattle();

            c.Expect(pack.TryAdd(shield) && pack.TryAdd(sword), "右手禁配用的剑盾收入背包");
            var before = JsonUtility.ToJson(hunter);
            c.Expect(!gear.TryEquipFromBackpack(Slot.MainHand, shield) && !gear.TryEquipFromBackpack(Slot.MainHand, sword) &&
                !gear.TryMoveToBackpack(Slot.MainHand, quiver, Vector2Int.zero, 0, false, shield),
                "左手持弓时从任一方向都不能把右手的箭袋换成盾或剑");
            c.Equal(before, JsonUtility.ToJson(hunter), "被拒绝的换装不改变背包与穿戴");

            var restored = JsonUtility.FromJson<CharacterDetails>(before);
            c.Expect(restored.Equipment.IsValid && restored.Equipment.GetItem(Slot.MainHand).InstanceId == quiver.InstanceId &&
                restored.Equipment.GetItem(Slot.OffHand).InstanceId == shortbow.InstanceId &&
                restored.CarriedWeightGrams == hunter.CarriedWeightGrams, "读档保留右手箭袋、左手弓、编号与重量");
            c.Expect(pack.TryRemove(shield) && pack.TryRemove(sword) && pack.TryRemove(longbow), "腾出独立卸装空间");
            c.Expect(gear.TryMoveToBackpack(Slot.MainHand, quiver, Vector2Int.zero, 1, true) &&
                gear.GetItem(Slot.OffHand) == shortbow && gear.GetItem(Slot.MainHand) == null &&
                !gear.TryEquip(Slot.MainHand, shield), "单独卸下箭袋后右手空着，仍然不能加盾");
            var bagEntry = pack.Entries.Single();
            c.Expect(bagEntry.Item == quiver && bagEntry.Cells.size == quiver.GetOccupiedSize(1) && bagEntry.Flipped,
                "卸下的箭袋独立占据转向后的包格");
            c.Expect(gear.TryEquipFromBackpack(Slot.MainHand, quiver) &&
                gear.TryMoveToBackpack(Slot.OffHand, shortbow, Vector2Int.zero, 0, false) &&
                gear.GetItem(Slot.MainHand) == quiver && pack.Entries.Single().Item == shortbow,
                "单独卸弓时右手原箭袋仍然穿戴");
        }

        private static void QuiverSwapSpace(BattleRegressionCase c)
        {
            var hunter = c.Character("箭袋交换");
            var gear = hunter.Equipment;
            var pack = hunter.Backpack;
            var bow = (WeaponItemDetails)FerryItem("Equipment/HunterBow");
            var oldBag = (EquipmentItemDetails)c.Definition<QuiverDefinitionDataSO>(
                ("gridSize.x", 2), ("gridSize.y", 2)).CreateItem();
            var newBag = (EquipmentItemDetails)c.Definition<QuiverDefinitionDataSO>(
                ("gridSize.x", 1), ("gridSize.y", 1)).CreateItem();
            var blocker = Block(c, 7, 6);
            c.Expect(gear.TryEquip(Slot.OffHand, bow) && gear.TryEquip(Slot.MainHand, oldBag) &&
                pack.TryPlace(newBag, Vector2Int.zero, 0, true) && pack.TryPlace(blocker, Vector2Int.right),
                "包里留一列，让新箭袋能放、老箭袋放不下");
            string before = JsonUtility.ToJson(hunter);
            c.Expect(!gear.TryEquipFromBackpack(Slot.MainHand, newBag) &&
                !gear.TryMoveToBackpack(Slot.MainHand, oldBag, Vector2Int.zero, 0, false, newBag),
                "正向和反向交换都要满足旧箭袋 2×2 占格");
            c.Equal(before, JsonUtility.ToJson(hunter), "箭袋交换失败时保留佩弓与所有实物、朝向");
            c.Expect(pack.TryRemove(blocker) && gear.TryMoveToBackpack(Slot.MainHand, oldBag, Vector2Int.zero, 0, true, newBag) &&
                gear.GetItem(Slot.OffHand) == bow && gear.GetItem(Slot.MainHand) == newBag &&
                pack.Entries.Single().Item == oldBag && pack.Entries[0].Cells == new RectInt(0, 0, 2, 2), "腾出空间后仅交换两件箭袋");
        }

        private static void LoadLegacyBow(BattleRegressionCase c)
        {
            var hunter = c.Character("早期存档中的猎人");
            var bow = (WeaponItemDetails)FerryItem("Equipment/HunterBow");
            var quiver = (EquipmentItemDetails)FerryItem("Equipment/HunterQuiver");
            c.Expect(hunter.Equipment.TryEquip(Slot.OffHand, bow), "创建单弓无箭袋存档");
            string current = JsonUtility.ToJson(hunter);
            string legacy = current.Replace("\"slot\":1,\"twoHanded\":false", "\"slot\":0,\"twoHanded\":true");
            c.Expect(legacy != current, "构造旧格式的右手持双手弓记录");
            var restored = JsonUtility.FromJson<CharacterDetails>(legacy);
            c.Expect(restored.Equipment.IsValid && restored.Equipment.GetItem(Slot.OffHand)?.InstanceId == bow.InstanceId &&
                restored.Equipment.GetItem(Slot.MainHand) == null && restored.Equipment.TryEquip(Slot.MainHand, quiver),
                "同一实物可继续在左手使用，右手可装备新箭袋");
        }

        private static void LockedLoadout(BattleRegressionCase c)
        {
            var actor = c.Character("猎人");
            var oldChest = c.Armor(ArmorSlot.Torso, 3);
            var newChest = c.Armor(ArmorSlot.Torso, 6);
            var worn = actor.Equipment;
            c.Expect(worn.TryEquip(Slot.Torso, oldChest) && actor.Backpack.TryPlace(newChest, Vector2Int.zero), "准备战前穿戴");
            c.Start(1, new BattleParticipant(actor, "猎人"), new BattleParticipant(c.Character("守卫"), "守卫"));
            c.Expect(!worn.CanEquipFromBackpack(Slot.Torso, newChest) &&
                !worn.TryEquipFromBackpack(Slot.Torso, newChest), "参战锁定期间不能通过背包更换装备");
            c.Expect(!worn.TryMoveToBackpack(Slot.Torso, oldChest, Vector2Int.right, 0, false) &&
                !worn.TryMoveToBackpack(Slot.Torso, oldChest, Vector2Int.zero, 0, false, newChest), "也不能卸下或反向交换");
            c.Expect(worn.GetItem(Slot.Torso) == oldChest && actor.Backpack.Entries.Single().Item == newChest, "锁定期间所有实物仍在原处");
        }

        private static void FightBeforeAndAfterRemoval(BattleRegressionCase c)
        {
            var hunter = c.Character("猎人", strength: 16, perception: 20);
            var guard = c.Character("守卫", constitution: 14);
            var bow = c.Weapon(bonus: 1, category: WeaponCategory.Ranged, bowKind: BowKind.Longbow);
            c.Expect(hunter.Backpack.TryAdd(bow) && hunter.Equipment.TryEquipFromBackpack(Slot.OffHand, bow),
                "猎人从背包装备试射用弓");
            HunterAttackExample.LoadQuiver(hunter, 2);
            var shield = c.Shield(physical: 2);
            var oldChest = c.Armor(ArmorSlot.Torso, physical: 3);
            var cuirass = Chest(c, 2, 3, 8, 7000);
            JsonUtility.FromJsonOverwrite("{\"current\":50}", cuirass.Durability);
            c.Expect(guard.Equipment.TryEquip(Slot.OffHand, shield) && guard.Equipment.TryEquip(Slot.Torso, oldChest) &&
                guard.Backpack.TryAdd(cuirass) && guard.Equipment.TryEquipFromBackpack(Slot.Torso, cuirass),
                "守卫在持盾时将旧甲换成半耐久胸甲");

            NormalAttackResult Shoot()
            {
                c.Start(6, new BattleParticipant(hunter, "猎人"), new BattleParticipant(guard, "守卫"));
                c.AdvanceTo(hunter);
                var shot = c.Attack(hunter, guard);
                c.Manager.EndBattle();
                c.Expect(shot.Hit && shot.WeaponInstanceId == bow.InstanceId && shot.PhysicalRawDamage == 16,
                    "战斗中读取刚穿上的弓，躯干受同一支 16 点原始物伤的箭");
                return shot;
            }

            var armored = Shoot();
            var armoredBlock = armored.Protection.Value;
            c.Expect(armoredBlock.Armor.ItemId == cuirass.InstanceId && armoredBlock.Armor.PhysicalBlocked == 6,
                "替换上身的半耐久胸甲实际挡下六点");
            c.Equal(2, armoredBlock.Shield.PhysicalBlocked, "盾牌先挡两点");
            c.Equal(1, armoredBlock.PhysicalDefenseApplied, "体魄只在盾甲结算后抵消一点");
            c.Equal(7, armored.HitPointsBefore - guard.CurrentHitPoints, "着甲实际扣血 16 − 2 − 6 − 1");
            c.Equal(100, oldChest.Durability.Current, "先前换下的旧甲未在包内受击");
            int wearAfterHit = cuirass.Durability.Current;
            c.Expect(wearAfterHit < 50 && guard.Equipment.TryMoveToBackpack(Slot.Torso, cuirass, new Vector2Int(4, 0), 0, false),
                "将实际受过磨损的胸甲卸入背包");

            var unarmored = Shoot();
            var bareBlock = unarmored.Protection.Value;
            c.Expect(armored.HitRoll == unarmored.HitRoll && armored.DamageRolls.SequenceEqual(unarmored.DamageRolls),
                "两次实战的命中骰和伤害骰相同");
            c.Expect(string.IsNullOrEmpty(bareBlock.Armor.ItemId) && bareBlock.Armor.PhysicalBlocked == 0,
                "重新开战后躯干没有沿用上一场战斗的防具");
            c.Equal(2, bareBlock.Shield.PhysicalBlocked, "卸下胸甲后盾牌仍挡两点");
            c.Equal(1, bareBlock.PhysicalDefenseApplied, "卸下胸甲后仍只有一点体魄减伤");
            c.Equal(13, unarmored.HitPointsBefore - guard.CurrentHitPoints, "卸甲实际扣血 16 − 2 − 1");
            c.Equal(wearAfterHit, cuirass.Durability.Current, "第二支箭不会消耗背包内胸甲的耐久");
        }
    }
}
