using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Трава пустоши Kenshi: тысячи травинок склеиваются в ОДИН меш на чанк
/// (один рендерер, один draw call). Каждая травинка — двусторонний квад.
/// Плотность пятнистая (шум Перлина): луга чередуются с проплешинами;
/// на крутых склонах трава не растёт. Билд детерминирован сидом чанка.
/// </summary>
public static class GrassScatter
{
    private const float MinHeight = 0.20f;
    private const float MaxHeight = 0.50f;

    // Пустошь Kenshi: трава вся сухая, соломенно-охристая
    private static readonly Color GrassBase = new Color(0.50f, 0.44f, 0.24f);
    private static readonly Color GrassTip  = new Color(0.62f, 0.55f, 0.30f);
    private static readonly Color DryBase  = new Color(0.56f, 0.47f, 0.26f);
    private static readonly Color DryTip   = new Color(0.70f, 0.62f, 0.35f);

    private static double RR(System.Random rng, double min, double max) => min + rng.NextDouble() * (max - min);

    /// <summary>
    /// Строит меш травы для одного чанка [x0, x0+chunkSize] × [z0, z0+chunkSize].
    /// rng — детерминированный сид чанка, чтобы повторный заход давал ту же траву.
    /// </summary>
    public static Mesh BuildChunkMesh(WorldGenerator world, float x0, float z0, float chunkSize,
                                       System.Random rng, int bladeCount)
    {
        var batch = new ProceduralMesh.Batch();
        var verts = new List<Vector3>(bladeCount * 4);
        var cols = new List<Color32>(bladeCount * 4);
        var tris = new List<int>(bladeCount * 4);
        // M37: uv.x — фаза ветра, uv.y — 0 у корня / 1 у кончика (для шейдера Grass)
        var uvs = new List<Vector2>(bladeCount * 4);

        // Цвет травы зависит от биома чанка: джунгли зелёные, скалы — серая сухая трава
        Biome biome = BiomeMap.At(x0 + chunkSize * 0.5f, z0 + chunkSize * 0.5f);
        Color baseTint = GrassBase, tipTint = GrassTip;
        if (biome == Biome.Jungle)
        {
            baseTint = Color.Lerp(GrassBase, new Color(0.16f, 0.34f, 0.12f), 0.8f);
            tipTint = Color.Lerp(GrassTip, new Color(0.30f, 0.48f, 0.16f), 0.75f);
        }
        else if (biome == Biome.Rocks)
        {
            baseTint = Color.Lerp(GrassBase, new Color(0.40f, 0.39f, 0.30f), 0.7f);
            tipTint = Color.Lerp(GrassTip, new Color(0.48f, 0.46f, 0.34f), 0.7f);
        }
        else if (biome == Biome.Swamp)
        {
            // болото: тёмный камыш и осока
            baseTint = Color.Lerp(GrassBase, new Color(0.18f, 0.26f, 0.12f), 0.85f);
            tipTint = Color.Lerp(GrassTip, new Color(0.30f, 0.34f, 0.16f), 0.8f);
        }
        else if (biome == Biome.Ruins)
        {
            // руины: редкие сухие серые сорняки между плитами
            baseTint = Color.Lerp(GrassBase, new Color(0.30f, 0.31f, 0.24f), 0.9f);
            tipTint = Color.Lerp(GrassTip, new Color(0.42f, 0.42f, 0.32f), 0.85f);
        }
        else if (biome == Biome.Ash)
        {
            // M26: пепельные земли — серая зола и обугленная трава
            baseTint = Color.Lerp(GrassBase, new Color(0.22f, 0.20f, 0.19f), 0.9f);
            tipTint = Color.Lerp(GrassTip, new Color(0.36f, 0.30f, 0.27f), 0.85f);
        }
        else if (biome == Biome.Canyon)
        {
            // M27: каньоны — рыжая сухая трава
            baseTint = Color.Lerp(GrassBase, new Color(0.42f, 0.30f, 0.18f), 0.85f);
            tipTint = Color.Lerp(GrassTip, new Color(0.56f, 0.42f, 0.24f), 0.8f);
        }
        else if (biome == Biome.Salt)
        {
            // M27: соляные равнины — бледная солончаковая трава
            baseTint = Color.Lerp(GrassBase, new Color(0.70f, 0.66f, 0.52f), 0.85f);
            tipTint = Color.Lerp(GrassTip, new Color(0.84f, 0.80f, 0.64f), 0.8f);
        }
        else if (biome == Biome.Valley)
        {
            // M28: Долина новичка — сочная зелёная трава луга
            baseTint = Color.Lerp(GrassBase, new Color(0.20f, 0.42f, 0.15f), 0.85f);
            tipTint = Color.Lerp(GrassTip, new Color(0.38f, 0.60f, 0.22f), 0.8f);
        }

        int attempts = 0;
        int placed = 0;

        while (placed < bladeCount && attempts < bladeCount * 4)
        {
            attempts++;
            float x = x0 + (float)RR(rng, 0.5, chunkSize - 0.5);
            float z = z0 + (float)RR(rng, 0.5, chunkSize - 0.5);

            // Пятнистая плотность: проплешины сухой земли
            float patch = Mathf.PerlinNoise(x * 0.03f + 91f, z * 0.03f + 17f);
            if (patch < 0.30f) continue;

            float ground = world.GetHeight(x, z);
            // M31: трава не растёт под водой (чистый пруд/озёра)
            if (ground < world.WaterLevel + 0.06f) continue;
            float slope = world.GetSlope(x, z, 0.5f);
            if (slope > 0.75f) continue; // на крутых склонах не растёт

            AddBlade(verts, cols, tris, uvs, x, ground, z, patch, rng, baseTint, tipTint);
            placed++;
        }

        batch.AddCustom(verts, cols, tris);
        var mesh = batch.Build("GrassChunk");

        // Нормали строго вверх: травинка освещается как поверхность земли.
        // Иначе смотрящие в стороны квады уходят в чёрные «карточки» на солнце (D-07).
        var normals = new Vector3[mesh.vertexCount];
        for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
        mesh.normals = normals;
        mesh.uv = uvs.ToArray();

        return mesh;
    }

