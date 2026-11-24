using System;
using System.Text;
using UnityEditor;
using UnityEngine;
using WyrmTavern.Characters;
using WyrmTavern.Items;
using BodyPart = WyrmTavern.Characters.BodyPart;
using Object = UnityEngine.Object;

namespace WyrmTavern.Combat.Editor
{
    internal static class BattleAmbushExample
    {
        private const string MenuPath = "Tools/Wyrm Tavern/Combat/猎人伏击持盾守卫";
        // Both paths produce the same d6 values even though only the alert path rolls a counter.
        internal const int AlertComparisonSeed = 574;

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(MenuPath)]
        public static void Run()
        {
            var host = EditorUtility.CreateGameObjectWithHideFlags("Hunter ambush example", HideFlags.HideAndDontSave,
                typeof(BattleManager));
            var bow = ScriptableObject.CreateInstance<WeaponDefinitionDataSO>();
            var sword = ScriptableObject.CreateInstance<WeaponDefinitionDataSO>();
            var shield = ScriptableObject.CreateInstance<ShieldDefinitionDataSO>();
            var chest = ScriptableObject.CreateInstance<ArmorDefinitionDataSO>();
            try
            {
                HunterAttackExample.SetWeapon(bow, WeaponCategory.Ranged, WeaponGrip.TwoHanded, 8, 1);
                HunterAttackExample.SetWeapon(sword, WeaponCategory.Melee, WeaponGrip.OneHanded, 6, 0);
                HunterAttackExample.SetProtection(shield, 2);
                HunterAttackExample.SetProtection(chest, 3);
                var manager = host.GetComponent<BattleManager>();
                var log = new StringBuilder("猎人对持盾守卫 · 首次行动前出手次数对照");
                Compare(log, manager, bow, shield, chest, "正常开战，猎人先攻", 1, false, 1);
                Compare(log, manager, bow, shield, chest, "伏击成功，猎人先攻", 1, true, 2);
                Compare(log, manager, bow, shield, chest, "伏击成功，守卫先攻", 8, true, 1);
                AppendAlertComparison(log, manager, bow, sword, shield, chest, alert: false);
                AppendAlertComparison(log, manager, bow, sword, shield, chest, alert: true);
                Debug.Log(log.ToString());
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(bow);
                Object.DestroyImmediate(sword);
                Object.DestroyImmediate(shield);
                Object.DestroyImmediate(chest);
            }
        }

        private static void Compare(StringBuilder log, BattleManager manager, WeaponDefinitionDataSO bow,
            ShieldDefinitionDataSO shield, ArmorDefinitionDataSO chest, string label, int seed,
            bool ambush, int expectedAttacks)
        {
            var hunter = new CharacterDetails("猎人", new CharacterAttributes(16, 10, 10, 20, 10, 10));
            var guard = new CharacterDetails("持盾守卫", new CharacterAttributes(10, 10, 10, 10, 14, 10));
            var roster = new[]
            {
                new BattleParticipant(hunter, "hunter", weapon: (WeaponItemDetails)bow.CreateItem()),
                new BattleParticipant(guard, "guard", protection: new BattleProtection((ShieldItemDetails)shield.CreateItem(),
                    new[] { (ArmorItemDetails)chest.CreateItem() }))
            };
            log.AppendLine().AppendLine().AppendLine($"{label}（种子 {seed}）");
            string reason;
            bool started = ambush
                ? manager.TryBeginBattle(roster, new BattleAmbush(hunter.InstanceId, guard.InstanceId, BodyPart.Torso), out reason, seed)
                : manager.TryBeginBattle(roster, out reason, seed);
            if (!started) throw new InvalidOperationException(reason);

            int attacks = 0;
            if (manager.OpeningAmbush is BattleAmbushResult opening)
            {
                if (!ambush || !opening.TargetSurprised)
                    throw new InvalidOperationException("此重放预期只有成功伏击时守卫才受惊。");
                AppendAttack(log, "先攻前的额外攻击", opening.Attack);
                log.AppendLine("守卫受惊，跳过伏击阶段。");
                attacks++;
            }
            else if (ambush)
                throw new InvalidOperationException("成功伏击应记录一次先攻前的额外攻击。");

            AppendInitiative(log, manager, hunter, guard);

            if (manager.CurrentActorId == hunter.InstanceId)
            {
                int round = manager.Round;
                var shot = manager.Submit(new BattleActionRequest(manager.BattleId, manager.TurnNumber,
                    hunter.InstanceId, guard.InstanceId, BattleManager.NormalAttackActionId, BodyPart.Torso));
                AppendAttack(log, $"第 {round} 轮的正常攻击", shot);
                attacks++;
            }

            if (attacks != expectedAttacks || manager.CurrentActorId != guard.InstanceId || manager.Round != 1)
                throw new InvalidOperationException($"{label}的出手顺序或攻击次数与预期不符。");
            var guardAction = manager.Submit(new BattleActionRequest(manager.BattleId, manager.TurnNumber,
                guard.InstanceId, null, BattleManager.PassActionId));
            if (!guardAction.Accepted) throw new InvalidOperationException(guardAction.Reason);
            log.Append($"守卫在第 1 轮取得首次正常行动。此前猎人出手 {attacks} 次，守卫剩余 {guard.CurrentHitPoints} 点生命。");
            manager.EndBattle();
        }

