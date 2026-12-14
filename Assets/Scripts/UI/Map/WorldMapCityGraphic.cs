using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WyrmTavern.Map;

namespace WyrmTavern.UI.Map
{
    // One canvas mesh keeps the source drawing order. Large cities use several meshes.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WorldMapCityGraphic : MaskableGraphic
    {
        private struct InkShape
        {
            internal HumanRealmsMapShape source;
            internal Vector2[] points;
            internal int[] fill;
            internal Color32 surface, edge;
            internal Vector2[] roofUV;
            internal float roofSpan;
        }

        private const int RoofColumns = 8, RoofCellSize = 96;
        private Texture2D buildingRoofs, pavingTile;
        private bool streetEdges;
        private Vector2 cityOrigin;
        private bool blendingRoofs;
        private InkShape[] shapes;
        private float pixelsPerUnit;
        private readonly float[] opacity = new float[4];
        private static readonly Color32 Transparent = new(0, 0, 0, 0);

        // The lower-left corner of the sheet is white. Untextured fills and strokes in this
        // same batch sample UV zero so roads, roofs and courtyards retain their drawing order.
        public override Texture mainTexture => pavingTile ? pavingTile : buildingRoofs ? buildingRoofs : base.mainTexture;

        internal void Bind(HumanRealmsMapShape[] source, int start, int count, Vector2 midpoint,
            Texture2D roofs = null, Texture2D paving = null, bool casing = false)
        {
            raycastTarget = false;
            buildingRoofs = null;
            pavingTile = paving;
            streetEdges = casing;
            cityOrigin = new Vector2(-midpoint.x, midpoint.y);
            shapes = new InkShape[count];
            for (int i = 0; i < count; i++)
            {
                var item = source[start + i];
                var points = new List<Vector2>(item.points.Length / 2);
                for (int j = 0; j + 1 < item.points.Length; j += 2)
                {
                    var p = new Vector2(item.points[j] - midpoint.x, midpoint.y - item.points[j + 1]);
                    if (points.Count == 0 || (p - points[^1]).sqrMagnitude > .000001f) points.Add(p);
                }
                if (item.closed && points.Count > 1 && (points[0] - points[^1]).sqrMagnitude < .000001f)
                    points.RemoveAt(points.Count - 1);
                Palette(item.kind, item.id, out Color32 surface, out Color32 edge);
                if (item.kind == "relief")
                {
                    var pigment = new Color32((byte)(item.rgb >> 16), (byte)(item.rgb >> 8), (byte)item.rgb, 255);
                    surface = item.closed ? pigment : Transparent;
                    edge = item.closed ? Transparent : pigment;
                }
                var verts = points.ToArray();
                shapes[i] = new InkShape
                {
                    source = item, points = verts, surface = surface, edge = edge,
                    fill = item.closed && (pavingTile || surface.a > 0) ? Triangulate(verts) : null
                };
                if (item.roof > 0 && roofs && BindRoof(ref shapes[i], roofs))
                    buildingRoofs = roofs;
            }
            SetMaterialDirty();
            SetVerticesDirty();
        }

        private static bool BindRoof(ref InkShape ink, Texture2D sheet)
        {
            var item = ink.source;
            int cell = item.roof - 1, rows = sheet.height / RoofCellSize;
            if (sheet.width != RoofColumns * RoofCellSize || sheet.height % RoofCellSize != 0 ||
                cell >= RoofColumns * rows || ink.fill == null || ink.fill.Length == 0 ||
                item.roofUV == null || item.roofUV.Length != ink.points.Length * 2) return false;

            // Keep the exact surveyed polygon, including L-shaped and non-orthogonal buildings.
            var uv = new Vector2[ink.points.Length];
            for (int i = 0; i < uv.Length; i++)
            {
                float u = item.roofUV[i * 2], v = item.roofUV[i * 2 + 1];
                if (!(u >= 0 && u <= 1 && v >= 0 && v <= 1)) return false;
                uv[i] = new Vector2((cell % RoofColumns + u) / RoofColumns, 1f - (cell / RoofColumns + v) / rows);
            }
            float twiceArea = 0;
            for (int i = 1; i + 1 < ink.points.Length; i++)
                twiceArea += Cross(ink.points[0], ink.points[i], ink.points[i + 1]);
            ink.roofSpan = Mathf.Sqrt(.5f * Mathf.Abs(twiceArea));
            ink.roofUV = uv;
            if (item.rgb != 0)
                ink.surface = new Color32((byte)(item.rgb >> 16), (byte)(item.rgb >> 8), (byte)item.rgb, 255);
            return true;
        }

        internal void SetInk(float magnification, float span)
        {
            // Span is the actual city width on the canvas. Small and large cities develop at the same readable sizes.
            float a = Fade(span, 10, 65);
            float b = Fade(span, 60, 225), c = Fade(span, 150, 490), d = Fade(span, 350, 900);
            bool scaleChanged = pixelsPerUnit <= 0 ||
                Mathf.Abs(Mathf.Log(magnification / pixelsPerUnit)) > (blendingRoofs ? .02f : .10f);
            if (!scaleChanged && Mathf.Abs(opacity[0] - a) < .018f && Mathf.Abs(opacity[1] - b) < .018f &&
                Mathf.Abs(opacity[2] - c) < .018f && Mathf.Abs(opacity[3] - d) < .018f) return;
            opacity[0] = a; opacity[1] = b; opacity[2] = c; opacity[3] = d;
            pixelsPerUnit = Mathf.Max(.000001f, magnification);
            SetVerticesDirty();
        }

        internal static float Fade(float value, float from, float to) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        internal void SetGeographicInk(float magnification, float alpha)
        {
            if (pixelsPerUnit > 0 && Mathf.Abs(Mathf.Log(magnification / pixelsPerUnit)) < .07f &&
                Mathf.Abs(opacity[0] - alpha) < .015f) return;
            pixelsPerUnit = magnification;
            for (int i = 0; i < opacity.Length; i++) opacity[i] = alpha;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            blendingRoofs = false;
            if (shapes == null || pixelsPerUnit <= 0) return;
            for (int i = 0; i < shapes.Length; i++)
            {
                ref var ink = ref shapes[i];
                var source = ink.source;
                float alpha = opacity[Mathf.Clamp(source.level, 0, 3)];
                if (source.concealed || alpha < .012f || ink.points.Length < 2) continue;
                if (pavingTile || streetEdges)
                {
                    DrawPaving(mesh, ink, alpha);
                    continue;
                }
                if (ink.roofUV != null && buildingRoofs)
                {
                    // Suppress subpixel tile shimmer. Retire the simple silhouette completely
                    // at street scale, including beneath the transparent areas of the roof.
                    float span = ink.roofSpan * pixelsPerUnit;
                    blendingRoofs |= span > 6f && span < 16f;
                    if (span < 14f)
                        Fill(mesh, ink, WithAlpha(ink.surface, alpha * (1f - Fade(span, 9f, 14f))));
                    if (span > 7f)
                        Fill(mesh, ink, WithAlpha(Color.white, alpha * Fade(span, 7f, 12f)), ink.roofUV);
                    continue;
                }
                if (ink.fill != null && ink.fill.Length != 0)
                    Fill(mesh, ink, WithAlpha(ink.surface, alpha));
                if (ink.edge.a == 0) continue;
                float minPixels = source.kind switch
                {
                    "river" => 2.4f, "tributary" => 1.6f, "distributary" or "outline" => 1.30f,
                    "relief" => .85f, _ => .64f
                };
                // A line with a surveyed width occupies its true footprint as the player approaches a street.
                float width = Mathf.Max(source.width, minPixels / pixelsPerUnit);
                // The atlas traces channel centrelines; local surveys supply banks in the city drawings.
                if (source.kind == "river" || source.kind == "tributary" || source.kind == "stream" || source.kind == "distributary")
                {
                    width = Mathf.Min(width, (source.kind == "river" ? 13f : 6f) / pixelsPerUnit);
                    // The river ink stays in the water layer, below lakes and local surveyed banks.
                    float flow = alpha * Fade(width * pixelsPerUnit, 2.4f, 5.5f);
                    Ribbon(mesh, ink.points, false, width, WithAlpha(ink.edge, alpha));
                    if (flow > .001f)
                    {
                        Ribbon(mesh, ink.points, false, width, WithAlpha(new Color32(65, 120, 126, 175), flow));
                        Ribbon(mesh, ink.points, false, width * .72f, WithAlpha(new Color32(131, 185, 185, 255), flow));
                        Ribbon(mesh, ink.points, false, Mathf.Min(width * .16f, 1.3f / pixelsPerUnit),
                            WithAlpha(new Color32(191, 220, 216, 200), flow));
                    }
                    continue;
                }
                Ribbon(mesh, ink.points, source.closed, width, WithAlpha(ink.edge, alpha));
                if (!source.closed && source.kind == "road")
                    Ribbon(mesh, ink.points, false, Mathf.Max(width * .53f, width - 2f / pixelsPerUnit),
                        WithAlpha(new Color32(241, 214, 160, 255), alpha));
            }
        }

        // Tile coordinates are measured from the city anchor rather than each parcel. The
        // same stone course therefore continues across adjoining plots and street junctions.
        private readonly struct Tiling
        {
            private readonly Vector2 origin, east, north;

            internal Tiling(Vector2 anchor, Vector2 direction, float pitch)
            {
                origin = anchor;
                east = direction / pitch;
                north = Vector2.Perpendicular(east);
            }

            internal Vector2 At(Vector2 point) =>
                new(Vector2.Dot(point - origin, east), Vector2.Dot(point - origin, north));
        }

        private void DrawPaving(VertexHelper mesh, in InkShape ink, float alpha)
        {
            var s = ink.source;
            bool bridge = s.paving == 8;
            float pixel = 1f / pixelsPerUnit;
            float width = Mathf.Max(s.width, pixel * (s.paving == 7 ? 1.1f : 1.65f));
            float rim = Mathf.Clamp(pixel * .83f, width * .045f, width * .22f);
            if (streetEdges)
            {
                Ribbon(mesh, ink.points, false, width + rim, WithAlpha(new Color32(113, 81, 58, 194), alpha));
                return;
            }

            // Fade in the repeating grain only when the swatch resolves into several pixels.
            // Distant shapes use a constant sample instead of shimmering during zoom.
            float grain = Fade(s.pitch * pixelsPerUnit, 18f, 55f);
            var direction = bridge ? (ink.points[^1] - ink.points[0]).normalized : Vector2.right;
            var uv = grain > 0 ? new Tiling(cityOrigin, direction, s.pitch) : default;
            var baseInk = WithAlpha(Color.white, alpha);
            var detail = WithAlpha(Color.white, alpha * grain);
            if (s.closed)
            {
                if (ink.fill == null || ink.fill.Length == 0) return;
                if (grain < 1) Fill(mesh, ink, baseInk);
                if (grain > 0) Fill(mesh, ink, detail, tiling: uv);
                bool outline = s.kind == "outline";
                var edge = outline ? new Color32(144, 119, 101, 180) : new Color32(159, 137, 116, 84);
                Ribbon(mesh, ink.points, true, pixel * (outline ? 1.17f : .8f), WithAlpha(edge, alpha), uv);
                return;
            }

            if (bridge)
                Ribbon(mesh, ink.points, false, width + rim, WithAlpha(new Color32(128, 100, 80, 255), alpha), uv);
            if (grain < 1) Ribbon(mesh, ink.points, false, width - rim, baseInk);
            if (grain > 0) Ribbon(mesh, ink.points, false, width - rim, detail, uv);
        }

        private static void Fill(VertexHelper mesh, in InkShape ink, Color32 tint, Vector2[] uv = null, Tiling tiling = default)
        {
            int start = mesh.currentVertCount;
            for (int i = 0; i < ink.points.Length; i++)
                mesh.AddVert(ink.points[i], tint, uv == null ? tiling.At(ink.points[i]) : uv[i]);
            for (int t = 0; t < ink.fill.Length; t += 3)
                mesh.AddTriangle(start + ink.fill[t], start + ink.fill[t + 1], start + ink.fill[t + 2]);
        }

        private static Color32 WithAlpha(Color32 ink, float alpha)
        {
            ink.a = (byte)Mathf.RoundToInt(ink.a * alpha);
            return ink;
        }

        private static void Palette(string kind, string id, out Color32 surface, out Color32 edge)
        {
            switch (kind)
            {
                case "border": surface = Transparent; edge = new Color32(119, 78, 56, 133); break;
                case "maritime": surface = Transparent; edge = new Color32(83, 93, 84, 111); break;
                case "mainland": case "island":
                    surface = Transparent; edge = new Color32(85, 113, 108, 225); break;
                case "lake":
                    surface = id == "lake-01" ? new Color32(179, 205, 209, 255) : new Color32(134, 173, 174, 255);
                    edge = new Color32(99, 139, 145, 255); break;
                case "river": case "tributary": case "stream": case "distributary":
                    surface = Transparent; edge = new Color32(134, 173, 174, 255); break;
                case "sea": surface = new Color32(169, 186, 173, 255); edge = Transparent; break;
                case "bank": surface = new Color32(222, 201, 156, 255); edge = Transparent; break;
                case "estuary": case "channel": surface = new Color32(134, 173, 174, 255); edge = Transparent; break;
                case "outline": surface = new Color32(216, 188, 144, 239); edge = new Color32(93, 68, 48, 242); break;
                case "water": surface = new Color32(142, 177, 175, 246); edge = new Color32(82, 121, 124, 210); break;
                case "forest": surface = new Color32(152, 163, 121, 238); edge = new Color32(106, 124, 91, 154); break;
                case "field": surface = new Color32(203, 186, 131, 225); edge = new Color32(142, 131, 91, 152); break;
                case "terrain": surface = new Color32(214, 201, 159, 224); edge = new Color32(154, 133, 93, 115); break;
                case "district": surface = new Color32(218, 183, 135, 192); edge = new Color32(140, 109, 76, 148); break;
                case "road": surface = Transparent; edge = new Color32(128, 94, 64, 245); break;
                case "lane": surface = Transparent; edge = new Color32(158, 122, 81, 230); break;
                case "wall": surface = Transparent; edge = new Color32(84, 70, 59, 250); break;
                case "bridge": case "quay": surface = new Color32(182, 150, 111, 255); edge = new Color32(99, 81, 63, 244); break;
                case "stair": surface = new Color32(201, 189, 163, 253); edge = new Color32(130, 106, 78, 245); break;
                case "landmark": surface = new Color32(177, 120, 83, 255); edge = new Color32(99, 66, 48, 248); break;
                default:
                    uint hash = 0;
                    if (id != null) foreach (char ch in id) hash = hash * 31 + ch;
                    byte variation = (byte)(hash % 18);
                    surface = new Color32((byte)(177 + variation), (byte)(135 + variation), (byte)(104 + variation), 255);
                    edge = new Color32(107, 77, 60, 244);
                    break;
            }
        }

        internal static void Ribbon(VertexHelper mesh, Vector2[] points, bool closed, float width, Color32 ink) =>
            Ribbon(mesh, points, closed, width, ink, default);

        private static void Ribbon(VertexHelper mesh, Vector2[] points, bool closed, float width, Color32 ink, Tiling tiling)
        {
            int n = points.Length, start = mesh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                Vector2 point = points[i];
                Vector2 before = i == 0 && !closed ? points[1] - point : point - points[(i + n - 1) % n];
                Vector2 after = i == n - 1 && !closed ? before : points[(i + 1) % n] - point;
                Vector2 normal = Vector2.Perpendicular(after.normalized);
                Vector2 bisector = (Vector2.Perpendicular(before.normalized) + normal).normalized;
                if (bisector.sqrMagnitude < .01f) bisector = normal;
                Vector2 h = bisector * (.5f * width / Mathf.Max(.50f, Vector2.Dot(normal, bisector)));
                mesh.AddVert(point - h, ink, tiling.At(point - h));
                mesh.AddVert(point + h, ink, tiling.At(point + h));
            }
            for (int i = 0; i < (closed ? n : n - 1); i++)
            {
                int a = start + i * 2, b = start + ((i + 1) % n) * 2;
                mesh.AddTriangle(a, a + 1, b); mesh.AddTriangle(a + 1, b + 1, b);
            }
        }

