using System;
using UnityEngine;

namespace WyrmTavern.Characters
{
    [Serializable]
    public struct CharacterAttributes
    {
        public const int BaselineScore = 10;
        public static CharacterAttributes Baseline => new CharacterAttributes(10, 10, 10, 10, 10, 10);

        [SerializeField, Min(0)] private int strength;
        [SerializeField, Min(0)] private int dexterity;
        [SerializeField, Min(0)] private int intelligence;
        [SerializeField, Min(0)] private int perception;
        [SerializeField, Min(0)] private int constitution;
        [SerializeField, Min(0)] private int willpower;

        public int Strength => strength;
        public int Dexterity => dexterity;
        public int Intelligence => intelligence;
        public int Perception => perception;
        public int Constitution => constitution;
        public int Willpower => willpower;

        public CharacterAttributes(int strength, int dexterity, int intelligence, int perception,
            int constitution, int willpower)
        {
            this.strength = Mathf.Max(0, strength);
            this.dexterity = Mathf.Max(0, dexterity);
            this.intelligence = Mathf.Max(0, intelligence);
            this.perception = Mathf.Max(0, perception);
            this.constitution = Mathf.Max(0, constitution);
            this.willpower = Mathf.Max(0, willpower);
        }
    }
}
