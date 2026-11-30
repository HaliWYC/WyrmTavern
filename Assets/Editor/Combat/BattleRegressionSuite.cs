using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;
using BodyPart = WyrmTavern.Characters.BodyPart;
using Object = UnityEngine.Object;

namespace WyrmTavern.Combat.Editor
{
    internal sealed class BattleRegressionSuite
    {
        private const string MenuPath = "Tools/Wyrm Tavern/Combat/运行战斗回归测试";
        private readonly List<Exception> failures = new();
        private int passed;
        private int assertions;

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(MenuPath)]
        public static void Run()
        {
            var suite = new BattleRegressionSuite();
            CharacterDataChecks.Run(suite);
            CharacterLoadoutChecks.Run(suite);
            BackpackMovementChecks.Run(suite);
            BackpackEquipmentChecks.Run(suite);
            QuiverInventoryChecks.Register(suite);
            ItemQualityChecks.Register(suite);
            EquipmentTooltipChecks.Register(suite);
            BattlePreparationChecks.Run(suite);
            BattleSpecializationChecks.Run(suite);
            BattleNormalAttackChecks.Run(suite);
            BattleProtectionChecks.Run(suite);
            BattleOpeningChecks.Run(suite);
            BattleCounterattackChecks.Run(suite);
            BattleAmbushChecks.Run(suite);
            BattleAmmunitionChecks.Register(suite);
            Debug.Log($"战斗回归：{suite.passed} 个用例通过，{suite.assertions} 项检查通过，{suite.failures.Count} 个用例失败。");
            if (suite.failures.Count > 0)
                throw new AggregateException("战斗回归测试失败。", suite.failures);
        }