        private static void AppendAlertComparison(StringBuilder log, BattleManager manager, WeaponDefinitionDataSO bow,
            WeaponDefinitionDataSO sword, ShieldDefinitionDataSO shield, ArmorDefinitionDataSO chest, bool alert)
        {
            var hunter = new CharacterDetails("猎人", new CharacterAttributes(16, 10, 10, 20, 10, 10));
            var guard = new CharacterDetails("持盾守卫", new CharacterAttributes(10, 10, 10, 10, 30, 10));
            var roster = new[]
            {
                new BattleParticipant(hunter, "hunter", weapon: (WeaponItemDetails)bow.CreateItem(), cell: Vector2Int.zero),
                new BattleParticipant(guard, "guard", weapon: (WeaponItemDetails)sword.CreateItem(), cell: new Vector2Int(2, 0),
                    protection: new BattleProtection((ShieldItemDetails)shield.CreateItem(), new[] { (ArmorItemDetails)chest.CreateItem() }),
                    resistsSurprise: alert)
            };
            log.AppendLine().AppendLine().AppendLine($"守卫{(alert ? "有" : "无")}警觉（种子 {AlertComparisonSeed}，双方相距两格）");
            var plan = new BattleAmbush(hunter.InstanceId, guard.InstanceId, BodyPart.Torso);
            if (!manager.TryBeginBattle(roster, plan, out string reason, AlertComparisonSeed))
                throw new InvalidOperationException(reason);

            var opening = manager.OpeningAmbush ?? throw new InvalidOperationException("缺少伏击战报。");
            AppendAttack(log, "先攻前的开场箭", opening.Attack);
            var shot = opening.Attack.NormalAttack;
            log.AppendLine($"暴击骰 {shot.CriticalRoll}，伤害骰 [{string.Join(", ", shot.DamageRolls)}]，原伤 {shot.RawDamage}。");
            var counter = shot.Counterattack;
            if (opening.TargetSurprised == alert || (alert ? counter?.Triggered != true : counter != null))
                throw new InvalidOperationException("警觉与开场反击的结果不符合重放预期。");
            if (counter != null)
                log.AppendLine($"守卫免受惊，当场判定反击。成功率 {counter.PhysicalChancePercent}%，d200 掷出 {counter.PhysicalRoll}，长剑伤害骰 [{string.Join(", ", counter.DamageRolls)}]，猎人生命 {counter.HitPointsBefore} → {counter.HitPointsAfter}。");
            else
                log.AppendLine($"守卫受惊，跳过开场反击检定，猎人生命保持 {hunter.CurrentHitPoints}。");
            AppendInitiative(log, manager, hunter, guard);

            if (manager.Round != 1 || manager.TurnNumber != 1 || manager.CurrentActorId != guard.InstanceId)
                throw new InvalidOperationException("本组固定骰点应由守卫在第 1 轮首先行动。");
            foreach (var character in new[] { guard, hunter })
            {
                var result = manager.Submit(new BattleActionRequest(manager.BattleId, manager.TurnNumber,
                    character.InstanceId, null, BattleManager.PassActionId));
                if (!result.Accepted) throw new InvalidOperationException(result.Reason);
            }
            log.Append("守卫先、猎人后，双方都已在第 1 轮成功提交正常行动。");
            manager.EndBattle();
        }

        private static void AppendInitiative(StringBuilder log, BattleManager manager, CharacterDetails hunter, CharacterDetails guard)
        {
            log.Append("先攻顺序");
            foreach (var roll in manager.InitiativeOrder)
            {
                string name = roll.ActorId == hunter.InstanceId ? hunter.DisplayName : guard.DisplayName;
                log.Append($"　{name} {roll.DieRoll} + {roll.Bonus} = {roll.Total}");
            }
            log.AppendLine();
        }

        private static void AppendAttack(StringBuilder log, string timing, BattleActionResult attack)
        {
            if (!attack.Accepted || attack.NormalAttack == null)
                throw new InvalidOperationException(attack.Reason ?? "重放未收到一次普通攻击的结算。");
            var shot = attack.NormalAttack;
            string hit = shot.Hit ? (shot.Critical ? "暴击" : "命中") : "落空";
            log.AppendLine($"{timing}：d20 掷出 {shot.HitRoll}，{hit}，守卫生命 {shot.HitPointsBefore} → {shot.HitPointsAfter}。");
        }
    }
}
