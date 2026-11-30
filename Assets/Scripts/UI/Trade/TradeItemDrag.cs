using UnityEngine;
using UnityEngine.UI;

namespace WyrmTavern.FerryLanding
{
    internal sealed class TradeItemDrag
    {
        private static readonly Color ValidFill = new Color32(106, 169, 106, 86);
        private static readonly Color ValidEdge = new Color32(156, 205, 128, 235);
        private static readonly Color InvalidFill = new Color32(168, 55, 47, 94);
        private static readonly Color InvalidEdge = new Color32(213, 88, 68, 238);
        private static readonly Color ValidGhost = new Color32(255, 255, 255, 218);
        private static readonly Color InvalidGhost = new Color32(255, 184, 173, 187);
        private static readonly TradeZone[] DragZones = { TradeZone.GuestStock, TradeZone.Table, TradeZone.Cabinet };

        private readonly TradeScreenPlan plan;
        private readonly TradeDeal deal;
        private readonly RawImage[] wares;
        private readonly Vector2 designSize;
        private readonly Image footprint;
        private readonly Image[] footprintEdges;
        private readonly RawImage ghost;

        private int activeIndex = -1;
        private int quarterTurns;
        private bool flipped;
        private Vector2 grip;
        private Color sourceTint;

        public bool Active => activeIndex >= 0;

        private readonly struct Candidate
        {
            public TradeZone Zone { get; }
            public Vector2Int Origin { get; }
            public Rect Pixels { get; }
            public bool IsValid { get; }

            public Candidate(TradeZone zone, Vector2Int origin, Rect pixels, bool isValid)
            {
                Zone = zone;
                Origin = origin;
                Pixels = pixels;
                IsValid = isValid;
            }
        }

        public TradeItemDrag(RectTransform frame, TradeScreenPlan plan, TradeDeal deal, RawImage[] wares)
        {
            this.plan = plan;
            this.deal = deal;
            this.wares = wares;
            designSize = new Vector2(plan.width, plan.height);

            var highlight = new GameObject("Trade Drag Footprint", typeof(RectTransform), typeof(Image));
            highlight.transform.SetParent(frame, false);
            footprint = highlight.GetComponent<Image>();
            footprint.raycastTarget = false;
            var horizontal = new Vector2(0f, 2f);
            var vertical = new Vector2(2f, 0f);
            footprintEdges = new[]
            {
                AddEdge(Vector2.zero, Vector2.right, Vector2.zero, horizontal),
                AddEdge(Vector2.up, Vector2.one, -horizontal, Vector2.zero),
                AddEdge(Vector2.zero, Vector2.up, Vector2.zero, vertical),
                AddEdge(Vector2.right, Vector2.one, -vertical, Vector2.zero)
            };
            footprint.gameObject.SetActive(false);

            var preview = new GameObject("Trade Drag Ghost", typeof(RectTransform), typeof(RawImage));
            preview.transform.SetParent(frame, false);
            ghost = preview.GetComponent<RawImage>();
            ghost.raycastTarget = false;
            ghost.gameObject.SetActive(false);
        }

        public bool HandlePointer(Vector2 point, bool inFrame, bool blocked, bool pressed, bool down,
            bool rotateLeft, bool rotateRight, bool mirror, out bool moved)
        {
            moved = false;
            if (!Active && (!inFrame || blocked || !pressed || !TryGrab(point)))
                return false;

            if (down)
            {
                int turn = (rotateRight ? 1 : 0) - (rotateLeft ? 1 : 0);
                if (turn != 0) Rotate(turn);
                if (mirror) Mirror();
            }

            var size = plan.items[activeIndex].GetOccupiedSize(quarterTurns);
            Vector2 pixelSize = (Vector2)size * plan.cell;
            var freePixels = new Rect(point - Vector2.Scale(grip, pixelSize), pixelSize);
            Candidate candidate = default;
            bool hasCandidate = inFrame && !blocked && TryCandidate(point, freePixels, out candidate);

            if (down)
            {
                RefreshPreview(freePixels, hasCandidate, candidate);
            }
            else
            {
                if (hasCandidate && candidate.IsValid && Changed(candidate))
                {
                    moved = deal.TryPlaceItem(activeIndex, candidate.Zone, candidate.Origin.x,
                        candidate.Origin.y, quarterTurns, flipped);
                }
                Cancel();
            }
            return true;
        }

        public void Cancel()
        {
            if (!Active) return;

            wares[activeIndex].color = sourceTint;
            ghost.gameObject.SetActive(false);
            footprint.gameObject.SetActive(false);
            activeIndex = -1;
        }

        public static Rect GetCells(TradeScreenPlan plan, TradeScreenPlan.Item item)
        {
            var grid = plan.GetGrid(item.Zone);
            var cells = item.OccupiedCells;
            return new Rect(grid.x + cells.x * plan.cell, grid.y + cells.y * plan.cell,
                cells.width * plan.cell, cells.height * plan.cell);
        }

