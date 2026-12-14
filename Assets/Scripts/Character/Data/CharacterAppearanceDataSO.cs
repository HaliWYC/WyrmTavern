using UnityEngine;

namespace WyrmTavern.Character.Appearance
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Characters/Appearance")]
    public sealed class CharacterAppearanceDataSO : ScriptableObject
    {
        [SerializeField] private CharacterAppearance appearance = new();

        public CharacterAppearance CreateAppearance() => appearance?.Copy() ?? new CharacterAppearance();
    }
}
