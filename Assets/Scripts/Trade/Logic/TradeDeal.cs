using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.FerryLanding
{
    public readonly struct TradeLine
    {
        public string Name { get; }
        public int SignedGold { get; }
        public bool GuestOwned => SignedGold < 0;

        public TradeLine(string name, int signedGold)
        {
            Name = name;
            SignedGold = signedGold;
        }
    }

    public sealed class TradeQuote
    {
        public IReadOnlyList<TradeLine> Lines { get; }
        public long NetGold { get; }
        public string BlockReason { get; }
        public bool CanComplete => string.IsNullOrEmpty(BlockReason);

        internal TradeQuote(IReadOnlyList<TradeLine> lines, long netGold, string blockReason)
        {
            Lines = lines;
            NetGold = netGold;
            BlockReason = blockReason;
        }
    }

    public sealed class TradeDeal
    {
        private readonly TradeScreenPlan plan;
        private readonly TradeScreenPlan.Item[] items;
        private readonly Dictionary<TradeScreenPlan.Item, (Vector2Int origin, int turns, bool flipped)> guestPacking = new();

        private readonly struct PurchasePlacement
        {
            public TradeScreenPlan.Item Item { get; }
            public RectInt Cells { get; }

            public PurchasePlacement(TradeScreenPlan.Item item, RectInt cells)
            {
                Item = item;
                Cells = cells;
            }
        }

        public int GuestBudget { get; private set; }
        public string WantedCategoryLabel => CategoryLabel(plan.customer?.wantedCategory ?? TradeCategory.Any);

        public TradeDeal(TradeScreenPlan plan)
        {
            this.plan = plan;
            items = plan.items ?? Array.Empty<TradeScreenPlan.Item>();
            GuestBudget = Math.Max(0, plan.customer?.budget ?? 0);
            foreach (var item in items)
                if (item != null && item.guestItem && plan.guestStock != null)
                    guestPacking[item] = (new Vector2Int(item.guestCol, item.guestRow), item.quarterTurns, item.flipped);
        }

        // The demo visitor can return with the same purse and any goods they still own.
        public void PackGuestWares()
        {
            foreach (var pair in guestPacking)
            {
                var item = pair.Key;
                if (!item.guestItem || item.delivered) continue;
                var packing = pair.Value;
                item.SetPlacement(TradeZone.GuestStock, packing.origin.x, packing.origin.y);
                item.quarterTurns = packing.turns;
                item.flipped = packing.flipped;
            }
        }

        public static string CategoryLabel(TradeCategory category) => category switch
        {
            TradeCategory.Weapon => "武器",
            TradeCategory.Material => "材料",
            TradeCategory.Armor => "护甲",
            TradeCategory.Tool => "工具",
            TradeCategory.Accessory => "配饰",
            _ => "不限种类"
        };

        public TradeQuote GetQuote(int playerGold) => BuildQuote(playerGold, out _);

        private TradeQuote BuildQuote(int playerGold, out PurchasePlacement[] purchases)
        {
            var lines = new List<TradeLine>();
            var buying = new List<TradeScreenPlan.Item>();
            long netGold = 0;
            bool rejectedCategory = false;
            var wanted = plan.customer?.wantedCategory ?? TradeCategory.Any;

            foreach (var item in items)
            {
                if (!IsOffer(item)) continue;

                int change = item.guestItem ? -item.price : item.price;
                netGold += change;
                lines.Add(new TradeLine(item.label, change));

                if (item.guestItem)
                    buying.Add(item);
                else if (wanted != TradeCategory.Any && item.category != wanted)
                    rejectedCategory = true;
            }

            purchases = Array.Empty<PurchasePlacement>();
            string reason = GetBlockReason(lines.Count, netGold, playerGold, rejectedCategory);
            if (reason == null && buying.Count > 0 && !TryPlanPurchases(buying, out purchases))
                reason = "下柜放不下购入的物品";
            return new TradeQuote(lines, netGold, reason);
        }

        public bool TryMoveItem(int itemIndex)
        {
            if ((uint)itemIndex >= (uint)items.Length) return false;
            var item = items[itemIndex];
            if (item == null) return false;
            var defaultZone = item.guestItem ? TradeZone.GuestStock : TradeZone.Cabinet;
            var destination = item.Zone == TradeZone.Table ? defaultZone : TradeZone.Table;
            var cells = item.GetCells(destination);
            return TryPlaceItem(itemIndex, destination, cells.x, cells.y, item.quarterTurns, item.flipped);
        }

        public bool CanPlaceItem(int itemIndex, bool inCabinet, int col, int row, int quarterTurns, bool flipped) =>
            CanPlaceItem(itemIndex, inCabinet ? TradeZone.Cabinet : TradeZone.Table, col, row, quarterTurns, flipped);

        public bool CanPlaceItem(int itemIndex, TradeZone zone, int col, int row, int quarterTurns, bool flipped)
        {
            if ((uint)itemIndex >= (uint)items.Length) return false;
            var item = items[itemIndex];
            if (item == null || item.delivered) return false;
            if (zone == TradeZone.Table && !item.CanTrade) return false;

            if ((zone == TradeZone.Cabinet && item.guestItem) || (zone == TradeZone.GuestStock && !item.guestItem))
                return false;

            // Mirroring does not change the rectangular grid footprint.
            var target = new RectInt(new Vector2Int(col, row), item.GetOccupiedSize(quarterTurns));
            var grid = plan.GetGrid(zone);
            if (grid == null || !Fits(grid.cols, grid.rows, target)) return false;

            for (int index = 0; index < items.Length; index++)
            {
                var other = items[index];
                if (index != itemIndex && other != null && !other.delivered && other.Zone == zone &&
                    target.Overlaps(other.OccupiedCells))
                    return false;
            }

            return true;
        }

        public bool TryPlaceItem(int itemIndex, bool inCabinet, int col, int row, int quarterTurns, bool flipped) =>
            TryPlaceItem(itemIndex, inCabinet ? TradeZone.Cabinet : TradeZone.Table, col, row, quarterTurns, flipped);

        public bool TryPlaceItem(int itemIndex, TradeZone zone, int col, int row, int quarterTurns, bool flipped)
        {
            if (!CanPlaceItem(itemIndex, zone, col, row, quarterTurns, flipped)) return false;

            var item = items[itemIndex];
            item.SetPlacement(zone, col, row);
            item.quarterTurns = (quarterTurns % 4 + 4) % 4;
            item.flipped = flipped;
            return true;
        }

        public bool TryComplete(GameManager wallet, out string message)
        {
            if (!wallet)
            {
                message = "账本还未打开";
                return false;
            }

            var quote = BuildQuote(wallet.Gold, out var purchases);
            if (!quote.CanComplete)
            {
                message = quote.BlockReason;
                return false;
            }

            int netGold = (int)quote.NetGold;
            bool paid = netGold >= 0 ? wallet.TryAddGold(netGold) : wallet.TrySpendGold(-netGold);
            if (!paid)
            {
                message = "金额已变动，请重新确认";
                return false;
            }

            GuestBudget -= netGold;
            foreach (var item in items)
                if (IsOffer(item) && !item.guestItem)
                    item.delivered = true;

            foreach (var purchase in purchases)
            {
                var item = purchase.Item;
                item.guestItem = false;
                item.SetPlacement(TradeZone.Cabinet, purchase.Cells.x, purchase.Cells.y);
            }

            message = "交易已成交";
            return true;
        }

        private string GetBlockReason(int lineCount, long netGold, int playerGold, bool rejectedCategory)
        {
            if (plan.customer == null) return "没有来客";
            if (lineCount == 0) return "把要交易的物品放在台面";
            if (rejectedCategory) return $"客人只收{WantedCategoryLabel}";
            if (netGold < -(long)playerGold) return "你的金币不足";
            if (netGold > GuestBudget) return "客人的预算不足";
            if (playerGold + netGold > int.MaxValue || GuestBudget - netGold > int.MaxValue)
                return "金额超过钱袋上限";

            return null;
        }

        private bool TryPlanPurchases(List<TradeScreenPlan.Item> buying, out PurchasePlacement[] placements)
        {
            placements = Array.Empty<PurchasePlacement>();
            var grid = plan.cabinet;
            if (grid == null || grid.cols <= 0 || grid.rows <= 0) return false;

            var occupied = new bool[grid.cols, grid.rows];
            long freeCells = (long)grid.cols * grid.rows;
            foreach (var item in items)
            {
                if (item == null || item.delivered || item.Zone != TradeZone.Cabinet) continue;
                var cells = item.OccupiedCells;
                if (!AreCellsFree(occupied, cells)) return false;
                MarkCells(occupied, cells, true);
                freeCells -= (long)cells.width * cells.height;
            }

            foreach (var item in buying)
            {
                if (!Fits(grid.cols, grid.rows, new RectInt(0, 0, item.OccupiedCols, item.OccupiedRows))) return false;
                freeCells -= (long)item.OccupiedCols * item.OccupiedRows;
            }

            if (freeCells < 0) return false;

            var candidate = new PurchasePlacement[buying.Count];
            if (!PlacePurchase(0, buying, occupied, candidate)) return false;
            placements = candidate;
            return true;
        }

        private static bool PlacePurchase(int index, List<TradeScreenPlan.Item> buying, bool[,] occupied,
            PurchasePlacement[] placements)
        {
            if (index == buying.Count) return true;

            var item = buying[index];
            var size = item.GetOccupiedSize(item.quarterTurns);
            var preferred = new RectInt(new Vector2Int(item.cabinetCol, item.cabinetRow), size);
            if (TryCandidate(preferred)) return true;

            // Backtrack when a locally valid slot would leave a later purchase with no room.
            int maxCol = occupied.GetLength(0) - size.x;
            int maxRow = occupied.GetLength(1) - size.y;
            for (int row = 0; row <= maxRow; row++)
                for (int col = 0; col <= maxCol; col++)
                    if ((col != preferred.x || row != preferred.y) &&
                        TryCandidate(new RectInt(new Vector2Int(col, row), size)))
                        return true;
            return false;

            bool TryCandidate(RectInt cells)
            {
                if (!AreCellsFree(occupied, cells)) return false;
                MarkCells(occupied, cells, true);
                placements[index] = new PurchasePlacement(item, cells);
                if (PlacePurchase(index + 1, buying, occupied, placements)) return true;
                MarkCells(occupied, cells, false);
                return false;
            }
        }

        private static bool Fits(int width, int height, RectInt cells) =>
            cells.width > 0 && cells.height > 0 && cells.x >= 0 && cells.y >= 0 &&
            cells.width <= width && cells.height <= height &&
            cells.x <= width - cells.width && cells.y <= height - cells.height;

        private static bool AreCellsFree(bool[,] occupied, RectInt cells)
        {
            if (!Fits(occupied.GetLength(0), occupied.GetLength(1), cells)) return false;
            for (int row = cells.yMin; row < cells.yMax; row++)
                for (int col = cells.xMin; col < cells.xMax; col++)
                    if (occupied[col, row]) return false;
            return true;
        }

        private static void MarkCells(bool[,] occupied, RectInt cells, bool value)
        {
            for (int row = cells.yMin; row < cells.yMax; row++)
                for (int col = cells.xMin; col < cells.xMax; col++)
                    occupied[col, row] = value;
        }

        private static bool IsOffer(TradeScreenPlan.Item item) =>
            item != null && item.CanTrade && !item.delivered && item.Zone == TradeZone.Table && item.price > 0;
    }
}
