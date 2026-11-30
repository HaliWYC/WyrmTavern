using UnityEditor;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;
using BodyPart = WyrmTavern.Characters.BodyPart;

namespace WyrmTavern.Combat.Editor
{
    internal static class BattleAmmunitionChecks
    {
        private const string Ordinary = "expedition.ordinary-arrow";
        private const string Fire = "expedition.fire-arrow";
        private const string MenuPath = "Tools/Wyrm Tavern/Combat/猎人用普通箭与火焰箭射击";

        internal static void Register(BattleRegressionSuite suite)
        {
            suite.Case("混装箭射击持盾守卫，直到箭袋耗尽", MixedShots);
            suite.Case("开场箭耗尽后不能再次伏击", AmbushShot);
            suite.Case("持弓反击须有可用的箭", CounterShots);
        }

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(MenuPath)]
        public static void ShowHunterShots()
        {
            using var test = new BattleRegressionCase();
            MixedShots(test);
            Debug.Log(string.Join("\n", test.Notes));
        }

        private static void MixedShots(BattleRegressionCase c)
        {
            var hunter = c.Character("猎人");
            var guard = c.Character("持盾守卫", constitution: 14);
            var bow = AssetDatabase.LoadAssetAtPath<WeaponDefinitionDataSO>("Assets/GameData/Item/Equipment/HunterBow.asset");
            var shield = c.Shield(physical: 2);
            c.Expect(hunter.Equipment.TryEquip(CharacterEquipmentSlot.OffHand, (WeaponItemDetails)bow.CreateItem()) &&
                guard.Equipment.TryEquip(CharacterEquipmentSlot.OffHand, shield), "实际穿戴左手猎弓与守卫的盾");
            var quiver = HunterAttackExample.LoadQuiver(hunter, 2, 1);
            c.Start(3, new BattleParticipant(hunter, "猎人"), new BattleParticipant(guard, "守卫"));
            c.AdvanceTo(hunter);
            var manager = c.Manager;
            int events = 0;
            manager.ActionResolved += _ => events++;
            BattleActionRequest Request(string arrow, BodyPart part = BodyPart.Torso) =>
                new(manager.BattleId, manager.TurnNumber, hunter.InstanceId, guard.InstanceId,
                    BattleManager.NormalAttackActionId, part, arrow);

            int turn = manager.TurnNumber;
            c.Expect(!manager.Submit(Request(Fire, BodyPart.Tail)).Accepted &&
                !manager.Submit(Request("unknown")).Accepted && quiver.Count == 3 && events == 0 &&
                manager.TurnNumber == turn && quiver.SelectedArrow.DefinitionId == Ordinary,
                "错误部位、未知箭种都不扣箭或切换当前箭种");
            c.Note("猎人对持盾守卫，向躯干射击。起始普通箭 2 支、火焰箭 1 支，共 3/24。");
            var first = Shoot(null, Ordinary, true);
            c.Expect(!manager.Submit(first.Request).Accepted && quiver.Count == 2, "重放已结算射击不会扣第二次");
            c.AdvanceTo(hunter);
            Shoot(Fire, Fire, false);
            c.AdvanceTo(hunter);
            c.Expect(!manager.Submit(Request(null)).Accepted && quiver.Count == 1,
                "火焰箭耗尽后保留选箭，普通箭需主动切换");
            Shoot(Ordinary, Ordinary, null);
            c.AdvanceTo(hunter);
            int hitPoints = guard.CurrentHitPoints, durability = shield.Durability.Current;
            turn = manager.TurnNumber;
            int previousEvents = events;
            var empty = manager.Submit(Request(Ordinary));
            c.Expect(!empty.Accepted && quiver.Count == 0 && manager.TurnNumber == turn &&
                guard.CurrentHitPoints == hitPoints && shield.Durability.Current == durability && events == previousEvents,
                "箭袋射空后拒绝射击，保留行动、生命、盾耐久");
            c.Note($"第 4 次射击被拒绝：{empty.Reason} 箭袋 0/24，守卫生命和盾耐久不变，仍轮到猎人。");
            var basic = new BattleActionRequest(manager.BattleId, turn, hunter.InstanceId, guard.InstanceId,
                BattleManager.BasicAttackActionId);
            double experience = hunter.Progression.TotalExperience;
            var fallback = manager.Submit(basic);
            c.Expect(fallback.Accepted && !fallback.NormalAttack.ArrowSpent.HasValue &&
                fallback.NormalAttack.WeaponInstanceId == null && hunter.Progression.TotalExperience == experience,
                "空袋仍可使用通用近身补刀，手上的弓不参与这次结算与训练");

            BattleActionResult Shoot(string requested, string expected, bool? shouldHit)
            {
                int before = quiver.Count;
                var arrow = quiver.PeekArrow(expected);
                int oldShield = shield.Durability.Current;
                var result = manager.Submit(Request(requested));
                c.Expect(result.Accepted && arrow != null, $"第 {4 - before} 箭成功出手。{result.Reason}");
                var shot = result.NormalAttack;
                c.Expect(shot.ArrowSpent is BattleArrowSpent receipt && receipt.ArrowInstanceId == arrow.InstanceId &&
                    receipt.ArrowDefinitionId == expected && receipt.QuiverInstanceId == quiver.InstanceId &&
                    receipt.CountBefore == before && receipt.CountAfter == before - 1 && quiver.Count == before - 1,
                    "每次取出所选款式的一支实物，战报与角色箭袋数量一致");
                c.Expect(!shouldHit.HasValue || shot.Hit == shouldHit.Value, $"固定骰点覆盖命中和射偏，实际 {shot.HitRoll}");
                c.Expect(shield.Durability.Current == oldShield - (shot.Hit ? 1 : 0), "仅命中会磨损盾");
                c.Note($"第 {4 - before} 箭，{arrow.DisplayName}，命中骰 {shot.HitRoll} / 需要 {shot.HitTargetRoll}，" +
                    $"{(shot.Hit ? "命中" : "射偏")}。箭袋 {before} → {quiver.Count}，守卫生命 " +
                    $"{shot.HitPointsBefore} → {shot.HitPointsAfter}，盾耐久 {oldShield} → {shield.Durability.Current}。");
                return result;
            }
        }

