using UnityEngine;
using UnityEngine.UI;
using WyrmTavern.Characters;

namespace WyrmTavern.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CharacterRadarGraphic : MaskableGraphic
    {
        private readonly int[] scores = new int[6];
        private int maximum = 20;
        private static readonly Color32 GridColor = new(98, 78, 57, 127);
        private static readonly Color32 FillColor = new(155, 80, 47, 100);
        private static readonly Color32 EdgeColor = new(115, 56, 35, 255);

        internal void SetScores(CharacterAttributes attributes)
        {
            scores[0] = attributes.Strength;
            scores[1] = attributes.Dexterity;
            scores[2] = attributes.Intelligence;
            scores[3] = attributes.Constitution;
            scores[4] = attributes.Perception;
            scores[5] = attributes.Willpower;
            maximum = Mathf.Max(20, Mathf.Max(scores));
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var area = rectTransform.rect;
            var center = area.center;
            float radius = Mathf.Min(area.width, area.height) * .48f;
            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;
                Vector2 axis = Axis(i) * radius;
                Vector2 nextAxis = Axis(next) * radius;
                for (int ring = 1; ring <= 4; ring++)
                {
                    float size = ring * .25f;
                    Line(mesh, center + axis * size, center + nextAxis * size, 1.5f, GridColor);
                }
                Line(mesh, center, center + axis, 1f, GridColor);
                Vector2 a = center + axis * ((float)scores[i] / maximum);
                Vector2 b = center + nextAxis * ((float)scores[next] / maximum);
                int index = mesh.currentVertCount;
                mesh.AddVert(center, FillColor, Vector2.zero);
                mesh.AddVert(a, FillColor, Vector2.zero);
                mesh.AddVert(b, FillColor, Vector2.zero);
                mesh.AddTriangle(index, index + 1, index + 2);
                Line(mesh, a, b, 3f, EdgeColor);
                Line(mesh, a - Vector2.right * 2, a + Vector2.right * 2, 4f, EdgeColor);
            }
        }

        private static Vector2 Axis(int i)
        {
            float radians = i * Mathf.PI / 3f;
            return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
        }

        private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 tint)
        {
            var normal = Vector2.Perpendicular(b - a).normalized * (width / 2f);
            int i = mesh.currentVertCount;
            mesh.AddVert(a - normal, tint, Vector2.zero);
            mesh.AddVert(a + normal, tint, Vector2.zero);
            mesh.AddVert(b + normal, tint, Vector2.zero);
            mesh.AddVert(b - normal, tint, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i + 2, i + 3, i);
        }
    }
}
