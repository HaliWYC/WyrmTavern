using UnityEngine;
using UnityEngine.UI;
using WyrmTavern.Map;

namespace WyrmTavern.UI.Map
{
    /// <summary>One ordered batch of survey paths, forest plots or pixel symbols in the map viewport.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WorldMapTerrainGraphic : MaskableGraphic
    {
        private const int VertexBudget = 60000;
        private const int Columns = 8, Rows = 4;
        private const float MaxSize = 112f;

        private struct Path
        {
            internal HumanRealmsTerrainPath data;
            internal Vector2 lo, hi;
            internal Vector2[] projected;
            internal int[] triangles;
        }

        // Adjacent strokes generally belong to one city. Skip groups without reordering the paint.
        private const int StrokesPerGroup = 64;
        private struct StrokeGroup
        {
            public Vector2 lo, hi;
            public float width, minPx;
        }

        private StrokeGroup[] groups;
        private HumanRealmsTerrainBand band;
        private Path[] paths;
        private float[] groves;
        private Texture2D sheet;
        private int first, end;
        private bool northToSouth;
        private Vector2 center, lo, hi;
        private float pixels, opacity;
        public override Texture mainTexture => sheet ? sheet : base.mainTexture;

        internal int BindGroves(HumanRealmsTerrainBand source, int start, Texture2D page)
        {
            band = source;
            sheet = page;
            groves = source.groves;
            first = start;
            // Eight numbers specify a complete forest plot. One plot still takes four vertices.
            end = Mathf.Min(start + VertexBudget / 4 * 8, groves.Length / 8 * 8);
            return end;
        }

        internal int BindSymbols(HumanRealmsTerrainBand source, int start, Texture2D symbols)
        {
            band = source;
            sheet = symbols;
            first = start;
            // Four numbers per symbol, four vertices per quad.
            end = Mathf.Min(start + VertexBudget, source.icons.Length / 4 * 4);
            northToSouth = true;
            for (int i = first + 4; i < end; i += 4)
                if (source.icons[i + 2] < source.icons[i - 2])
                {
                    northToSouth = false;
                    break;
                }
            return end;
        }

        internal int BindPaths(HumanRealmsTerrainBand source, int start)
        {
            band = source;
            int limit = start, vertices = 0;
            while (limit < source.paths.Length)
            {
                var path = source.paths[limit];
                // Filled paths share one vertex per point, joined strokes need a pair.
                int cost = path?.points?.Length ?? 0;
                if (path?.closed == true) cost /= 2;
                if (vertices + cost > VertexBudget) break;
                vertices += cost;
                limit++;
            }
            if (limit == start)
            {
                Debug.LogError($"地形路径 {start} 超出单网格顶点上限，请在制图时拆分。", this);
                return start + 1;
            }
            paths = new Path[limit - start];
            groups = new StrokeGroup[(paths.Length + StrokesPerGroup - 1) / StrokesPerGroup];
            for (int j = 0; j < groups.Length; j++)
            {
                groups[j].lo = Vector2.positiveInfinity;
                groups[j].hi = Vector2.negativeInfinity;
            }
            for (int i = start; i < limit; i++)
            {
                var path = source.paths[i];
                if (path?.points == null || path.points.Length < (path.closed ? 6 : 4)) continue;
                ref var item = ref paths[i - start];
                item.data = path;
                item.lo = Vector2.positiveInfinity;
                item.hi = Vector2.negativeInfinity;
                for (int j = 0; j + 1 < path.points.Length; j += 2)
                {
                    var p = new Vector2(path.points[j], path.points[j + 1]);
                    item.lo = Vector2.Min(item.lo, p);
                    item.hi = Vector2.Max(item.hi, p);
                }
                ref var group = ref groups[(i - start) / StrokesPerGroup];
                group.lo = Vector2.Min(group.lo, item.lo);
                group.hi = Vector2.Max(group.hi, item.hi);
                group.width = Mathf.Max(group.width, path.width);
                group.minPx = Mathf.Max(group.minPx, path.minPx);
            }
            return limit;
        }

        internal void SetView(Vector2 origin, Vector2 min, Vector2 max, float scale, float zoom)
        {
            float fadeIn = band.end > 0 ? WorldMapCityGraphic.Fade(zoom, band.start, band.end) : 1f;
            float fadeOut = band.stop > 0 ? WorldMapCityGraphic.Fade(zoom, band.fade, band.stop) : 0f;
            opacity = fadeIn * (1f - fadeOut) * band.opacity;
            bool visible = opacity > .001f;
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
            if (!visible) return;
            center = origin;
            lo = min;
            hi = max;
            pixels = scale;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (pixels <= 0f || opacity <= 0f) return;
            if (groves != null) DrawGroves(mesh);
            else if (sheet) DrawSymbols(mesh);
            else if (paths != null)
                for (int g = 0; g < groups.Length; g++)
                {
                    ref var group = ref groups[g];
                    float pad = Mathf.Max(group.width, group.minPx / pixels);
                    if (group.hi.x + pad < lo.x || group.lo.x - pad > hi.x ||
                        group.hi.y + pad < lo.y || group.lo.y - pad > hi.y) continue;
                    int endAt = Mathf.Min(paths.Length, (g + 1) * StrokesPerGroup);
                    for (int i = g * StrokesPerGroup; i < endAt; i++) DrawPath(mesh, ref paths[i]);
                }
        }

        private void DrawPath(VertexHelper mesh, ref Path path)
        {
            var line = path.data;
            if (line == null) return;
            float width = line.closed ? 0f : Mathf.Max(line.minPx, line.width * pixels);
            if (line.maxPx > 0) width = Mathf.Min(width, line.maxPx);
            // The joined ribbon's mitres reach up to one full stroke width past the centreline.
            float pad = width / pixels;
            if (path.hi.x + pad < lo.x || path.lo.x - pad > hi.x ||
                path.hi.y + pad < lo.y || path.lo.y - pad > hi.y) return;
            if (path.projected == null)
            {
                path.projected = new Vector2[line.points.Length / 2];
                if (line.closed)
                {
                    // Triangulate once at a fixed local scale, independent of the first zoom used to visit.
                    Project(line.points, path.projected, path.lo, 256f);
                    path.triangles = WorldMapCityGraphic.Triangulate(path.projected);
                }
            }
            Project(line.points, path.projected, center, pixels);
            Color32 ink = new((byte)(line.rgb >> 16), (byte)(line.rgb >> 8), (byte)line.rgb,
                (byte)Mathf.RoundToInt(255 * opacity * line.alpha));
            if (!line.closed)
            {
                WorldMapCityGraphic.Ribbon(mesh, path.projected, false, width, ink);
                return;
            }
            if (path.triangles == null) return;
            int offset = mesh.currentVertCount;
            foreach (var point in path.projected) mesh.AddVert(point, ink, Vector2.zero);
            for (int t = 0; t < path.triangles.Length; t += 3)
                mesh.AddTriangle(offset + path.triangles[t], offset + path.triangles[t + 1], offset + path.triangles[t + 2]);
        }

        private static void Project(float[] points, Vector2[] output, Vector2 origin, float scale)
        {
            for (int i = 0; i < output.Length; i++)
                output[i] = new Vector2((points[2 * i] - origin.x) * scale, (origin.y - points[2 * i + 1]) * scale);
        }

        private void DrawGroves(VertexHelper mesh)
        {
            if (!sheet) return;
            float texelX = 1f / sheet.width, texelY = 1f / sheet.height;
            Color32 tint = new(255, 255, 255, (byte)Mathf.RoundToInt(255 * opacity));
            for (int i = first; i < end; i += 8)
            {
                float x = groves[i], y = groves[i + 1], w = groves[i + 2], h = groves[i + 3];
                if (w <= 0 || h <= 0 || x > hi.x || y > hi.y || x + w < lo.x || y + h < lo.y) continue;
                float sx = groves[i + 4], sy = groves[i + 5], sw = groves[i + 6], sh = groves[i + 7];
                if (sx < 0 || sy < 0 || sw <= 0 || sh <= 0 || sx + sw > sheet.width || sy + sh > sheet.height)
                    continue;

                // Match the land footprint at every zoom. Atlas pixels start at the top, Unity UVs at the bottom.
                AddQuad(mesh, (x - center.x) * pixels, (center.y - y) * pixels, w * pixels, h * pixels,
                    sx * texelX, 1f - sy * texelY, (sx + sw) * texelX, 1f - (sy + sh) * texelY, tint);
            }
        }

        private void DrawSymbols(VertexHelper mesh)
        {
            var symbols = band.icons;
            float margin = MaxSize * .5f / pixels;
            // Preserve the artist's paint order. Sorted surveys can skip entire off-screen rows.
            int start = first;
            if (northToSouth)
            {
                int high = end;
                while (start < high)
                {
                    int mid = start + (high - start) / 8 * 4;
                    if (symbols[mid + 2] < lo.y - margin) start = mid + 4;
                    else high = mid;
                }
            }
            for (int i = start; i < end; i += 4)
            {
                float x = symbols[i + 1], y = symbols[i + 2];
                if (northToSouth && y > hi.y + margin) break;
                if (x < lo.x - margin || x > hi.x + margin || y < lo.y - margin || y > hi.y + margin) continue;
                float w = symbols[i + 3];
                float size = Mathf.Min(MaxSize, Mathf.Abs(w) * pixels);
                float pad = size * .5f / pixels;
                if (size <= 2 || x + pad < lo.x || x - pad > hi.x || y + pad < lo.y || y - pad > hi.y) continue;
                int cell = (int)symbols[i];
                if (cell < 0 || cell >= Columns * Rows) continue;
                float u = (cell % Columns) / (float)Columns, v = 1f - (cell / Columns) / (float)Rows;
                float right = u + 1f / Columns, bottom = v - 1f / Rows;
                if (w < 0) (u, right) = (right, u);
                float left = (x - center.x) * pixels - size * .5f;
                float top = (center.y - y) * pixels + size * .5f;
                float alpha = opacity * WorldMapCityGraphic.Fade(size, 2f, 6f);
                Color32 tint = new(255, 255, 255, (byte)Mathf.RoundToInt(255 * alpha));
                AddQuad(mesh, left, top, size, size, u, v, right, bottom, tint);
            }
        }

        private static void AddQuad(VertexHelper mesh, float left, float top, float width, float height,
            float u, float v, float right, float bottom, Color32 tint)
        {
            int at = mesh.currentVertCount;
            mesh.AddVert(new Vector2(left, top), tint, new Vector2(u, v));
            mesh.AddVert(new Vector2(left + width, top), tint, new Vector2(right, v));
            mesh.AddVert(new Vector2(left + width, top - height), tint, new Vector2(right, bottom));
            mesh.AddVert(new Vector2(left, top - height), tint, new Vector2(u, bottom));
            mesh.AddTriangle(at, at + 1, at + 2);
            mesh.AddTriangle(at, at + 2, at + 3);
        }
    }
}
