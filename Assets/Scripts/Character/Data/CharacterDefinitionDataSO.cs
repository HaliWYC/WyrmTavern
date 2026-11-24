using UnityEngine;

namespace WyrmTavern.Characters
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Characters/Character")]
    public sealed class CharacterDefinitionDataSO : ScriptableObject
    {
        [SerializeField] private string definitionId;
        [SerializeField] private CharacterIdentity identity;
        [SerializeField] private CharacterAttributes attributes = CharacterAttributes.Baseline;
        [SerializeField] private bool hasTail;
        [SerializeField, Min(1)] private int maxHealth = 100;
        [SerializeField, Min(1)] private int maxHunger = 100;

        public string DefinitionId => definitionId;

        public CharacterDetails CreateCharacter()
        {
            return new CharacterDetails(identity, attributes, hasTail, maxHealth, maxHunger, definitionId);
        }
    }
}
