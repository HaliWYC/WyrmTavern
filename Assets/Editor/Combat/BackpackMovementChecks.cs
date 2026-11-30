using UnityEditor;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.Combat.Editor
{
    internal static class BackpackMovementChecks
    {
        internal static void Run(BattleRegressionSuite suite)
        {
            suite.Case("猎人负重按克跨档", c => CheckThresholds(c, 10, 30000));
            suite.Case("守卫负重按克跨档", c => CheckThresholds(c, 14, 36000));
            suite.Case("背包旋转和放置失败保留原位", CheckPlacement);
            suite.Case("双手装备移入移出背包只计一次重量", CheckEquipmentWeight);
            suite.Case("渡口独自开局也能拾取战利品", CheckSoloLoadout);
        }

        private static void CheckSoloLoadout(BattleRegressionCase c)
        {
            var loadout = AssetDatabase.LoadAssetAtPath<ExpeditionLoadoutDataSO>(
                "Assets/GameData/Character/FerryTavern/FerryExpeditionLoadout.asset");
            c.Expect(loadout != null, "渡口背包配置可读取");
            var player = c.Character("酒馆老板");
            var session = loadout.CreateSession(player);
            c.Equal(1, session.Members.Count, "开局只创建玩家");
            c.Equal(player, session.Members[0].Character, "背包持有人沿用玩家实物");
            int available = session.Loot.Count;
            c.Expect(available > 0, "单人开局有可装入的战利品");
            var item = session.Loot[0];
            c.Expect(session.TryTake(player, item), "玩家可以拾取战利品");
            c.Equal(available - 1, session.Loot.Count, "成功拾取只扣一件战利品");
            c.Equal(item, player.Backpack.Entries[0].Item, "拾取的物品进入玩家自己的背包");
        }

        private static void CheckThresholds(BattleRegressionCase c, int constitution, int capacity)
        {
            var actor = c.Character("负重试装", constitution: constitution);
            c.Equal((long)capacity, actor.NormalCarryWeightGrams, "正常负重");
            c.Equal(4, actor.MovementCellsPerTurn, "出发时每回合移动");
            var samples = new (int total, int movement)[]
            {
                (capacity, 4), (capacity + 1, 3),
                (capacity * 115 / 100, 3), (capacity * 115 / 100 + 1, 2),
                (capacity * 130 / 100, 2), (capacity * 130 / 100 + 1, 1),
                (capacity * 150 / 100 - 1, 1), (capacity * 150 / 100, 0),
                (capacity * 2, 0)
            };
            foreach (var (total, movement) in samples)
            {
                int addition = total - (int)actor.CarriedWeightGrams;
                var loot = c.Definition<OreDefinitionDataSO>(("weightGrams", addition)).CreateItem();
                c.Expect(actor.Backpack.TryAdd(loot), $"放入 {addition} 克战利品");
                c.Equal((long)total, actor.CarriedWeightGrams, "更新总重量");
                c.Equal(movement, actor.MovementCellsPerTurn, $"总重 {total} 克时的每回合移动");
            }
        }

        private static void CheckPlacement(BattleRegressionCase c)
        {
            var actor = c.Character("背包摆放");
            var definition = c.Definition<IntermediateMaterialDefinitionDataSO>(
                ("gridSize.x", 2), ("gridSize.y", 1), ("weightGrams", 3000));
            var a = definition.CreateItem();
            var b = definition.CreateItem();
            var edge = new Vector2Int(7, 4);
            var pack = actor.Backpack;
            c.Expect(!pack.TryPlace(a, edge), "未旋转时超出右边界");
            c.Expect(pack.TryPlace(a, edge, 1, true), "镜像后竖放贴住右下角");
            c.Expect(!pack.TryPlace(b, new Vector2Int(6, 5)), "第二件不能覆盖第一件");
            c.Expect(!pack.TryPlace(a, new Vector2Int(7, 5), 1, false), "临时翻回后移动越界撤销");
            c.Equal(edge, pack.Entries[0].Cell, "保留原格");
            c.Equal(1, pack.Entries[0].QuarterTurns, "保留方向");
            c.Expect(pack.Entries[0].Flipped, "未落位的翻转不会覆盖原有朝向");
            c.Expect(pack.TryPlace(a, Vector2Int.zero), "同一物件可以在包内挪动");
            c.Expect(pack.Entries[0].Flipped, "只移动时保留镜像");
            c.Expect(pack.TryPlace(a, Vector2Int.zero, 0, false) && !pack.Entries[0].Flipped, "可再次翻回");
            c.Equal(1, pack.Entries.Count, "挪动物件后数量");
            c.Equal(4000L, actor.CarriedWeightGrams, "挪动物件后重量");
        }

        private static void CheckEquipmentWeight(BattleRegressionCase c)
        {
            var actor = c.Character("大剑试装");
            var greatsword = (WeaponItemDetails)c.Definition<WeaponDefinitionDataSO>(
                ("weightGrams", 2500), ("gripModes", (int)WeaponGrip.TwoHanded)).CreateItem();
            c.Expect(actor.Equipment.TryEquip(CharacterEquipmentSlot.MainHand, greatsword), "装备双手剑");
            c.Equal(3500L, actor.CarriedWeightGrams, "两手持剑计一件");
            c.Expect(actor.Backpack.TryAdd(greatsword), "剑从装备栏收入背包");
            c.Expect(actor.Equipment.MainHandWeapon == null && actor.Backpack.Entries.Count == 1, "原装备位腾空");
            c.Expect(actor.Equipment.TryEquip(CharacterEquipmentSlot.MainHand, greatsword), "从包中重新装备");
            c.Equal(0, actor.Backpack.Entries.Count, "腾空包格");
            c.Equal(3500L, actor.CarriedWeightGrams, "穿戴前后重量一致");

            var bundle = c.Definition<IntermediateMaterialDefinitionDataSO>(
                ("gridSize.x", 6), ("gridSize.y", 8), ("weightGrams", 400)).CreateItem();
            c.Expect(actor.Backpack.TryPlace(bundle, Vector2Int.zero, 1, true), "横放镜像包裹填满全部格子");
            c.Expect(!actor.Backpack.TryAdd(greatsword) && actor.Equipment.MainHandWeapon == greatsword,
                "满包时收剑失败，原剑仍在手中");
            var restored = JsonUtility.FromJson<CharacterDetails>(JsonUtility.ToJson(actor));
            var entry = restored.Backpack.Entries[0];
            c.Equal(bundle.InstanceId, entry.Item.InstanceId, "读档保留包裹唯一编号");
            c.Equal(1, entry.QuarterTurns, "读档保留包裹方向");
            c.Expect(entry.Flipped, "读档保留包裹镜像");
            c.Equal(new RectInt(0, 0, 8, 6), entry.Cells, "读档保留包裹在背包的位置");
            c.Equal(3900L, restored.CarriedWeightGrams, "读档后装备、包内物品和空包统一计重");
            var restoredSword = restored.Equipment.MainHandWeapon;
            c.Expect(restoredSword != null && restoredSword.InstanceId == greatsword.InstanceId &&
                restored.Backpack.TryRemove(entry.Item) && restored.Backpack.TryAdd(restoredSword) &&
                restored.Equipment.MainHandWeapon == null, "读档后背包和穿戴仍可转移同一件大剑");
        }
    }
}
