using System.Linq;
using UnityEditor;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.Combat.Editor
{
    internal static class QuiverInventoryChecks
    {
        internal static void Register(BattleRegressionSuite suite)
        {
            suite.Case("普通箭与火焰箭归入装备弹药并保留旧款式引用", ArrowClassification);
            suite.Case("箭袋混装共用容量，实物与重量随存档保留", CapacityAndPersistence);
            suite.Case("包内箭袋退箭检查占格及持有人", UnloadFromPack);
        }

        private static T Definition<T>(string path) where T : ItemDefinitionDataSO =>
            AssetDatabase.LoadAssetAtPath<T>("Assets/GameData/Item/" + path + ".asset");

        private static void ArrowClassification(BattleRegressionCase c)
        {
            foreach (var (name, id) in new[] { ("OrdinaryArrow", "expedition.ordinary-arrow"), ("FireArrow", "expedition.fire-arrow") })
            {
                var definition = Definition<ArrowDefinitionDataSO>("Equipment/Ammunition/" + name);
                c.Expect(definition && definition.DefinitionId == id, "原有箭款在装备弹药目录下可读取");
                c.Expect(definition.Category == ItemCategory.Equipment && definition.Branch == ItemBranch.Ammunition &&
                    definition.Branch == (ItemBranch)14, "现有箭款和旧枚举编号均指向装备的弹药分支");
                var item = definition.CreateItem();
                c.Expect(item is ArrowItemDetails && !(item is EquipmentItemDetails), "箭仍为可装袋、发射的独立消耗实物");
            }
        }

        private static void CapacityAndPersistence(BattleRegressionCase c)
        {
            var member = c.Character("猎人");
            var gear = member.Equipment;
            var pack = member.Backpack;
            var bag = (QuiverItemDetails)Definition<QuiverDefinitionDataSO>("Equipment/HunterQuiver").CreateItem();
            var ordinary = Definition<ArrowDefinitionDataSO>("Equipment/Ammunition/OrdinaryArrow");
            var fire = Definition<ArrowDefinitionDataSO>("Equipment/Ammunition/FireArrow");
            c.Expect(gear.TryEquip(CharacterEquipmentSlot.MainHand, bag) && bag.Capacity == 24,
                "空箭袋穿在右手，总容量为 24");
            var arrows = Enumerable.Range(0, 24).Select(i => (i < 18 ? ordinary : fire).CreateItem(10 + i)).ToArray();
            foreach (var arrow in arrows)
                c.Expect(pack.TryAdd(arrow) && gear.CanLoadArrow(arrow) && gear.TryLoadArrow(arrow), "每支实物从背包移入箭袋");
            c.Expect(!pack.Entries.Any() && bag.Count == 24 && bag.CountOf(ordinary) == 18 && bag.CountOf(fire) == 6,
                "两种箭共享容量并离开原格");
            c.Equal(ordinary, bag.SelectedArrow, "默认选择第一种装入的箭");
            c.Expect(gear.TrySelectArrow(fire) && bag.PeekArrow() == arrows[18], "选中火焰箭，使用同一支实物");
            c.Equal(2700L, member.CarriedWeightGrams, "空包、空箭袋和二十四支箭各计一次重量");
            c.Expect(!pack.TryAdd(arrows[0]) && !gear.TryLoadArrow(arrows[0]), "已装入的实物不能重复放进背包或箭袋");
            var extra = fire.CreateItem();
            c.Expect(pack.TryAdd(extra), "第二十五支放在背包");
            string saved = JsonUtility.ToJson(member);
            c.Expect(!gear.CanLoadArrow(extra) && !gear.TryLoadArrow(extra), "已满时拒绝任何箭种");
            c.Equal(saved, JsonUtility.ToJson(member), "满袋装填失败时原格、重量、已选箭种和所有实物保持一致");
            var restored = JsonUtility.FromJson<CharacterDetails>(saved);
            var loaded = restored.Equipment.Quiver;
            c.Expect(restored.Equipment.IsValid && loaded.Count == 24 && loaded.SelectedArrow == fire &&
                loaded.LoadedArrows.Select(a => a.InstanceId).SequenceEqual(arrows.Select(a => a.InstanceId)) &&
                loaded.LoadedArrows.Select(a => a.QualityScore).SequenceEqual(arrows.Select(a => a.QualityScore)) &&
                restored.Backpack.Entries.Single().Item.InstanceId == extra.InstanceId, "读档保留袋内外实物及所选箭种");
            c.Equal(member.CarriedWeightGrams, restored.CarriedWeightGrams, "读档保持整袋重量");
            c.Expect(gear.TryMoveToBackpack(CharacterEquipmentSlot.MainHand, bag, new Vector2Int(2, 0), 0, false) &&
                gear.Quiver == null && bag.Count == 24, "取下箭袋时内容仍然保存在原箭袋");
            c.Equal(restored.CarriedWeightGrams, member.CarriedWeightGrams, "移动满箭袋不重复计重");
        }

        private static void UnloadFromPack(BattleRegressionCase c)
        {
            var member = c.Character("未持弓者");
            var pack = member.Backpack;
            var gear = member.Equipment;
            var bag = (QuiverItemDetails)Definition<QuiverDefinitionDataSO>("Equipment/HunterQuiver").CreateItem();
            var type = Definition<ArrowDefinitionDataSO>("Equipment/Ammunition/OrdinaryArrow");
            var arrow = type.CreateItem(82);
            c.Expect(pack.TryPlace(bag, Vector2Int.zero) && pack.TryAdd(arrow) && gear.TryLoadArrow(arrow, bag),
                "可以装填背包里尚未穿戴的箭袋");
            c.Expect(!c.Character("其他人").Equipment.TryUnloadArrow(type, bag), "其他人不能取走箭袋内容");
            var blocker = c.Definition<OreDefinitionDataSO>(("gridSize.x", 7), ("gridSize.y", 6)).CreateItem();
            c.Expect(pack.TryPlace(blocker, Vector2Int.right), "仅留下竖向三个格子");
            string before = JsonUtility.ToJson(member);
            c.Expect(!gear.CanUnloadArrow(type, bag) && !gear.TryUnloadArrow(type, bag), "1×4 箭在两个方向均放不下");
            c.Equal(before, JsonUtility.ToJson(member), "卸箭失败保留箭袋状态和背包布局");
            c.Expect(pack.TryRemove(blocker) && gear.CanUnloadArrow(type, bag) && gear.TryUnloadArrow(type, bag),
                "有可用位置时可以卸下一支箭");
            var entry = pack.Entries.Single(e => e.Item == arrow);
            c.Expect(bag.Count == 0 && entry.Item.QualityScore == 82 && entry.Item.InstanceId == arrow.InstanceId &&
                entry.Cells.size == type.GridSize, "原箭实物、成色与占格保留");
        }
    }
}
