using System;
using System.Collections.Generic;
using UnityEngine;
using WyrmTavern.Combat;

namespace WyrmTavern.Characters
{
    [Serializable]
    public sealed class CharacterSpecializations
    {
        [Serializable]
        private struct LearnedNode
        {
            [SerializeField] private string nodeId;
            [SerializeField] private string styleId;
            [SerializeField] private int tier;
            [SerializeField] private string grantedActionId;
            [SerializeField] private BattleActionDataSO grantedAction;

            public string NodeId => nodeId;
            public string StyleId => styleId;
            public int Tier => tier;
            public string GrantedActionId => grantedActionId;
            public BattleActionDataSO GrantedAction => grantedAction;

            public LearnedNode(SpecializationTreeDataSO.Node node)
            {
                nodeId = node.NodeId;
                styleId = node.StyleId;
                tier = node.Tier;
                grantedAction = node.GrantedAction;
                grantedActionId = grantedAction != null ? grantedAction.ActionId : null;
            }
        }

        [Serializable]
        private sealed class Progress
        {
            [SerializeField] private SpecializationId specialization;
            [SerializeField] private int level;
            [SerializeField] private double experienceIntoLevel;
            [SerializeField] private int investedFocusPoints;
            [SerializeField] private List<LearnedNode> learned = new List<LearnedNode>();

            public SpecializationId Specialization => specialization;
            public int Level => level;
            public double ExperienceIntoLevel => experienceIntoLevel;
            public int InvestedFocusPoints => investedFocusPoints;
            private List<LearnedNode> LearnedNodes => learned ??= new List<LearnedNode>();
            public int AvailablePoints
            {
                get
                {
                    int remaining = SpecializationRules.GetEarnedPoints(level);
                    foreach (LearnedNode node in LearnedNodes)
                        remaining -= SpecializationRules.GetTierCost(node.Tier);
                    return remaining;
                }
            }

            public Progress(SpecializationId specialization) => this.specialization = specialization;

            public void RaiseTo(int newLevel)
            {
                level = newLevel;
                experienceIntoLevel = 0d;
            }

            public void InvestFocus(int points) => investedFocusPoints += points;

            public double Train(double rawExperience, int effectiveFocus, double trainingMultiplier,
                int talentLimitBonus)
            {
                double gained = 0d;
                while (rawExperience > 0d && level < int.MaxValue)
                {
                    double rate = SpecializationRules.GetTrainingMultiplier(level, effectiveFocus, talentLimitBonus)
                        * trainingMultiplier;
                    if (rate <= 0d || double.IsInfinity(rate)) break;

                    double needed = SpecializationRules.GetExperienceForNextLevel(level) - experienceIntoLevel;
                    double rawNeeded = needed / rate;
                    if (rawExperience < rawNeeded)
                    {
                        double partial = rawExperience * rate;
                        experienceIntoLevel += partial;
                        return gained + partial;
                    }

                    // Only the part spent reaching this level gets the old learning rate.
                    gained += needed;
                    rawExperience -= rawNeeded;
                    level++;
                    experienceIntoLevel = 0d;
                }
                return gained;
            }

            public bool FindAction(string actionId, bool requireDefinition, out BattleActionDataSO action)
            {
                action = null;
                foreach (LearnedNode node in LearnedNodes)
                {
                    if (node.GrantedActionId != actionId) continue;
                    if (node.GrantedAction != null && node.GrantedAction.ActionId == actionId)
                    {
                        action = node.GrantedAction;
                        return true;
                    }
                    if (!requireDefinition) return true;
                }
                return false;
            }

            public bool HasConflictingAction(string actionId, ref BattleActionDataSO resolved)
            {
                foreach (LearnedNode node in LearnedNodes)
                {
                    var grant = node.GrantedAction;
                    if (node.GrantedActionId != actionId || grant == null) continue;
                    if (grant.ActionId != actionId || !grant.CanPrepare ||
                        (resolved != null && resolved != grant)) return true;
                    resolved = grant;
                }
                return false;
            }

            public bool HasLearned(string nodeId)
            {
                foreach (LearnedNode node in LearnedNodes)
                    if (node.NodeId == nodeId) return true;
                return false;
            }

            private bool HasTier(int tier, string requiredStyle = null)
            {
                foreach (LearnedNode node in LearnedNodes)
                    if (node.Tier == tier && (requiredStyle == null || requiredStyle == node.StyleId))
                        return true;
                return false;
            }

            public bool CanLearn(SpecializationTreeDataSO definition, string nodeId, out SpecializationTreeDataSO.Node node)
            {
                if (!definition.TryGetNode(nodeId, out node) || HasLearned(nodeId)) return false;
                if (SpecializationRules.GetUnlockedTier(level) < node.Tier ||
                    AvailablePoints < SpecializationRules.GetTierCost(node.Tier)) return false;

                bool isFinal = node.Tier == SpecializationRules.FinalTier;
                if (node.Tier > 1 && !HasTier(node.Tier - 1, isFinal ? node.StyleId : null)) return false;
                return !isFinal || !HasTier(SpecializationRules.FinalTier);
            }

