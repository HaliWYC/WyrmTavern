using System;
using UnityEngine;

namespace WyrmTavern.FerryLanding
{
    // Logical coordinates use the existing hall axes. Only the Grid projects them onto the screen.
    [Serializable]
    public sealed class FerryIsometricPlan
    {
        [Serializable]
        public sealed class Actor
        {
            public int x, y, dir;
            public Vector2Int Cell => new Vector2Int(x, y);
        }

        [Serializable]
        public struct IdleFrame
        {
            public int column, durationMs;
        }

        [Serializable]
        public sealed class Prop
        {
            public string name;
            public float u, v;
            public bool optional;

            public bool Covers(Vector2Int cell) =>
                Mathf.Abs(cell.x + .5f - u) < 1 && Mathf.Abs(cell.y + .5f - v) < 1;
        }

        public int cols, rows, ppu, stoneCols, stoneRows;
        public float tileStep, straight, diagonal;
        public float stepSeconds, straightCycles, diagonalCycles;
        public IdleFrame[] idleCycle;
        public int[] stones;
        public string[] walk;
        public Actor[] actors;
        public Prop[] props;

        public bool CanStand(Vector2Int cell, bool tables)
        {
            if (cell.x < 0 || cell.x >= cols || cell.y < 0 || cell.y >= rows ||
                walk[cell.y][cell.x] != '.') return false;
            for (int i = 1; i < actors.Length; i++)
                if (actors[i].Cell == cell) return false;
            if (tables)
                foreach (var prop in props)
                    if (prop.optional && prop.Covers(cell)) return false;
            return true;
        }

        public bool CanStep(Vector2Int from, Vector2Int to, bool tables)
        {
            Vector2Int delta = to - from;
            if (from == to || Mathf.Abs(delta.x) > 1 || Mathf.Abs(delta.y) > 1 || !CanStand(to, tables))
                return false;
            return delta.x == 0 || delta.y == 0 ||
                (CanStand(new Vector2Int(from.x, to.y), tables) && CanStand(new Vector2Int(to.x, from.y), tables));
        }
    }
}