    /// <summary>Одна травинка: двусторонний квад со случайным поворотом, высотой и наклоном.</summary>
    private static void AddBlade(List<Vector3> v, List<Color32> c, List<int> t, List<Vector2> uv,
                                 float x, float groundY, float z, float patch, System.Random rng,
                                 Color baseTint, Color tipTint)
    {
        bool dry = patch > 0.62f;
        float tint = (float)RR(rng, 0.85, 1.15);
        Color baseCol = (dry ? Color.Lerp(DryBase, baseTint, 0.5f) : baseTint) * tint;
        Color tipCol  = (dry ? Color.Lerp(DryTip, tipTint, 0.5f) : tipTint) * tint;

        float h = (float)RR(rng, MinHeight, MaxHeight) * (dry ? 1.2f : 1f);
        float w = (float)RR(rng, 0.035, 0.065);
        float yaw = (float)RR(rng, 0f, 360f);

        // Наклон кончика в случайную сторону
        float leanA = (float)RR(rng, 0f, Mathf.PI * 2f);
        float leanR = (float)RR(rng, 0f, 0.14) * h;
        float lx = Mathf.Cos(leanA) * leanR;
        float lz = Mathf.Sin(leanA) * leanR;

        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 pos = new Vector3(x, groundY - 0.02f, z);

        int b = v.Count;
        // ВАЖНО: задняя сторона получает СВОИ вершины (дубликаты), иначе
        // нормали усреднятся в ноль и трава станет чёрной.
        Vector3 p0 = rot * new Vector3(-w, 0f, 0f) + pos;
        Vector3 p1 = rot * new Vector3( w, 0f, 0f) + pos;
        Vector3 p2 = rot * new Vector3( w + lx, h, lz) + pos;
        Vector3 p3 = rot * new Vector3(-w + lx, h, lz) + pos;
        v.AddRange(new[] { p0, p1, p2, p3, p0, p1, p2, p3 });

        c.Add(baseCol); c.Add(baseCol); c.Add(tipCol); c.Add(tipCol);
        c.Add(baseCol); c.Add(baseCol); c.Add(tipCol); c.Add(tipCol);

        float phase = (float)RR(rng, 0f, 1f);
        uv.Add(new Vector2(phase, 0f)); uv.Add(new Vector2(phase, 0f));
        uv.Add(new Vector2(phase, 1f)); uv.Add(new Vector2(phase, 1f));
        uv.Add(new Vector2(phase, 0f)); uv.Add(new Vector2(phase, 0f));
        uv.Add(new Vector2(phase, 1f)); uv.Add(new Vector2(phase, 1f));

        // Передняя сторона + задняя (перевязь по обходу) — видна с обеих сторон
        t.Add(b);     t.Add(b + 1); t.Add(b + 2);
        t.Add(b);     t.Add(b + 2); t.Add(b + 3);
        t.Add(b + 4); t.Add(b + 6); t.Add(b + 5);
        t.Add(b + 4); t.Add(b + 7); t.Add(b + 6);
    }
}