        public static void PlaceItem(RawImage image, Vector2 designSize, Rect cells, int quarterTurns, bool flipped)
        {
            var texture = image.texture;
            if (!texture) return;

            bool rotatedAcross = (quarterTurns & 1) != 0;
            Vector2 capacity = rotatedAcross ? new Vector2(cells.height, cells.width) : cells.size;
            capacity -= Vector2.one * 3f;
            float scale = Mathf.Max(0f, Mathf.Min(capacity.x / texture.width, capacity.y / texture.height));
            var size = new Vector2(texture.width, texture.height) * scale;
            Place(image.rectTransform, designSize, new Rect(cells.center - size * .5f, size));
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f * (quarterTurns & 3));

            // Rotate the source UV mapping too, so a flip always reads as a screen-space mirror.
            bool flipX = flipped && !rotatedAcross;
            bool flipY = flipped && rotatedAcross;
            image.uvRect = new Rect(flipX ? 1f : 0f, flipY ? 1f : 0f,
                flipX ? -1f : 1f, flipY ? -1f : 1f);
        }

        public int ItemIndexAt(Vector2 point)
        {
            for (int i = wares.Length - 1; i >= 0; i--)
            {
                var item = plan.items[i];
                if (wares[i].isActiveAndEnabled && !item.delivered && GetCells(plan, item).Contains(point))
                    return i;
            }
            return -1;
        }

        private bool TryGrab(Vector2 point)
        {
            activeIndex = ItemIndexAt(point);
            if (!Active) return false;

            var image = wares[activeIndex];
            var item = plan.items[activeIndex];
            var cells = GetCells(plan, item);
            quarterTurns = item.quarterTurns & 3;
            flipped = item.flipped;
            grip = new Vector2((point.x - cells.xMin) / cells.width, (point.y - cells.yMin) / cells.height);
            sourceTint = image.color;
            image.color = new Color(sourceTint.r, sourceTint.g, sourceTint.b, 0f);
            ghost.texture = image.texture;
            footprint.transform.SetAsLastSibling();
            ghost.transform.SetAsLastSibling();
            ghost.gameObject.SetActive(true);
            return true;
        }

        private void Rotate(int turn)
        {
            grip = turn > 0 ? new Vector2(1f - grip.y, grip.x) : new Vector2(grip.y, 1f - grip.x);
            // A rotation applied to an already mirrored image reverses its stored turn.
            quarterTurns = (quarterTurns + (flipped ? -turn : turn)) & 3;
        }

        private void Mirror()
        {
            flipped = !flipped;
            grip.x = 1f - grip.x;
        }

        private bool TryCandidate(Vector2 point, Rect freePixels, out Candidate candidate)
        {
            foreach (TradeZone zone in DragZones)
            {
                var grid = GridPixels(plan.GetGrid(zone));
                if (!grid.Contains(point)) continue;

                var cells = Vector2Int.RoundToInt((freePixels.position - grid.position) / plan.cell);
                var snappedPixels = new Rect(grid.position + (Vector2)cells * plan.cell, freePixels.size);
                bool valid = deal.CanPlaceItem(activeIndex, zone, cells.x, cells.y, quarterTurns, flipped);
                candidate = new Candidate(zone, cells, snappedPixels, valid);
                return true;
            }
            candidate = default;
            return false;
        }

        private bool Changed(Candidate candidate)
        {
            var item = plan.items[activeIndex];
            return item.Zone != candidate.Zone || item.OccupiedCells.position != candidate.Origin ||
                item.quarterTurns != quarterTurns || item.flipped != flipped;
        }

        private void RefreshPreview(Rect freePixels, bool hasCandidate, Candidate candidate)
        {
            bool valid = hasCandidate && candidate.IsValid;
            ghost.color = valid ? ValidGhost : InvalidGhost;
            PlaceItem(ghost, designSize, freePixels, quarterTurns, flipped);
            footprint.gameObject.SetActive(hasCandidate);
            if (!hasCandidate) return;

            footprint.color = valid ? ValidFill : InvalidFill;
            var edgeColor = valid ? ValidEdge : InvalidEdge;
            foreach (var edge in footprintEdges) edge.color = edgeColor;
            Place(footprint.rectTransform, designSize, candidate.Pixels);
        }

        private Image AddEdge(Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            var edge = new GameObject("Footprint Edge", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rect = edge.rectTransform;
            rect.SetParent(footprint.rectTransform, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            edge.raycastTarget = false;
            return edge;
        }

        private Rect GridPixels(TradeScreenPlan.GridArea grid) => grid == null
            ? default : new Rect(grid.x, grid.y, grid.cols * plan.cell, grid.rows * plan.cell);

        private static void Place(RectTransform rect, Vector2 designSize, Rect pixels)
        {
            rect.anchorMin = new Vector2(pixels.xMin / designSize.x, 1f - pixels.yMax / designSize.y);
            rect.anchorMax = new Vector2(pixels.xMax / designSize.x, 1f - pixels.yMin / designSize.y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