            public bool TryLearn(SpecializationTreeDataSO definition, string nodeId)
            {
                if (!CanLearn(definition, nodeId, out var node)) return false;
                // Snapshot the purchase so editing the tree never erases its cost or prerequisites.
                LearnedNodes.Add(new LearnedNode(node));
                return true;
            }
        }

        [SerializeField] private List<Progress> branches = new List<Progress>();

        public int GetLevel(SpecializationId id) => Find(id)?.Level ?? 0;
        public double GetExperienceIntoLevel(SpecializationId id) => Find(id)?.ExperienceIntoLevel ?? 0d;
        public int GetInvestedFocusPoints(SpecializationId id) => Find(id)?.InvestedFocusPoints ?? 0;
        public int GetAvailablePoints(SpecializationId id) => Find(id)?.AvailablePoints ?? 0;
        public bool HasLearned(SpecializationId id, string nodeId) => Find(id)?.HasLearned(nodeId) == true;
        public int GetWeaponDamageBonus(SpecializationId id) =>
            SpecializationRules.IsAttackWeapon(id) ? GetLevel(id) / 100 : 0;

        // Only mastery beyond 300 grants fractional hundreds a chance at another fixed damage point.
        public int GetWeaponBonusChancePercent(SpecializationId id)
        {
            int level = GetLevel(id);
            return SpecializationRules.IsAttackWeapon(id) && level > SpecializationRules.StandardMasteryLevel
                ? level % 100 : 0;
        }

        public int TotalInvestedFocusPoints
        {
            get
            {
                int total = 0;
                if (branches != null)
                    foreach (Progress branch in branches)
                        if (branch != null) total += branch.InvestedFocusPoints;
                return total;
            }
        }

        public bool KnowsAction(string actionId) => FindAction(actionId, false, out _);

        public bool TryGetKnownAction(string actionId, out BattleActionDataSO action) =>
            FindAction(actionId, true, out action);

        internal bool HasInvalidActionDefinition(string actionId, BattleActionDataSO expected = null)
        {
            if (expected != null && (expected.ActionId != actionId || !expected.CanPrepare)) return true;
            if (branches != null)
                foreach (Progress branch in branches)
                    if (branch != null && branch.HasConflictingAction(actionId, ref expected)) return true;
            return false;
        }

        private bool FindAction(string actionId, bool requireDefinition, out BattleActionDataSO action)
        {
            action = null;
            if (string.IsNullOrWhiteSpace(actionId) || branches == null) return false;
            foreach (Progress branch in branches)
                if (branch != null && branch.FindAction(actionId, requireDefinition, out action)) return true;
            return false;
        }

        internal void InvestFocus(SpecializationId id, int points) => GetOrCreate(id).InvestFocus(points);

        private int GetEffectiveFocus(SpecializationId id, int bonusFocusPoints) =>
            (int)Math.Max(0L, Math.Min(int.MaxValue, (long)GetInvestedFocusPoints(id) + bonusFocusPoints));

        public int GetTrainingSoftLimit(SpecializationId id, int bonusFocusPoints = 0, int talentLimitBonus = 0) =>
            SpecializationRules.GetTrainingSoftLimit(GetEffectiveFocus(id, bonusFocusPoints), talentLimitBonus);

        public double GetTrainingMultiplier(SpecializationId id, int bonusFocusPoints = 0, int talentLimitBonus = 0) =>
            SpecializationRules.GetTrainingMultiplier(GetLevel(id), GetEffectiveFocus(id, bonusFocusPoints), talentLimitBonus);

        internal double Train(SpecializationId id, double baseExperience, int bonusFocusPoints = 0,
            double trainingMultiplier = 1d, int talentLimitBonus = 0)
        {
            if (SpecializationRules.GetGroup(id) == SpecializationGroup.None ||
                !(baseExperience > 0d) || double.IsInfinity(baseExperience) ||
                !(trainingMultiplier > 0d) || double.IsInfinity(trainingMultiplier)) return 0d;
            int effectiveFocus = GetEffectiveFocus(id, bonusFocusPoints);
            return GetOrCreate(id).Train(baseExperience, effectiveFocus, trainingMultiplier, talentLimitBonus);
        }

        private Progress GetOrCreate(SpecializationId id)
        {
            Progress existing = Find(id);
            if (existing != null) return existing;
            var progress = new Progress(id);
            branches ??= new List<Progress>();
            branches.Add(progress);
            return progress;
        }

        // Templates and authored encounters can grant a starting level beyond normal training potential.
        public bool TryRaiseLevel(SpecializationId id, int newLevel)
        {
            if (SpecializationRules.GetGroup(id) == SpecializationGroup.None || newLevel <= GetLevel(id)) return false;
            GetOrCreate(id).RaiseTo(newLevel);
            return true;
        }

        public bool CanLearn(SpecializationTreeDataSO tree, string nodeId) =>
            tree != null && Find(tree.Specialization)?.CanLearn(tree, nodeId, out _) == true;

        public bool TryLearn(SpecializationTreeDataSO tree, string nodeId) =>
            tree != null && Find(tree.Specialization)?.TryLearn(tree, nodeId) == true;

        private Progress Find(SpecializationId id)
        {
            if (branches != null)
                foreach (Progress branch in branches)
                    if (branch != null && branch.Specialization == id) return branch;
            return null;
        }
    }
}
