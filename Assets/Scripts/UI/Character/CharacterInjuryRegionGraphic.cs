using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WyrmTavern.Characters;

namespace WyrmTavern.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CharacterInjuryRegionGraphic : MaskableGraphic, ICanvasRaycastFilter
    {
        private Vector2[][] shapes;
        private int[][] triangles;
        private Rect source;
        private bool injured;
        private bool stacked;
        private bool selected;
        private bool icon;
        private bool tail;

        public void Configure(BodyPartInjury injury, bool asIcon = false)
        {
            var regions = CharacterInjuryLayout.Shapes(injury.BodyPart);
            // A side icon shows one hand or foot; both are drawn on the body and share the same injury.
            shapes = asIcon && (injury.BodyPart == BodyPart.Hands || injury.BodyPart == BodyPart.Feet)
                ? new[] { regions[0] } : regions;
            triangles = new int[shapes.Length][];
            for (int i = 0; i < shapes.Length; i++)
                triangles[i] = Triangulate(shapes[i]);
            injured = injury.InjuryProgress > 0 || injury.InjuryStackCount > 0;
            stacked = injury.InjuryStackCount > 0;
            tail = injury.BodyPart == BodyPart.Tail;
            icon = asIcon;
            source = asIcon ? IconBounds(shapes) : new Rect(0, 0, 192, 320);
            raycastTarget = !asIcon;
            canvasRenderer.cullTransparentMesh = false;
            SetVerticesDirty();
        }

        public void Select(bool active)
        {
            selected = active;
            SetVerticesDirty();
        }

        private static Rect IconBounds(Vector2[][] contours)
        {
            Vector2 minimum = contours[0][0], maximum = minimum;
            foreach (var contour in contours)
                foreach (var p in contour)
                {
                    minimum = Vector2.Min(minimum, p);
                    maximum = Vector2.Max(maximum, p);
                }
            var center = (minimum + maximum) * .5f;
            float size = Mathf.Max(maximum.x - minimum.x, maximum.y - minimum.y) * 1.23f;
            return new Rect(center - Vector2.one * (size * .5f), Vector2.one * size);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (shapes == null) return;
            Color32 outline = injured ? new Color32(217, 112, 77, 255) : new Color32(130, 114, 94, 215);
            Color32 fill = injured ? new Color32(212, 92, 65, stacked ? (byte)69 : (byte)41) : new Color32(135, 109, 73, 31);
            if (icon || selected || tail)
            {
                if (selected) outline = injured ? new Color32(249, 147, 97, 255) : new Color32(215, 184, 136, 255);
                if (icon)
                {
                    outline = injured ? new Color32(145, 47, 34, 255) : new Color32(92, 78, 63, 255);
                    fill.a = injured ? (byte)150 : (byte)100;
                }
            }
            else if (!injured)
            {
                outline.a = 0;
                fill.a = 0;
            }
            float width = icon ? 1.35f : selected ? 2.8f : 1.85f;
            for (int i = 0; i < shapes.Length; i++)
            {
                var contour = shapes[i];
                var area = rectTransform.rect;
                Vector2 Local(Vector2 v) => new Vector2(
                    area.xMin + (v.x - source.xMin) / source.width * area.width,
                    area.yMax - (v.y - source.yMin) / source.height * area.height);
                int start = mesh.currentVertCount;
                foreach (var point in contour) mesh.AddVert(Local(point), fill, Vector2.zero);
                var indices = triangles[i];
                for (int n = 0; n < indices.Length; n += 3)
                    mesh.AddTriangle(start + indices[n], start + indices[n + 1], start + indices[n + 2]);
                int edge = mesh.currentVertCount;
                for (int n = 0; n < contour.Length; n++)
                {
                    var here = Local(contour[n]);
                    var previous = Local(contour[(n + contour.Length - 1) % contour.Length]);
                    var next = Local(contour[(n + 1) % contour.Length]);
                    var before = Vector2.Perpendicular(here - previous).normalized;
                    var after = Vector2.Perpendicular(next - here).normalized;
                    var bisector = (before + after).normalized;
                    var offset = bisector * (.5f * width / Mathf.Max(.4f, Vector2.Dot(bisector, after)));
                    mesh.AddVert(here - offset, outline, Vector2.zero);
                    mesh.AddVert(here + offset, outline, Vector2.zero);
                }
                for (int n = 0; n < contour.Length; n++)
                {
                    int a = edge + n * 2, b = edge + (n + 1) % contour.Length * 2;
                    mesh.AddTriangle(a, a + 1, b);
                    mesh.AddTriangle(a + 1, b + 1, b);
                }
            }
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (icon || shapes == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform, screenPoint, eventCamera, out var local)) return false;
            var area = rectTransform.rect;
            if (!area.Contains(local)) return false;
            var p = new Vector2((local.x - area.xMin) * 192 / area.width, (area.yMax - local.y) * 320 / area.height);
            for (int i = 0; i < shapes.Length; i++)
            {
                var indices = triangles[i];
                var contour = shapes[i];
                for (int n = 0; n < indices.Length; n += 3)
                    if (InTriangle(p, contour[indices[n]], contour[indices[n + 1]], contour[indices[n + 2]])) return true;
            }
            return false;
        }

        private static float Cross(Vector2 a, Vector2 b, Vector2 p) =>
            (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

        private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c) =>
            Cross(a, b, p) >= 0 && Cross(b, c, p) >= 0 && Cross(c, a, p) >= 0;

        // The chest and abdomen have curved, concave borders. Triangulate once for both rendering and picking.
        private static int[] Triangulate(Vector2[] contour)
        {
            var remaining = new List<int>(contour.Length);
            var indices = new List<int>((contour.Length - 2) * 3);
            for (int i = 0; i < contour.Length; i++) remaining.Add(i);
            while (remaining.Count > 2)
            {
                bool found = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int a = remaining[(i + remaining.Count - 1) % remaining.Count];
                    int b = remaining[i];
                    int c = remaining[(i + 1) % remaining.Count];
                    if (Cross(contour[a], contour[b], contour[c]) <= 0) continue;
                    bool clear = true;
                    foreach (int k in remaining)
                        if (k != a && k != b && k != c && InTriangle(contour[k], contour[a], contour[b], contour[c]))
                        {
                            clear = false;
                            break;
                        }
                    if (!clear) continue;
                    indices.Add(a); indices.Add(b); indices.Add(c);
                    remaining.RemoveAt(i);
                    found = true;
                    break;
                }
                if (!found) break;
            }
            return indices.ToArray();
        }
    }
}
