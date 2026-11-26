using System;
using System.Collections.Generic;
using UnityEngine;
using WyrmTavern.Combat;

namespace WyrmTavern.Characters
{
    [Serializable]
    public sealed class CharacterKnowledge
    {
        [Serializable]
        private sealed class KnownAction
        {
            public string actionId;
            public BattleActionDataSO definition;
        }

        [Serializable]
        private sealed class Reading
        {
            public string knowledgeId;
            public double completedWork;
        }

        [SerializeField] private List<string> knownKnowledgeRefs = new();
        [SerializeField] private List<KnownAction> knownActions = new();
        [SerializeField] private List<Reading> studyProgress = new();

        public bool Knows(string knowledgeId) => !string.IsNullOrWhiteSpace(knowledgeId) &&
            knownKnowledgeRefs != null && knownKnowledgeRefs.Contains(knowledgeId);

        public double GetStudyProgress(string knowledgeId) =>
            studyProgress?.Find(r => r != null && r.knowledgeId == knowledgeId)?.completedWork ?? 0d;

        private KnownAction FindAction(string id) => knownActions?.Find(a => a != null && a.actionId == id);
        public bool KnowsAction(string id) => !string.IsNullOrWhiteSpace(id) && FindAction(id) != null;
        public bool TryGetKnownAction(string id, out BattleActionDataSO definition)
        {
            definition = FindAction(id)?.definition;
            return definition && definition.ActionId == id;
        }

        internal bool HasInvalidActionDefinition(string id, BattleActionDataSO expected)
        {
            if (knownActions == null) return false;
            foreach (var entry in knownActions)
            {
                if (entry == null || entry.actionId != id || !entry.definition) continue;
                if (entry.definition.ActionId != id || !entry.definition.CanPrepare ||
                    (expected && entry.definition != expected)) return true;
                expected = entry.definition;
            }
            return false;
        }

        // The reading, teacher or authored grant supplies the knowledge and its optional action.
        public bool TryLearn(string knowledgeId, BattleActionDataSO action = null)
        {
            if (string.IsNullOrWhiteSpace(knowledgeId) || (action && !action.CanPrepare)) return false;
            var old = action ? FindAction(action.ActionId) : null;
            if (old != null && old.definition && old.definition != action) return false;
            bool learned = !Knows(knowledgeId);
            bool boundAction = action && (old == null || !old.definition);
            if (learned) (knownKnowledgeRefs ??= new()).Add(knowledgeId);
            if (action && old == null)
                (knownActions ??= new()).Add(new KnownAction { actionId = action.ActionId, definition = action });
            else if (action && !old.definition)
                old.definition = action;
            studyProgress?.RemoveAll(r => r != null && r.knowledgeId == knowledgeId);
            return learned || boundAction;
        }

        // Session work is calculated by the book system after checking its learning conditions.
        public bool TryStudy(string knowledgeId, double work, double requiredWork, BattleActionDataSO action = null)
        {
            if (string.IsNullOrWhiteSpace(knowledgeId) || Knows(knowledgeId) ||
                !(work > 0) || double.IsInfinity(work) || !(requiredWork > 0) || double.IsInfinity(requiredWork) ||
                (action && !action.CanPrepare)) return false;
            var entry = studyProgress?.Find(r => r != null && r.knowledgeId == knowledgeId);
            double next = (entry?.completedWork ?? 0d) + work;
            if (next >= requiredWork) return TryLearn(knowledgeId, action);
            if (entry == null)
            {
                entry = new Reading { knowledgeId = knowledgeId };
                (studyProgress ??= new()).Add(entry);
            }
            entry.completedWork = next;
            return true;
        }
    }
}
