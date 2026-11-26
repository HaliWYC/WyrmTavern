using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Characters
{
    [Serializable]
    public sealed class CharacterRelationships
    {
        [Serializable]
        private sealed class Relation
        {
            public string targetInstanceId;
            public int affinity;
        }

        [SerializeField] private List<Relation> relations = new();
        public int GetAffinity(string targetId) => Find(targetId)?.affinity ?? 0;
        private Relation Find(string targetId) => relations?.Find(r => r != null && r.targetInstanceId == targetId);

        internal void SetAffinity(string targetId, int value)
        {
            var relation = Find(targetId);
            if (relation != null) relation.affinity = value;
            else (relations ??= new()).Add(new Relation { targetInstanceId = targetId, affinity = value });
        }
    }
}
