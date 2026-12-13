using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Помощник для процедурной сборки мешей: накапливает копии примитивов Unity
/// с трансформациями и вершинными цветами, потом склеивает всё в один меш.
/// Используется для деревьев, камней и травы (один рендерер на всю пачку).
/// </summary>
public static class ProceduralMesh
{
    private static readonly Dictionary<PrimitiveType, Mesh> _templates = new Dictionary<PrimitiveType, Mesh>();

    /// <summary>Копия стандартного примитива Unity (куб/цилиндр/сфера), живёт независимо от объекта.</summary>
    public static Mesh Prim(PrimitiveType type)
    {
        Mesh m;
        if (!_templates.TryGetValue(type, out m))
        {
            var go = GameObject.CreatePrimitive(type);
            m = Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
            m.name = "tpl_" + type;
            GameShaders.EnsureWhiteVertexColors(m);
            Object.DestroyImmediate(go);
            _templates[type] = m;
        }
        return m;
    }

    /// <summary>
    /// Конус/цилиндр с плавным сужением: r0 внизу, r1 вверху, высота height.
    /// Обход треугольников: по часовой при взгляде снаружи (конвенция Unity — CW = front-face).
    /// </summary>
    public static Mesh TaperedCylinder(int sides, float r0, float r1, float height, int rings)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var uvs = new List<Vector2>();

        for (int ring = 0; ring <= rings; ring++)
        {
            float t = ring / (float)rings;
            float y = t * height;
            float r = Mathf.Lerp(r0, r1, t);
            for (int s = 0; s < sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                uvs.Add(new Vector2(s / (float)sides, t));
            }
        }

        for (int ring = 0; ring < rings; ring++)
        {
            for (int s = 0; s < sides; s++)
            {
                int a = ring * sides + s;
                int b = ring * sides + (s + 1) % sides;
                int c = (ring + 1) * sides + s;
                int d = (ring + 1) * sides + (s + 1) % sides;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
        }

        // Верхняя крышка (если r1 > 0). Дно не закрываем — оно всегда где-то спрятано.
        if (r1 > 0.001f)
        {
            int centerTop = verts.Count;
            verts.Add(new Vector3(0f, height, 0f));
            uvs.Add(new Vector2(0.5f, 1f));
            int baseTop = rings * sides;
            for (int s = 0; s < sides; s++)
            {
                int a = baseTop + s;
                int b = baseTop + (s + 1) % sides;
                tris.Add(centerTop); tris.Add(a); tris.Add(b);
            }
        }

        var mesh = new Mesh { name = "TaperedCyl", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Накопитель геометрии: склеивает части в один меш с вершинными цветами.</summary>
    public class Batch
    {
        private readonly List<Vector3> _verts = new List<Vector3>(16384);
        private readonly List<Color32> _colors = new List<Color32>(16384);
        private readonly List<int> _tris = new List<int>(32768);

        /// <summary>Добавляет меш-образец, трансформированный матрицей, целиком одним цветом.</summary>
        public void Add(Mesh src, Matrix4x4 transform, Color color)
        {
            var v = src.vertices;
            int n = v.Length;
            int offset = _verts.Count;
            var buf = new Vector3[n];
            for (int i = 0; i < n; i++)
                buf[i] = transform.MultiplyPoint3x4(v[i]);
            _verts.AddRange(buf);

            for (int i = 0; i < n; i++) _colors.Add(color);

            var t = src.triangles;
            for (int i = 0; i < t.Length; i++)
                _tris.Add(t[i] + offset);
        }

        /// <summary>Вариант с кодом поверхности в альфе (дерево/камень/крыша/штукатурка).</summary>
        public void Add(Mesh src, Matrix4x4 transform, Color color, float surfaceAlpha)
        {
            if (surfaceAlpha < 0.999f) color.a = surfaceAlpha;
            Add(src, transform, color);
        }

        /// <summary>Добавляет произвольные вершины/цвета/треугольники (для травы).</summary>
        public void AddCustom(List<Vector3> verts, List<Color32> colors, List<int> tris)
        {
            int offset = _verts.Count;
            _verts.AddRange(verts);
            _colors.AddRange(colors);
            foreach (int t in tris) _tris.Add(t + offset);
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(_verts);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public int VertexCount => _verts.Count;
        public int TriangleCount => _tris.Count / 3;
    }

    /// <summary>Матрица: позиция * поворот * масштаб.</summary>
    public static Matrix4x4 TRS(Vector3 pos, Quaternion rot, Vector3 scale)
    {
        return Matrix4x4.TRS(pos, rot, scale);
    }
}
