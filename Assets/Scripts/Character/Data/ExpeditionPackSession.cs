using System.Collections.Generic;
using UnityEngine;
using WyrmTavern.Items;

namespace WyrmTavern.Characters
{
    public sealed class ExpeditionPackMember
    {
        public CharacterDetails Character { get; }
        public Sprite Portrait { get; }

        internal ExpeditionPackMember(CharacterDetails character, Sprite portrait)
        {
            Character = character;
            Portrait = portrait;
        }
    }

    // The party and its remaining loot live for the play session, independently of menu tabs.
    public sealed class ExpeditionPackSession
    {
        private readonly List<ExpeditionPackMember> members = new();
        private readonly List<ItemDetails> loot = new();

        public IReadOnlyList<ExpeditionPackMember> Members { get; }
        public IReadOnlyList<ItemDetails> Loot { get; }

        internal ExpeditionPackSession(CharacterDetails player, Sprite portrait)
        {
            Members = members.AsReadOnly();
            Loot = loot.AsReadOnly();
            AddMember(player, portrait);
        }

        internal void AddMember(CharacterDetails character, Sprite portrait) =>
            members.Add(new ExpeditionPackMember(character, portrait));

        internal void AddLoot(ItemDetails item) => loot.Add(item);

        public bool TryTake(CharacterDetails character, ItemDetails item)
            => TryTakeItem(character, item, null, 0, false);

        public bool TryTake(CharacterDetails character, ItemDetails item, Vector2Int cell, int quarterTurns, bool flipped = false)
            => TryTakeItem(character, item, cell, quarterTurns, flipped);

        private bool TryTakeItem(CharacterDetails character, ItemDetails item, Vector2Int? cell, int quarterTurns, bool flipped)
        {
            if (item == null || !IsMember(character)) return false;
            int index = loot.IndexOf(item);
            if (index < 0) return false;
            bool placed = cell.HasValue
                ? character.Backpack.TryPlace(item, cell.Value, quarterTurns, flipped)
                : character.Backpack.TryAdd(item);
            if (!placed) return false;
            loot.RemoveAt(index);
            return true;
        }

        public bool TryReturn(CharacterDetails character, ItemDetails item)
        {
            if (item == null || !IsMember(character) || !character.Backpack.TryRemove(item)) return false;
            loot.Add(item);
            return true;
        }

        private bool IsMember(CharacterDetails character)
        {
            foreach (var member in members)
                if (member.Character == character) return true;
            return false;
        }
    }
}