        internal void Case(string name, Action<BattleRegressionCase> run)
        {
            try
            {
                using var test = new BattleRegressionCase();
                run(test);
                assertions += test.Assertions;
                foreach (string note in test.Notes) Debug.Log($"[{name}] {note}");
                passed++;
            }
            catch (Exception error)
            {
                failures.Add(new InvalidOperationException(name, error));
            }
        }
    }

    internal sealed class BattleRegressionCase : IDisposable
    {
        private readonly GameObject host;
        private readonly List<ScriptableObject> definitions = new();
        private readonly List<string> notes = new();
        private int rosterSize;
        internal BattleManager Manager { get; }
        internal int Assertions { get; private set; }
        internal IReadOnlyList<string> Notes => notes;

        internal BattleRegressionCase()
        {
            host = EditorUtility.CreateGameObjectWithHideFlags("Battle regression", HideFlags.HideAndDontSave, typeof(BattleManager));
            Manager = host.GetComponent<BattleManager>();
        }

        internal void Expect(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            Assertions++;
        }

        internal void Equal<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new InvalidOperationException($"{message}。预期 {expected}，实际 {actual}。");
            Assertions++;
        }

        internal void Note(string message) => notes.Add(message);

        internal CharacterDetails Character(string name, int strength = 10, int dexterity = 10, int intelligence = 10,
            int perception = 10, int constitution = 10, int willpower = 10, bool hasTail = false) =>
            new(name, new CharacterAttributes(strength, dexterity, intelligence, perception, constitution, willpower), hasTail);

        internal WeaponItemDetails Weapon(int sides = 8, int bonus = 0, int diceCount = 1, int accuracy = 0,
            WeaponGrip grip = WeaponGrip.OneHanded, WeaponCategory category = WeaponCategory.Melee,
            SpecializationId specialization = SpecializationId.None, BowKind bowKind = BowKind.None) =>
            (WeaponItemDetails)Definition<WeaponDefinitionDataSO>(
                ("attackDiceCount", diceCount), ("attackDieSides", sides), ("attackDamageBonus", bonus),
                ("accuracyModifier", accuracy), ("gripModes", (int)grip), ("weaponCategory", (int)category),
                ("normalAttackSpecialization", (int)specialization), ("bowKind", (int)bowKind)).CreateItem();

        internal ShieldItemDetails Shield(int physical = 0, int magic = 0, int durability = 100) =>
            (ShieldItemDetails)Definition<ShieldDefinitionDataSO>(("protection.physicalResistance", physical),
                ("protection.magicResistance", magic), ("maxDurability", durability)).CreateItem();

        internal ArmorItemDetails Armor(ArmorSlot slot, int physical = 0, int magic = 0, int durability = 100) =>
            (ArmorItemDetails)Definition<ArmorDefinitionDataSO>(("equipSlot", (int)slot), ("protection.physicalResistance", physical),
                ("protection.magicResistance", magic), ("maxDurability", durability)).CreateItem();

        internal BattleActionDataSO Action(string actionId, BattleActionKind kind, int amount,
            BattleTargetRule target = BattleTargetRule.Enemy, int manaCost = 0,
            BattleModifierStat stat = BattleModifierStat.PhysicalAttack, int turns = 1)
        {
            var definition = Definition<BattleActionDataSO>(("kind", (int)kind), ("baseAmount", amount), ("targetRule", (int)target),
                ("manaCost", manaCost), ("buffStat", (int)stat), ("buffTurns", turns));
            using var serialized = new SerializedObject(definition);
            serialized.FindProperty("actionId").stringValue = actionId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        internal T Definition<T>(params (string name, int value)[] fields) where T : ScriptableObject
        {
            var definition = ScriptableObject.CreateInstance<T>();
            definitions.Add(definition);
            using var serialized = new SerializedObject(definition);
            foreach (var (name, value) in fields) serialized.FindProperty(name).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        internal void Prepare(CharacterDetails character, params BattleActionDataSO[] actions)
        {
            for (int i = 0; i < actions.Length; i++)
            {
                var action = actions[i];
                if (!character.KnowsAction(action.ActionId))
                    Expect(character.Knowledge.TryLearn(action.ActionId, action), "测试角色学会 " + action.ActionId);
                Expect(character.TryPrepareAction(i, action.ActionId), "测试角色准备 " + action.ActionId);
            }
        }

        internal void Start(int seed, params BattleParticipant[] roster)
        {
            Expect(Manager.TryBeginBattle(roster, out var reason, seed), $"遭遇无法开始。{reason}");
            rosterSize = roster.Length;
        }

        internal void AdvanceTo(CharacterDetails actor)
        {
            for (int i = 0; i < rosterSize && Manager.CurrentActorId != actor.InstanceId; i++) PassCurrent();
            Equal(actor.InstanceId, Manager.CurrentActorId, $"{actor.DisplayName}应轮到行动");
        }

        internal NormalAttackResult Attack(CharacterDetails actor, CharacterDetails target, BodyPart? part = BodyPart.Torso) =>
            Submit(actor.InstanceId, target.InstanceId, BattleManager.NormalAttackActionId, part).NormalAttack;

        internal BattleActionResult Use(CharacterDetails actor, CharacterDetails target, BattleActionDataSO action, BodyPart? part = null) =>
            Submit(actor.InstanceId, target.InstanceId, action.ActionId, part);

        internal void Pass(CharacterDetails actor) => Submit(actor.InstanceId, null, BattleManager.PassActionId);

        internal void PassCurrent() => Submit(Manager.CurrentActorId, null, BattleManager.PassActionId);

        private BattleActionResult Submit(string actorId, string targetId, string actionId, BodyPart? part = null)
        {
            var request = new BattleActionRequest(Manager.BattleId, Manager.TurnNumber, actorId, targetId, actionId, part);
            var result = Manager.Submit(request);
            Expect(result.Accepted, $"行动 {actionId} 未获接受。{result.Reason}");
            return result;
        }

        internal BodyPartInjury Injury(CharacterDetails character, BodyPart part) =>
            character.Injuries.Single(injury => injury.BodyPart == part);

        public void Dispose()
        {
            Manager.EndBattle();
            Object.DestroyImmediate(host);
            foreach (var definition in definitions) Object.DestroyImmediate(definition);
        }
    }
}
