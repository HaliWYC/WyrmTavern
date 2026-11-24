using System;
using UnityEngine;

namespace WyrmTavern.Characters
{
    public enum BodyPart
    {
        Head, Torso, Hands, Feet, Tail
    }

    [Serializable]
    public struct BodyPartInjury
    {
        [SerializeField] private BodyPart bodyPart;
        [SerializeField, Min(0)] private int injuryStackCount;
        [SerializeField, Min(0)] private int injuryProgress;

        public BodyPart BodyPart => bodyPart;
        public int InjuryStackCount => injuryStackCount;
        public int InjuryProgress => injuryProgress;

        internal BodyPartInjury(BodyPart bodyPart, int injuryStackCount = 0, int injuryProgress = 0)
        {
            this.bodyPart = bodyPart;
            this.injuryStackCount = injuryStackCount;
            this.injuryProgress = injuryProgress;
        }
    }
}
