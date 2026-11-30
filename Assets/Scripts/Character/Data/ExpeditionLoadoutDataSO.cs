using System;
using UnityEngine;
using WyrmTavern.Items;

namespace WyrmTavern.Characters
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Characters/Expedition Loadout")]
    public sealed class ExpeditionLoadoutDataSO : ScriptableObject
    {
        [Serializable]
        private struct StartingEquipment
        {
            public CharacterEquipmentSlot slot;
            public EquipmentDefinitionDataSO definition;
        }

        [Serializable]
        private struct Companion
        {
            public CharacterDefinitionDataSO character;
            public Sprite portrait;
            public StartingEquipment[] equipment;
            public ItemDefinitionDataSO[] packedItems;
            public LootStack[] loadedArrows;
        }

        [Serializable]
        private struct LootStack
        {
            public ItemDefinitionDataSO definition;
            [Min(1)] public int count;
        }

        [SerializeField] private Sprite playerPortrait;
        [SerializeField] private Companion[] companions = Array.Empty<Companion>();
        [SerializeField] private LootStack[] loot = Array.Empty<LootStack>();

        public ExpeditionPackSession CreateSession(CharacterDetails player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            var session = new ExpeditionPackSession(player, playerPortrait);
            foreach (var stack in loot)
            {
                if (!stack.definition || stack.count < 1)
                    throw new InvalidOperationException($"{name} 的战利品款式或数量无效。");
                for (int i = 0; i < stack.count; i++)
                    session.AddLoot(stack.definition.CreateItem());
            }
            return session;
        }

#if UNITY_EDITOR
        internal void AddTestCompanions(ExpeditionPackSession session)
        {
            // Validate every loadout before adding anyone to the live session.
            var members = new (CharacterDetails character, Sprite portrait)[companions.Length];
            for (int i = 0; i < companions.Length; i++)
            {
                var companion = companions[i];
                if (!companion.character)
                    throw new InvalidOperationException($"{name} 的探索队伍缺少角色模板。");
                var character = companion.character.CreateCharacter();
                foreach (var entry in companion.equipment ?? Array.Empty<StartingEquipment>())
                {
                    if (!entry.definition || entry.definition.CreateItem() is not EquipmentItemDetails item ||
                        !character.Equipment.TryEquip(entry.slot, item))
                        throw new InvalidOperationException($"{character.DisplayName} 的装备位 {entry.slot} 配置无效。");
                }
                foreach (var definition in companion.packedItems ?? Array.Empty<ItemDefinitionDataSO>())
                    if (!definition || !character.Backpack.TryAdd(definition.CreateItem()))
                        throw new InvalidOperationException($"{character.DisplayName} 的初始行囊无法装入指定物品。");
                foreach (var stack in companion.loadedArrows ?? Array.Empty<LootStack>())
                {
                    var quiver = character.Equipment.Quiver;
                    if (stack.definition is not ArrowDefinitionDataSO arrow || stack.count < 1 ||
                        quiver == null || stack.count > quiver.Capacity - quiver.Count)
                        throw new InvalidOperationException($"{character.DisplayName} 的初始箭矢或箭袋容量无效。");
                    for (int n = 0; n < stack.count; n++)
                        if (!quiver.TryLoad(arrow.CreateItem()))
                            throw new InvalidOperationException($"{character.DisplayName} 无法装入 {arrow.DisplayName}。");
                }
                members[i] = (character, companion.portrait);
            }
            foreach (var member in members)
                session.AddMember(member.character, member.portrait);
        }
#endif
    }
}