        private static float Cross(Vector2 a, Vector2 b, Vector2 c) =>
            (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        internal static int[] Triangulate(Vector2[] points)
        {
            if (points.Length < 3) return null;
            float area = 0f;
            for (int i = 1; i < points.Length - 1; i++) area += Cross(points[0], points[i], points[i + 1]);
            if (Mathf.Abs(area) < .00001f) return null;
            var ring = new List<int>(points.Length);
            for (int i = 0; i < points.Length; i++) ring.Add(area > 0 ? i : points.Length - 1 - i);
            var triangles = new List<int>((points.Length - 2) * 3);
            while (ring.Count > 2)
            {
                bool cut = false;
                for (int i = 0; i < ring.Count; i++)
                {
                    int a = ring[(i + ring.Count - 1) % ring.Count], b = ring[i], c = ring[(i + 1) % ring.Count];
                    float turn = Cross(points[a], points[b], points[c]);
                    if (Mathf.Abs(turn) < .00001f) { ring.RemoveAt(i); cut = true; break; }
                    if (turn < 0) continue;
                    bool clear = true;
                    foreach (int j in ring)
                    {
                        if (j == a || j == b || j == c) continue;
                        // A vertex on the proposed diagonal also blocks this ear. Cutting through
                        // it folds the remaining ring and paints the same piece of a slope twice.
                        if (Cross(points[a], points[b], points[j]) < 0 || Cross(points[b], points[c], points[j]) < 0 ||
                            Cross(points[c], points[a], points[j]) < 0) continue;
                        if (points[j].Equals(points[a]) || points[j].Equals(points[b]) || points[j].Equals(points[c])) continue;
                        clear = false;
                        break;
                    }
                    if (!clear) continue;
                    triangles.Add(a); triangles.Add(b); triangles.Add(c); ring.RemoveAt(i); cut = true; break;
                }
                if (!cut) break;
            }
            return triangles.ToArray();
        }
    }
}
