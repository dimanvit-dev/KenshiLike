using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Трава: тысячи травинок склеиваются в ОДИН меш (один рендерер, один draw call).
/// Каждая травинка — двусторонний квад (4 треугольника), поэтому видна с любой стороны.
/// Плотность пятнистая (шум Перлина): луга чередуются с открытыми проплешинамы;
/// на крутых склонах трава не растёт.
/// </summary>
public class GrassScatter : MonoBehaviour
{
    [SerializeField] private int bladeCount = 36000;
    [SerializeField] private float minHeight = 0.20f;
    [SerializeField] private float maxHeight = 0.50f;

    // Пустошь Kenshi: трава вся сухая, соломенно-охристая
    private static readonly Color GrassBase = new Color(0.50f, 0.44f, 0.24f);
    private static readonly Color GrassTip  = new Color(0.62f, 0.55f, 0.30f);
    private static readonly Color DryBase  = new Color(0.56f, 0.47f, 0.26f);
    private static readonly Color DryTip   = new Color(0.70f, 0.62f, 0.35f);

    /// <summary>Строит траву и вешает на дочерний объект. Вызывается сразу после AddComponent.</summary>
    public void Init(WorldGenerator world)
    {
        var batch = new ProceduralMesh.Batch();
        var verts = new List<Vector3>(bladeCount * 4);
        var cols = new List<Color32>(bladeCount * 4);
        var tris = new List<int>(bladeCount * 4);

        float half = world.WorldSize * 0.5f - 4f;
        int attempts = 0;
        int placed = 0;

        while (placed < bladeCount && attempts < bladeCount * 4)
        {
            attempts++;
            float x = Random.Range(-half, half);
            float z = Random.Range(-half, half);

            // Пятнистая плотность: проплешины сухой земли
            float patch = Mathf.PerlinNoise(x * 0.03f + 91f, z * 0.03f + 17f);
            if (patch < 0.30f) continue;

            float ground = world.GetHeight(x, z);
            float slope = world.GetSlope(x, z, 0.5f);
            if (slope > 0.75f) continue; // на крутых склонах не растёт

            AddBlade(verts, cols, tris, x, ground, z, patch);
            placed++;
        }

        batch.AddCustom(verts, cols, tris);
        var mesh = batch.Build("Grass");

        // Нормали строго вверх: травинка освещается как поверхность земли.
        // Иначе смотрящие в стороны квады уходят в чёрные «карточки» на солнце.
        var normals = new Vector3[mesh.vertexCount];
        for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
        mesh.normals = normals;

        var go = new GameObject("Grass");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(Color.white);

        Debug.Log($"[Grass] травинок: {placed}, треугольников: {mesh.triangles.Length / 3}");
    }

    /// <summary>Одна травинка: двусторонний квад со случайным поворотом, высотой и наклоном.</summary>
    private void AddBlade(List<Vector3> v, List<Color32> c, List<int> t,
                          float x, float groundY, float z, float patch)
    {
        bool dry = patch > 0.62f;
        float tint = Random.Range(0.85f, 1.15f);
        Color baseCol = (dry ? DryBase : GrassBase) * tint;
        Color tipCol  = (dry ? DryTip  : GrassTip) * tint;

        float h = Random.Range(minHeight, maxHeight) * (dry ? 1.2f : 1f);
        float w = Random.Range(0.035f, 0.065f);
        float yaw = Random.Range(0f, 360f);

        // Наклон кончика в случайную сторону
        float leanA = Random.Range(0f, Mathf.PI * 2f);
        float leanR = Random.Range(0f, 0.14f) * h;
        float lx = Mathf.Cos(leanA) * leanR;
        float lz = Mathf.Sin(leanA) * leanR;

        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 pos = new Vector3(x, groundY - 0.02f, z);

        int b = v.Count;
        // ВАЖНО: задняя сторона получает СВОИ вершины (дубликаты), иначе
        // RecalculateNormals усреднит противоположные нормали в ноль и трава станет чёрной.
        Vector3 p0 = rot * new Vector3(-w, 0f, 0f) + pos;
        Vector3 p1 = rot * new Vector3( w, 0f, 0f) + pos;
        Vector3 p2 = rot * new Vector3( w + lx, h, lz) + pos;
        Vector3 p3 = rot * new Vector3(-w + lx, h, lz) + pos;
        v.AddRange(new[] { p0, p1, p2, p3, p0, p1, p2, p3 });

        c.Add(baseCol); c.Add(baseCol); c.Add(tipCol); c.Add(tipCol);
        c.Add(baseCol); c.Add(baseCol); c.Add(tipCol); c.Add(tipCol);

        // Передняя сторона + задняя (перевязь по обходу) — видна с обеих сторон
        t.Add(b);     t.Add(b + 1); t.Add(b + 2);
        t.Add(b);     t.Add(b + 2); t.Add(b + 3);
        t.Add(b + 4); t.Add(b + 6); t.Add(b + 5);
        t.Add(b + 4); t.Add(b + 7); t.Add(b + 6);
    }
}