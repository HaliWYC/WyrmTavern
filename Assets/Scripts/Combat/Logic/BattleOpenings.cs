using System;
using System.Collections.Generic;
using WyrmTavern.Characters;

namespace WyrmTavern.Combat
{
    internal sealed class BattleOpenings
    {
        private const int DurationRounds = 3;

        private sealed class Entry
        {
            internal readonly BattleParticipant participant;
            internal BattleOpening? opening;
            internal Entry lastDamager;
            internal bool opportunityUsed;

            internal Entry(BattleParticipant participant) => this.participant = participant;
        }

        private readonly List<Entry> rosterOrder = new();
        private readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);

        // BattleSession has already validated the roster and checked the character IDs for duplicates.
        internal static bool TryCreate(IReadOnlyList<BattleParticipant> roster, out BattleOpenings state, out string reason)
        {
            state = null;
            var candidate = new BattleOpenings();
            foreach (var participant in roster)
            {
                var entry = new Entry(participant);
                candidate.rosterOrder.Add(entry);
                candidate.entries.Add(participant.Character.InstanceId, entry);
            }

            foreach (var source in candidate.rosterOrder)
            {
                if (source.participant.OpeningIntel is not BattleOpeningIntel intel) continue;
                if (string.IsNullOrEmpty(intel.TargetId) || !candidate.entries.TryGetValue(intel.TargetId, out var target) ||
                    target.participant.TeamId == source.participant.TeamId || !target.participant.Character.HasBodyPart(intel.BodyPart))
                {
                    reason = "开场破绽情报必须指向本次参战敌人实际具有的部位。";
                    return false;
                }
                if (target.opening is BattleOpening existing && existing.BodyPart != intel.BodyPart)
                {
                    reason = "同一目标的开场破绽情报指定了不同部位。";
                    return false;
                }
                target.opening ??= new BattleOpening(source.participant.Character.InstanceId, intel.BodyPart, true, DurationRounds);
                source.opportunityUsed = true;
            }
            state = candidate;
            reason = null;
            return true;
        }

        internal BattleOpening? Get(string targetId) =>
            targetId != null && entries.TryGetValue(targetId, out var target) ? target.opening : null;

        // Called only for an accepted active attack, including one that misses.
        internal BattleOpening? Consume(string targetId)
        {
            var target = entries[targetId];
            var opening = target.opening;
            target.opening = null;
            return opening;
        }

        internal void RecordDamage(CharacterDetails source, CharacterDetails target, int actualDamage)
        {
            if (actualDamage > 0)
                entries[target.InstanceId].lastDamager = entries[source.InstanceId];
        }

        internal IReadOnlyList<BattleOpeningCheck> FinishRound(int finishedRound, Random dice)
        {
            List<BattleOpeningCheck> checks = null;
            // Roster order is the tie-breaker when one source last damaged several targets.
            foreach (var target in rosterOrder)
            {
                var source = target.lastDamager;
                target.lastDamager = null;
                if (target.participant.Character.IsDown)
                {
                    target.opening = null;
                    continue;
                }
                if (target.opening is BattleOpening active)
                {
                    if (active.ExpiresAfterRound <= finishedRound) target.opening = null;
                    continue;
                }
                if (source == null || source.opportunityUsed || source.participant.TeamId == target.participant.TeamId)
                    continue;
                var attributes = source.participant.Character.Attributes;
                if (attributes.Perception < 20 && attributes.Dexterity < 20) continue;

                source.opportunityUsed = true;
                int chance = 15 + 2 * Math.Clamp(attributes.Perception - 20, 0, 10);
                int roll = dice.Next(1, 101);
                string sourceId = source.participant.Character.InstanceId;
                if (roll <= chance)
                {
                    var parts = target.participant.Character.Injuries;
                    var part = parts[dice.Next(parts.Count)].BodyPart;
                    target.opening = new BattleOpening(sourceId, part, false, finishedRound + DurationRounds);
                }
                checks ??= new List<BattleOpeningCheck>();
                checks.Add(new BattleOpeningCheck(finishedRound, target.participant.Character.InstanceId,
                    sourceId, attributes.Perception, chance, roll, target.opening?.BodyPart));
            }
            foreach (var entry in rosterOrder) entry.opportunityUsed = false;
            return checks == null ? Array.Empty<BattleOpeningCheck>() : checks.AsReadOnly();
        }

        internal static int ExtraInjury(int actualDamage, CharacterAttributes attacker)
        {
            int percent = 50 + 5 * Math.Clamp(attacker.Dexterity - 20, 0, 10);
            return (int)((long)actualDamage * percent / 100);
        }
    }
}