        private static void AmbushShot(BattleRegressionCase c)
        {
            var hunter = c.Character("伏击弓手");
            var guard = c.Character("守卫");
            c.Expect(hunter.Equipment.TryEquip(CharacterEquipmentSlot.OffHand,
                c.Weapon(category: WeaponCategory.Ranged, bowKind: BowKind.Shortbow)), "穿戴短弓");
            var roster = new[] { new BattleParticipant(hunter, "甲"), new BattleParticipant(guard, "乙") };
            var ambush = new BattleAmbush(hunter.InstanceId, guard.InstanceId, BodyPart.Torso, Fire);
            c.Expect(!c.Manager.TryBeginBattle(roster, ambush, out _, 14) && !hunter.IsBattlePreparationLocked,
                "没有箭袋不能发出开场箭，开战失败后释放锁");
            var quiver = HunterAttackExample.LoadQuiver(hunter, 0, 1);
            c.Expect(c.Manager.TryBeginBattle(roster, ambush, out _, 14) && quiver.Count == 0 &&
                c.Manager.OpeningAmbush?.Attack.NormalAttack.ArrowSpent?.ArrowDefinitionId == Fire,
                "即使开场箭射偏也只扣指定的一箭");
            c.Manager.EndBattle();
            c.Expect(!c.Manager.TryBeginBattle(roster, ambush, out _, 14), "空袋不能再开场伏击");
        }

        private static void CounterShots(BattleRegressionCase c)
        {
            foreach (var arrows in new[] { 1, 0 })
            {
                var attacker = c.Character("近身守卫", strength: 30, perception: 20);
                var defender = c.Character("持弓猎人", dexterity: 30, perception: 30, constitution: 30);
                var bow = c.Weapon(category: WeaponCategory.Ranged, bowKind: BowKind.Longbow);
                c.Expect(defender.Equipment.TryEquip(CharacterEquipmentSlot.OffHand, bow), "给反击方装备弓");
                var bag = HunterAttackExample.LoadQuiver(defender, arrows);
                c.Start(146, BattleParticipant.ForScriptedLoadout(attacker, "甲", weapon: c.Weapon(), cell: Vector2Int.zero),
                    new BattleParticipant(defender, "乙", cell: Vector2Int.one));
                c.AdvanceTo(attacker);
                var counter = c.Attack(attacker, defender).Counterattack;
                c.Expect(counter?.PhysicalTriggered == true && bag.Count == 0, "物理反击判定成功");
                if (arrows == 1)
                    c.Expect(counter.ArrowSpent?.CountAfter == 0 && counter.WeaponInstanceId == bow.InstanceId,
                        "持弓物理反击消耗一箭，结算弓伤害骰");
                else
                    c.Expect(!counter.ArrowSpent.HasValue && counter.WeaponInstanceId == null && counter.DamageRolls.Count == 0,
                        "空袋反击无法使用弓的伤害骰");
                c.Manager.EndBattle();
            }
        }
    }
}
