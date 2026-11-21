using System;
using UnityEngine;

namespace WyrmTavern.FerryLanding
{
    public enum TradeCategory
    {
        Any,
        Weapon,
        Material,
        Armor,
        Tool,
        Accessory
    }

    public enum TradeZone
    {
        Table,
        Cabinet,
        GuestStock
    }

    [Serializable]
    public sealed class TradeScreenPlan
    {
        [Serializable] public class PixelArea
        {
            public float x, y, w, h;
            public Rect Bounds => new Rect(x, y, w, h);
        }
        [Serializable] public class Artwork : PixelArea
        {
            public string id, src;
            public PixelArea hit;
            public Vector2[] hotspotPolygon;
        }

        [Serializable] public class GridArea { public float x, y; public int cols, rows; }
        [Serializable] public class Arrival
        {
            public float startFootX, startFootY, startHeight;
            public float endFootX, endFootY, endHeight;
            public float duration, hold;
        }
        [Serializable] public class Item
        {
            public string id, label, src;
            public int cols, rows, tableCol, tableRow, cabinetCol, cabinetRow, guestCol, guestRow;
            public bool inCabinet, inGuestStock, guestItem;
            public TradeCategory category;
            public int price;

            [NonSerialized] public bool delivered;
            [NonSerialized] public int quarterTurns;
            [NonSerialized] public bool flipped;

            public int OccupiedCols => GetOccupiedSize(quarterTurns).x;
            public int OccupiedRows => GetOccupiedSize(quarterTurns).y;
            public TradeZone Zone => inGuestStock ? TradeZone.GuestStock : inCabinet ? TradeZone.Cabinet : TradeZone.Table;
            public RectInt OccupiedCells => GetCells(Zone);

            public RectInt GetCells(TradeZone zone)
            {
                var origin = zone switch
                {
                    TradeZone.Cabinet => new Vector2Int(cabinetCol, cabinetRow),
                    TradeZone.GuestStock => new Vector2Int(guestCol, guestRow),
                    _ => new Vector2Int(tableCol, tableRow)
                };
                return new RectInt(origin, GetOccupiedSize(quarterTurns));
            }

            public Vector2Int GetOccupiedSize(int turns) =>
                (turns & 1) == 0 ? new Vector2Int(cols, rows) : new Vector2Int(rows, cols);

            internal void SetPlacement(TradeZone zone, int col, int row)
            {
                switch (zone)
                {
                    case TradeZone.Table:
                        tableCol = col;
                        tableRow = row;
                        break;
                    case TradeZone.Cabinet:
                        cabinetCol = col;
                        cabinetRow = row;
                        break;
                    case TradeZone.GuestStock:
                        guestCol = col;
                        guestRow = row;
                        break;
                }
                inCabinet = zone == TradeZone.Cabinet;
                inGuestStock = zone == TradeZone.GuestStock;
            }
        }

        [Serializable]
        public class Customer
        {
            public string name;
            public int budget;
            public TradeCategory wantedCategory;
        }

        public int width, height;
        public float cell;
        public Artwork[] layers;
        public Artwork door;
        public Arrival arrival;
        public Customer customer;
        public GridArea table, cabinet, guestStock;
        public Item[] items;

        public GridArea GetGrid(TradeZone zone) => zone switch
        {
            TradeZone.Table => table,
            TradeZone.Cabinet => cabinet,
            TradeZone.GuestStock => guestStock,
            _ => null
        };
    }
}
