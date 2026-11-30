using UnityEngine;
using UnityEngine.UI;

namespace DoNotStray
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SurvivorRadarChart : Graphic
    {
        const int AxisCount = 5;
        const float GridThickness = 1.5f;
        const float AxisThickness = 1f;
        const float OutlineThickness = 2.5f;

        readonly float[] values = new float[AxisCount];
        Color gridColor = new Color(0.32f, 0.48f, 0.29f, 0.68f);
        Color fillColor = new Color(0.35f, 0.69f, 0.53f, 0.34f);
        Color outlineColor = new Color(0.57f, 0.84f, 0.56f, 1f);

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            color = Color.white;
        }

        public void SetValues(float luck, float escape, float firewood, float water, float food)
        {
            values[0] = Mathf.Clamp01(luck / 100f);
            values[1] = Mathf.Clamp01(escape / 100f);
            values[2] = Mathf.Clamp01(firewood);
            values[3] = Mathf.Clamp01(water);
            values[4] = Mathf.Clamp01(food);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            Vector2 center = rect.center;
            float radius = Mathf.Min(rect.width, rect.height) * 0.43f;
            if (radius <= 0f)
                return;

            Vector2[] outer = new Vector2[AxisCount];
            for (int i = 0; i < AxisCount; i++)
                outer[i] = Point(center, radius, i);

            for (int ring = 1; ring <= 3; ring++)
            {
                float ringRadius = radius * ring / 3f;
                for (int i = 0; i < AxisCount; i++)
                    AddLine(vh, Point(center, ringRadius, i), Point(center, ringRadius, (i + 1) % AxisCount), GridThickness, gridColor);
            }

            for (int i = 0; i < AxisCount; i++)
                AddLine(vh, center, outer[i], AxisThickness, gridColor);

            Vector2[] data = new Vector2[AxisCount];
            for (int i = 0; i < AxisCount; i++)
                data[i] = center + (outer[i] - center) * values[i];

            for (int i = 0; i < AxisCount; i++)
                AddTriangle(vh, center, data[i], data[(i + 1) % AxisCount], fillColor);
            for (int i = 0; i < AxisCount; i++)
                AddLine(vh, data[i], data[(i + 1) % AxisCount], OutlineThickness, outlineColor);
        }

        static Vector2 Point(Vector2 center, float radius, int index)
        {
            float angle = Mathf.Deg2Rad * (90f - index * 72f);
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        static void AddTriangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int start = vh.currentVertCount;
            AddVertex(vh, a, color);
            AddVertex(vh, b, color);
            AddVertex(vh, c, color);
            vh.AddTriangle(start, start + 1, start + 2);
        }

        static void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color color)
        {
            Vector2 direction = b - a;
            if (direction.sqrMagnitude < 0.001f)
                return;
            Vector2 normal = new Vector2(-direction.y, direction.x).normalized * thickness * 0.5f;
            int start = vh.currentVertCount;
            AddVertex(vh, a - normal, color);
            AddVertex(vh, a + normal, color);
            AddVertex(vh, b + normal, color);
            AddVertex(vh, b - normal, color);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

        static void AddVertex(VertexHelper vh, Vector2 position, Color color)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.position = position;
            vertex.color = color;
            vh.AddVert(vertex);
        }
    }
}
