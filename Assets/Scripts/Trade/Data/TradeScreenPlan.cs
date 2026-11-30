using System;
using System.Collections.Generic;
using UnityEngine;
using WyrmTavern.Items;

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
        [Serializable] public class Item : ItemDetails
        {
            public string id, label, src;
            public string definitionId;
            public int tableCol, tableRow, cabinetCol, cabinetRow, guestCol, guestRow;
            public bool inCabinet, inGuestStock, guestItem;
            public TradeCategory category;
            public int price;

            [NonSerialized] public bool delivered;
            [NonSerialized] public int quarterTurns;
            [NonSerialized] public bool flipped;

            // The reference supplies catalogue information. Placement, condition and pricing stay with the counter item.
            public ItemDefinitionDataSO ReferenceDefinition { get; internal set; }

            public override string InstanceId => id;
            public override string DisplayName => label;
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

        public void BindItemDefinitions(IReadOnlyList<ItemDefinitionDataSO> definitions)
        {
            if (items == null) return;
            foreach (var item in items)
            {
                if (item == null) continue;
                item.ReferenceDefinition = null;
                if (string.IsNullOrEmpty(item.definitionId) || definitions == null) continue;
                foreach (var definition in definitions)
                {
                    if (!definition || definition.DefinitionId != item.definitionId) continue;
                    item.ReferenceDefinition = definition;
                    break;
                }
            }
        }

        public GridArea GetGrid(TradeZone zone) => zone switch
        {
            TradeZone.Table => table,
            TradeZone.Cabinet => cabinet,
            TradeZone.GuestStock => guestStock,
            _ => null
        };
    }
}
