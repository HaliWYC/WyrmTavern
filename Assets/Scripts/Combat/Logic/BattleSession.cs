using System;
using System.Collections.Generic;
using System.Linq;
using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.Combat
{
    // Only BattleManager accepts commands. One session owns combat-only state until combat ends.
    internal sealed class BattleSession
    {
        private enum AttackTiming { Round, Ambush, AmbushAgainstSurprisedTarget }

        private sealed class Seat
        {
            public readonly BattleParticipant participant;
            public readonly Dictionary<string, BattleActionDataSO> actions = new();
            public readonly List<BattleActiveBuff> buffs = new();
            public BattleInitiativeRoll initiative;
            public CharacterDetails Character => participant.Character;

            public Seat(BattleParticipant participant) => this.participant = participant;

            public int Modified(BattleModifierStat stat, int value, int maximum = int.MaxValue)
            {
                long total = value;
                foreach (var buff in buffs)
                    if (buff.Stat == stat) total += buff.Amount;
                return (int)Math.Max(int.MinValue, Math.Min(maximum, total));
            }
        }

        private readonly Dictionary<string, Seat> seats = new();
        private readonly List<Seat> order = new();
        private readonly Random dice;
        private BattleOpenings openings;
        private int turnIndex;
        private BattleSession(Random dice) => this.dice = dice;
        internal string Id { get; } = Guid.NewGuid().ToString("N");
        internal int TurnNumber { get; private set; } = 1;
        internal int Round { get; private set; } = 1;
        internal bool Active { get; private set; }
        internal string WinningTeamId { get; private set; }
        internal BattleAmbushResult? OpeningAmbush { get; private set; }
        internal IReadOnlyList<BattleInitiativeRoll> InitiativeOrder { get; private set; } = Array.Empty<BattleInitiativeRoll>();
        internal string ActorId => Active ? order[turnIndex].Character.InstanceId : null;

        internal static bool TryCreate(IReadOnlyList<BattleParticipant> roster, Random dice, BattleAmbush? ambush,
            int knockoutHealthLoss, int woundThreshold, out BattleSession session, out string reason)
        {
            session = null;
            reason = "开战至少需要两个不同阵营的可行动角色。";
            if (roster == null || roster.Count < 2) return false;
            var candidate = new BattleSession(dice);
            var teams = new HashSet<string>();
            var equipment = new HashSet<string>();
            var catalog = new Dictionary<string, BattleActionDataSO>();
            var candidates = new Seat[roster.Count];
            for (int i = 0; i < roster.Count; i++)
            {
                var supplied = roster[i];
                var character = supplied?.Character;
                if (character == null || character.IsDead || character.IsDown ||
                    string.IsNullOrWhiteSpace(character.InstanceId) || string.IsNullOrWhiteSpace(supplied.TeamId))
                    return false;
                if (!supplied.TrySnapshot(out var participant, out reason)) return false;
                if (participant.ControllerId != null && string.IsNullOrWhiteSpace(participant.ControllerId))
                {
                    reason = "玩家控制编号不能为空白。";
                    return false;
                }

                var seat = new Seat(participant);
                candidates[i] = seat;
                var characterItems = new HashSet<string>(StringComparer.Ordinal);
                if (!candidate.seats.TryAdd(character.InstanceId, seat) ||
                    !participant.Protection.TryClaimEquipment(characterItems) ||
                    !TryClaimWeapon(participant.Weapon, characterItems) ||
                    !TryClaimWeapon(participant.OffHandWeapon, characterItems))
                {
                    reason = "参战角色或装备实物无效，或编号重复。";
                    return false;
                }
                int hands = HandsUsed(participant.Weapon) + HandsUsed(participant.OffHandWeapon) + (participant.Protection.HasShield ? 1 : 0);
                if (hands > 2)
                {
                    reason = "武器和盾牌占用的手数超过了两个装备位。";
                    return false;
                }
                characterItems.UnionWith(character.Equipment.EquippedItemIds);
                if (equipment.Overlaps(characterItems))
                {
                    reason = "同一件装备不能由多名参战角色共用。";
                    return false;
                }
                equipment.UnionWith(characterItems);
                var suppliedIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var action in supplied.Actions)
                {
                    if (!RegisterDefinition(action, catalog) || !suppliedIds.Add(action.ActionId) ||
                        (character.TryGetKnownAction(action.ActionId, out var known) && known != action))
                    {
                        reason = "行动配置无效，或相同编号指向了不同的行动。";
                        return false;
                    }
                }
                teams.Add(participant.TeamId);
            }
            if (teams.Count < 2)
            {
                reason = "开战至少需要两个不同阵营。";
                return false;
            }
            // A restored instance may only carry the stable ID. Collect all known definitions
            // before matching so that encounter roster order never changes the result.
            foreach (var seat in candidates)
                foreach (string id in seat.Character.PreparedActionIds)
                    if (!string.IsNullOrEmpty(id) && seat.Character.TryGetKnownAction(id, out var action) &&
                        !RegisterDefinition(action, catalog))
                    {
                        reason = $"准备行动的定义无效，或同一编号对应多份定义：{id}";
                        return false;
                    }
            foreach (var seat in candidates)
                if (!BindPreparedActions(seat, catalog, out reason)) return false;

            if (!BattleOpenings.TryCreate(roster, out candidate.openings, out reason)) return false;
            try
            {
                foreach (var seat in candidates)
                    if (!seat.Character.TryLockBattlePreparation(candidate.Id))
                    {
                        reason = "角色正在参与另一场战斗。";
                        return false;
                    }
                if (ambush is BattleAmbush plan && !candidate.TryResolveAmbush(plan, knockoutHealthLoss, woundThreshold, out reason))
                    return false;
                if (!candidate.FinishBattleIfDecided(candidates))
                {
                    candidate.RollInitiative(candidates);
                    candidate.Active = true;
                    candidate.BeginTurn();
                }
                reason = null;
                session = candidate;
                return true;
            }
            finally
            {
                if (session == null) candidate.Close();
            }
        }

        private static bool RegisterDefinition(BattleActionDataSO action, Dictionary<string, BattleActionDataSO> catalog)
        {
            if (!action || !action.CanPrepare) return false;
            if (catalog.TryGetValue(action.ActionId, out var other)) return other == action;
            catalog.Add(action.ActionId, action);
            return true;
        }

        private static bool BindPreparedActions(Seat seat, Dictionary<string, BattleActionDataSO> catalog, out string reason)
        {
            var slots = seat.Character.PreparedActionIds;
            if (slots.Count > CharacterDetails.PreparedActionSlotCount)
            {
                reason = "战前准备最多容纳六项行动。";
                return false;
            }
            foreach (string id in slots)
            {
                if (string.IsNullOrEmpty(id)) continue;
                if (!seat.Character.KnowsAction(id) || BattleManager.IsBuiltInAction(id))
                {
                    reason = $"角色尚未学会该准备行动，或它属于通用行动：{id}";
                    return false;
                }
                if (!catalog.TryGetValue(id, out var action) || seat.Character.HasInvalidActionDefinition(id, action) ||
                    !seat.actions.TryAdd(id, action))
                {
                    reason = $"准备行动缺少有效定义、编号不一致或重复：{id}";
                    return false;
                }
                if (!seat.participant.MeetsEquipmentRequirement(action.RequiredWeaponSpecialization))
                {
                    reason = $"当前装备不满足准备行动的要求：{id}";
                    return false;
                }
            }
            reason = null;
            return true;
        }

        private bool TryResolveAmbush(BattleAmbush ambush, int knockoutHealthLoss, int woundThreshold, out string reason)
        {
            reason = "伏击必须由一名参战者对敌方参战者发起。";
            if (string.IsNullOrWhiteSpace(ambush.AttackerId) || string.IsNullOrWhiteSpace(ambush.TargetId) ||
                !seats.TryGetValue(ambush.AttackerId, out var actor) || !seats.TryGetValue(ambush.TargetId, out var target) ||
                actor.participant.TeamId == target.participant.TeamId)
                return false;

            if (!HasNormalAttack(actor))
            {
                reason = "伏击者当前武器没有可用的普通攻击。";
                return false;
            }
            int partIndex = target.Character.FindBodyPart(ambush.BodyPart ?? BodyPart.Torso);
            if (partIndex < 0)
            {
                reason = "伏击目标不具有指定的部位。";
                return false;
            }

            bool surprised = !target.participant.ResistsSurprise;
            var timing = surprised ? AttackTiming.AmbushAgainstSurprisedTarget : AttackTiming.Ambush;
            if (!TrySpendAmmunition(actor, actor.participant.NormalAttackWeapon.WeaponDefinition.IsBow,
                ambush.ArrowDefinitionId, out var arrow, out reason)) return false;
            var shot = ResolveNormalAttack(actor, target, partIndex, ambush.BodyPart, knockoutHealthLoss, woundThreshold, timing);
            shot.ArrowSpent = arrow;
            var request = new BattleActionRequest(Id, 0, ambush.AttackerId, ambush.TargetId,
                BattleManager.NormalAttackActionId, ambush.BodyPart, ambush.ArrowDefinitionId);
            var result = new BattleActionResult(request, true, null, shot.HitPointsAfter - shot.HitPointsBefore, attackImpact: shot);
            OpeningAmbush = new BattleAmbushResult(result, surprised);
            reason = null;
            return true;
        }

        private static bool HasNormalAttack(Seat actor) => actor.participant.NormalAttackWeapon != null;

        private static bool TrySpendAmmunition(Seat actor, bool shootsBow, string requestedArrow,
            out BattleArrowSpent? spent, out string reason)
        {
            spent = null;
            reason = null;
            if (!shootsBow)
            {
                if (requestedArrow == null) return true;
                reason = "此行动无法使用箭矢。";
                return false;
            }
            var quiver = actor.Character.Equipment.Quiver;
            if (BattleArrowSpent.TrySpend(quiver, requestedArrow, out spent)) return true;
            reason = quiver == null ? "射击需要装备箭袋。" : quiver.Count == 0 ? "箭袋已空。" : "所选箭种已用完。";
            return false;
        }

        private void RollInitiative(IReadOnlyList<Seat> roster)
        {
            var survivors = roster.Where(s => !s.Character.IsDown).ToArray();
            foreach (var seat in survivors)
                seat.initiative = new BattleInitiativeRoll(seat.Character.InstanceId, dice.Next(1, 7), seat.Character.InitiativeBonus);
            RollOrder(survivors, true);
            InitiativeOrder = Array.AsReadOnly(order.Select(s => s.initiative).ToArray());
        }

        private static bool TryClaimWeapon(WeaponItemDetails weapon, HashSet<string> equipment) =>
            weapon == null || (weapon.WeaponDefinition && !string.IsNullOrWhiteSpace(weapon.InstanceId) && equipment.Add(weapon.InstanceId));

        private static int HandsUsed(WeaponItemDetails weapon)
        {
            if (weapon == null) return 0;
            var definition = weapon.WeaponDefinition;
            return !definition.IsBow && definition.GripModes == WeaponGrip.TwoHanded ? 2 : 1;
        }

        internal BattleOpening? GetOpening(string targetId) => openings?.Get(targetId);
        internal IReadOnlyList<BattleOpeningCheck> LastOpeningChecks { get; private set; } = Array.Empty<BattleOpeningCheck>();

        // Reroll ties only within their previous initiative group.
        private void RollOrder(IEnumerable<Seat> group, bool initial)
        {
            var rolls = group.GroupBy(s => initial ? s.initiative.Total : dice.Next(1, 7))
                .OrderByDescending(g => g.Key);
            foreach (var tie in rolls)
            {
                if (tie.Count() == 1) order.Add(tie.First());
                else RollOrder(tie, false);
            }
        }

        internal IReadOnlyList<BattleActiveBuff> BuffsOf(string actorId)
        {
            if (actorId != null && seats.TryGetValue(actorId, out var seat)) return seat.buffs.AsReadOnly();
            return Array.Empty<BattleActiveBuff>();
        }

        internal BattleActionResult Submit(string controllerId, BattleActionRequest request,
            int knockoutHealthLoss, int woundThreshold)
        {
            BattleActionResult Reject(string reason) => new(request, false, reason);
            if (!Active || request.BattleId != Id || request.TurnNumber != TurnNumber)
                return Reject("战斗或行动轮次已失效。");
            if (request.ActorId != ActorId) return Reject("尚未轮到这名角色。");
            var actor = order[turnIndex];
            if (!string.Equals(controllerId, actor.participant.ControllerId, StringComparison.Ordinal))
                return Reject("该请求方无权操作当前行动角色。");
            if (request.ActionId == BattleManager.PassActionId)
            {
                if (request.BodyPart.HasValue || !string.IsNullOrEmpty(request.TargetId) || request.ArrowDefinitionId != null)
                    return Reject("等待行动无需指定目标。");
                FinishTurn(actor);
                return new BattleActionResult(request, true, null);
            }
            bool basicAttack = request.ActionId == BattleManager.BasicAttackActionId;
            bool normalAttack = basicAttack || request.ActionId == BattleManager.NormalAttackActionId;
            BattleActionDataSO action = null;
            if (normalAttack)
            {
                if (!basicAttack && !HasNormalAttack(actor))
                    return Reject("当前武器没有可用的普通攻击。");
            }
            else
            {
                if (string.IsNullOrEmpty(request.ActionId) || !actor.actions.TryGetValue(request.ActionId, out action))
                    return Reject("角色没有这项行动。");
                if (!action || !action.IsValid || action.ActionId != request.ActionId)
                    return Reject("行动配置已失效。");
            }
            if (string.IsNullOrEmpty(request.TargetId) || !seats.TryGetValue(request.TargetId, out var target) ||
                target.Character.IsDead || target.Character.IsDown)
                return Reject("目标未参战或已失能。");
            bool sameTeam = actor.participant.TeamId == target.participant.TeamId;
            var targetRule = normalAttack ? BattleTargetRule.Enemy : action.TargetRule;
            if ((targetRule == BattleTargetRule.Enemy && sameTeam) ||
                (targetRule == BattleTargetRule.Ally && !sameTeam) ||
                (targetRule == BattleTargetRule.Self && actor != target))
                return Reject("目标不符合行动的阵营条件。");

            bool damage = normalAttack || action.Kind == BattleActionKind.PhysicalDamage || action.Kind == BattleActionKind.MagicDamage;
            var part = request.BodyPart ?? BodyPart.Torso;
            int partIndex = damage ? target.Character.FindBodyPart(part) : -1;
            if (damage ? partIndex < 0 : request.BodyPart.HasValue)
                return Reject("这项行动不能指定该部位。");
            if (action && actor.Character.CurrentMana < action.ManaCost) return Reject("魔力不足。");
            if (action && actor.Character.CurrentStamina < action.StaminaCost) return Reject("耐力不足。");

            bool shootsBow = normalAttack
                ? !basicAttack && actor.participant.NormalAttackWeapon.WeaponDefinition.IsBow
                : damage && action.RequiredWeaponSpecialization == SpecializationId.Bow &&
                  actor.participant.OffHandWeapon?.WeaponDefinition?.IsBow == true;
            if (!TrySpendAmmunition(actor, shootsBow, request.ArrowDefinitionId, out var arrow, out var reason))
                return Reject(reason);
            if (normalAttack)
            {
                var attack = ResolveNormalAttack(actor, target, partIndex, request.BodyPart, knockoutHealthLoss, woundThreshold,
                    basicAttack: basicAttack);
                attack.ArrowSpent = arrow;
                FinishTurn(actor);
                return new BattleActionResult(request, true, null, attack.HitPointsAfter - attack.HitPointsBefore,
                    attackImpact: attack);
            }

            // All validation precedes spending, wear, injury and effect registration.
            actor.Character.RecordMana(actor.Character.CurrentMana - action.ManaCost);
            actor.Character.RecordStamina(actor.Character.CurrentStamina - action.StaminaCost);
            int hpDelta = 0;
            int manaRestored = 0;
            BattleAttackImpact impact = null;
            if (damage)
            {
                bool magical = action.Kind == BattleActionKind.MagicDamage;
                int power = magical ? actor.Modified(BattleModifierStat.MagicPower, actor.Character.SpellPower, 20)
                    : actor.Modified(BattleModifierStat.PhysicalAttack, actor.Character.PhysicalAttack);
                power = actor.Character.Traits.Apply(magical ? CharacterTraitStat.SpellPower : CharacterTraitStat.PhysicalAttack,
                    power, CharacterTraitTrigger.OnHit);
                if (magical) power = Math.Min(20, power);
                int incoming = (int)Math.Clamp((long)action.BaseAmount + power, 0L, int.MaxValue);
                impact = new BattleAttackImpact { HitPointsBefore = target.Character.CurrentHitPoints, ArrowSpent = arrow };
                impact.ConsumedOpening = openings.Consume(request.TargetId);
                ResolveActiveImpact(actor, target, partIndex, request.BodyPart, magical ? null : incoming, magical ? incoming : null,
                    knockoutHealthLoss, woundThreshold, impact);
                hpDelta = impact.HitPointsAfter - impact.HitPointsBefore;
            }
            else if (action.Kind == BattleActionKind.Heal)
            {
                hpDelta = Math.Clamp(target.Character.MaxHitPoints - target.Character.CurrentHitPoints, 0, action.BaseAmount);
                target.Character.RecordVitality(target.Character.CurrentHitPoints + hpDelta, target.Character.Health);
            }
            else if (action.Kind == BattleActionKind.RestoreMana)
            {
                manaRestored = Math.Clamp(target.Character.MaxMana - target.Character.CurrentMana, 0, action.BaseAmount);
                target.Character.RecordMana(target.Character.CurrentMana + manaRestored);
            }
            else
            {
                target.buffs.RemoveAll(b => b.SourceId == request.ActorId && b.ActionId == request.ActionId);
                int amount = action.BaseAmount < 0
                    ? (int)((long)action.BaseAmount * (100 - target.Character.TenacityPercent) / 100)
                    : action.BaseAmount;
                target.buffs.Add(new BattleActiveBuff(request.ActorId, request.ActionId, action.BuffStat,
                    amount, action.BuffTurns, TurnNumber));
            }

            double practice = action.Kind == BattleActionKind.ApplyBuff ? action.FixedTrainingExperience :
                2d * Math.Abs((long)hpDelta);
            if (practice > 0 && action.TrainingSpecialization != SpecializationId.None)
                actor.Character.TryTrain(action.TrainingSpecialization, practice);

            FinishTurn(actor);
            return new BattleActionResult(request, true, null, hpDelta, action.ManaCost, manaRestored, impact,
                action.StaminaCost);
        }

        private NormalAttackResult ResolveNormalAttack(Seat actor, Seat target, int partIndex, BodyPart? aimedPart,
            int knockoutHealthLoss, int woundThreshold, AttackTiming timing = AttackTiming.Round, bool basicAttack = false)
        {
            var part = target.Character.Injuries[partIndex].BodyPart;
            var equipped = basicAttack ? null : actor.participant.NormalAttackWeapon;
            int power = basicAttack ? 0 : actor.Modified(BattleModifierStat.PhysicalAttack, actor.Character.PhysicalAttack);
            var result = NormalAttackRolls.Roll(dice, actor.Character, target.Character, equipped, part, power);
            // The request has been accepted. Even a miss or an attack on another part closes the opening.
            result.ConsumedOpening = openings.Consume(target.Character.InstanceId);
            if (result.Hit)
            {
                result.MagicRawDamage = basicAttack ? 0 : actor.participant.NormalAttackMagicBonus;
                ResolveActiveImpact(actor, target, partIndex, aimedPart, result.PhysicalRawDamage,
                    result.MagicRawDamage > 0 ? result.MagicRawDamage : null, knockoutHealthLoss, woundThreshold, result, timing);
                if (equipped?.WeaponDefinition && result.HitPointsBefore > result.HitPointsAfter)
                {
                    var skill = equipped.WeaponDefinition.NormalAttackSpecialization;
                    if (SpecializationRules.IsAttackWeapon(skill))
                        actor.Character.TryTrain(skill, 2d * (result.HitPointsBefore - result.HitPointsAfter));
                }
            }
            return result;
        }

        private void ResolveActiveImpact(Seat actor, Seat target, int partIndex, BodyPart? aimedPart,
            int? physical, int? magic, int knockoutHealthLoss, int woundThreshold, BattleAttackImpact impact,
            AttackTiming timing = AttackTiming.Round)
        {
            var character = target.Character;
            var injury = character.Injuries[partIndex];
            impact.ExploitedOpening = impact.ConsumedOpening is BattleOpening opening && aimedPart == opening.BodyPart;
            var protection = target.participant.Protection.ResolveActiveHit(injury.BodyPart, physical.GetValueOrDefault(),
                magic.GetValueOrDefault(), actor.Character.Attributes,
                character.Traits.Apply(CharacterTraitStat.PhysicalDefense,
                    target.Modified(BattleModifierStat.PhysicalDefense, character.PhysicalDefense), CharacterTraitTrigger.OnTakingHit),
                Math.Min(10, character.Traits.Apply(CharacterTraitStat.MagicResistance,
                    target.Modified(BattleModifierStat.MagicResistance, character.MagicResistance, 10), CharacterTraitTrigger.OnTakingHit)),
                impact.ExploitedOpening);
            impact.Protection = protection;
            int actual = ApplyHitPointLoss(character, protection.DamageAfterDefense, knockoutHealthLoss);
            impact.HitPointsAfter = character.CurrentHitPoints;
            if (actual > 0 && woundThreshold >= 0)
            {
                impact.ExtraInjury = impact.ExploitedOpening ? BattleOpenings.ExtraInjury(actual, actor.Character.Attributes) : 0;
                impact.InjuryApplied = (long)actual + impact.ExtraInjury;
                character.RecordInjury(partIndex, ResolveInjury(injury, impact.InjuryApplied, woundThreshold));
            }
            if (timing == AttackTiming.Round) openings.RecordDamage(actor.Character, character, actual);
            double shieldTraining = 2d * ((long)protection.Shield.PhysicalBlocked + protection.Shield.MagicBlocked);
            if (shieldTraining > 0) character.TryTrain(SpecializationId.Shield, shieldTraining);
            if (timing == AttackTiming.AmbushAgainstSurprisedTarget || actor.participant.TeamId == target.participant.TeamId) return;

            // A passive reply reads the attacker's shield and armor without wear. Only its HP loss is committed.
            var counter = BattleCounterattacks.Resolve(dice, target.participant, actor.participant, physical.HasValue, magic.HasValue,
                target.Modified(BattleModifierStat.PhysicalAttack, character.Traits.GetBonus(CharacterTraitStat.PhysicalAttack, CharacterTraitTrigger.Always)),
                target.Modified(BattleModifierStat.MagicPower, character.Traits.GetBonus(CharacterTraitStat.SpellPower, CharacterTraitTrigger.Always), 20),
                actor.Modified(BattleModifierStat.PhysicalDefense, actor.Character.PhysicalDefense),
                actor.Modified(BattleModifierStat.MagicResistance, actor.Character.MagicResistance, 10));
            impact.Counterattack = counter;
            if (counter != null && counter.Triggered)
            {
                ApplyHitPointLoss(actor.Character, counter.DamageAfterDefense, knockoutHealthLoss);
                counter.HitPointsAfter = actor.Character.CurrentHitPoints;
            }
        }

        private static int ApplyHitPointLoss(CharacterDetails character, int damage, int knockoutHealthLoss)
        {
            int actual = Math.Min(damage, character.CurrentHitPoints);
            if (actual == 0) return 0;
            int hpAfter = character.CurrentHitPoints - actual;
            int healthAfter = character.Health;
            if (hpAfter == 0) healthAfter -= Math.Clamp(knockoutHealthLoss, 0, healthAfter);
            character.RecordVitality(hpAfter, healthAfter);
            return actual;
        }

        private static BodyPartInjury ResolveInjury(BodyPartInjury injury, long points, int threshold)
        {
            long stacks = injury.InjuryStackCount;
            long progress = injury.InjuryProgress + points;
            // Until a threshold is configured, keep raw progress in this part.
            if (threshold > 0)
            {
                stacks += progress / threshold;
                progress %= threshold;
            }
            return new BodyPartInjury(injury.BodyPart, (int)Math.Min(int.MaxValue, stacks),
                (int)Math.Min(int.MaxValue, progress));
        }

        private void FinishTurn(Seat actor)
        {
            actor.buffs.RemoveAll(b => b.TickTurn(TurnNumber));
            if (FinishBattleIfDecided(order)) return;
            do
            {
                turnIndex++;
                if (turnIndex == order.Count)
                {
                    turnIndex = 0;
                    LastOpeningChecks = openings.FinishRound(Round, dice);
                    Round++;
                }
            } while (order[turnIndex].Character.IsDown || order[turnIndex].Character.IsDead);
            TurnNumber++;
            BeginTurn();
        }

        private void BeginTurn()
        {
            var character = order[turnIndex].Character;
            character.RecordStamina((int)Math.Min(character.MaxStamina,
                (long)character.CurrentStamina + character.StaminaRecoveryPerTurn));
        }

        private bool FinishBattleIfDecided(IReadOnlyList<Seat> roster)
        {
            var survivor = roster.FirstOrDefault(s => !s.Character.IsDown);
            if (survivor != null && roster.Any(s => !s.Character.IsDown && s.participant.TeamId != survivor.participant.TeamId))
                return false;
            WinningTeamId = survivor?.participant.TeamId;
            Close();
            return true;
        }

        internal void Close()
        {
            foreach (var seat in seats.Values)
            {
                seat.buffs.Clear();
                seat.Character.UnlockBattlePreparation(Id);
            }
            Active = false;
            LastOpeningChecks = Array.Empty<BattleOpeningCheck>();
            openings = null;
            seats.Clear();
            order.Clear();
        }
    }
}
