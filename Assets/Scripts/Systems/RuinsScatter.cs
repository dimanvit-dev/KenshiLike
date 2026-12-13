using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Руины/POI в стиле Kenshi: обломки стен, колоннады, каменные кольца, фундаменты башен.
/// Детерминировано сидом чанка — при выгрузке/возврате чанка руины те же.
/// ~35% чанков получают руины; каждая руина регистрирует тайники лута в RuinLoot.
/// Вся геометрия добавляется в общий batch пропов чанка (один рендерер).
/// </summary>
public static class RuinsScatter
{
    private static Mesh _cube, _columnTpl, _stoneTpl;
    private static bool _built;

    private static void EnsureTemplates()
    {
        if (_built) return;
        _built = true;
        _cube = ProceduralMesh.Prim(PrimitiveType.Cube);
        _columnTpl = ProceduralMesh.TaperedCylinder(8, 0.26f, 0.20f, 1f, 2);
        _stoneTpl = ProceduralMesh.Prim(PrimitiveType.Sphere);
    }

    private static readonly Color StoneA = new Color(0.52f, 0.49f, 0.44f);
    private static readonly Color StoneB = new Color(0.44f, 0.42f, 0.38f);
    private static readonly Color StoneMoss = new Color(0.42f, 0.44f, 0.34f);

    private static Color StoneTint(System.Random rng)
    {
        double v = rng.NextDouble();
        Color c = Color.Lerp(StoneA, StoneB, (float)v);
        if (rng.NextDouble() < 0.18) c = Color.Lerp(c, StoneMoss, 0.5f);
        return c * (float)(0.9 + rng.NextDouble() * 0.2);
    }

    /// <summary>
    /// Добавляет руины чанка (cx,cz) в batch. Возвращает позиции тайников лута (могут быть пустыми).
    /// Все случайные значения — из переданного rng (сид чанка), поэтому детерминировано.
    /// </summary>
    public static List<Vector3> AppendTo(ProceduralMesh.Batch batch, WorldGenerator world,
        int cx, int cz, System.Random rng, float chunkSize, double chance = 0.35)
    {
        EnsureTemplates();
        var spots = new List<Vector3>();

        // chance чанков — руины (в биоме руин вероятность 100%); позиция внутри чанка с отступом 8 м от границ
        if (rng.NextDouble() > chance) return spots;

        float x0 = cx * chunkSize, z0 = cz * chunkSize;
        float rx = x0 + 8f + (float)RR(rng, 0f, chunkSize - 16f);
        float rz = z0 + 8f + (float)RR(rng, 0f, chunkSize - 16f);

        // Не ставим на очень крутых склонах
        if (world.GetSlope(rx, rz, 2f) > 0.7f) return spots;

        int kind = rng.Next(4);
        switch (kind)
        {
            case 0: BuildWallRuin(batch, world, rx, rz, rng); break;
            case 1: BuildColonnade(batch, world, rx, rz, rng); break;
            case 2: BuildStoneRing(batch, world, rx, rz, rng); break;
            default: BuildTowerFoundation(batch, world, rx, rz, rng); break;
        }

        // Тайник лута в центре руины + иногда второй
        spots.Add(new Vector3(rx, world.GetHeight(rx, rz), rz));
        if (rng.NextDouble() < 0.45)
        {
            float sx = rx + (float)RR(rng, -6f, 6f);
            float sz = rz + (float)RR(rng, -6f, 6f);
            spots.Add(new Vector3(sx, world.GetHeight(sx, sz), sz));
        }
        return spots;
    }

    private static double RR(System.Random rng, double min, double max) => min + rng.NextDouble() * (max - min);

    /// <summary>Обломки стен: линия сломанных сегментов разной высоты + завалы.</summary>
    private static void BuildWallRuin(ProceduralMesh.Batch batch, WorldGenerator world, float x, float z, System.Random rng)
    {
        float ground = world.GetHeight(x, z);
        float angle = (float)RR(rng, 0f, 180f);
        Quaternion baseRot = Quaternion.Euler(0f, angle, 0f);
        Vector3 dir = baseRot * Vector3.right; // направление вдоль стены в world-координатах

        int segments = rng.Next(3, 6);
        float px = x, pz = z;
        for (int i = 0; i < segments; i++)
        {
            float h = (float)RR(rng, 0.6f, 2.4f);
            float w = (float)RR(rng, 1.4f, 3.0f);
            float tilt = (float)RR(rng, -7f, 7f);
            Matrix4x4 m = ProceduralMesh.TRS(
                new Vector3(px, ground + h * 0.5f - 0.15f, pz),
                baseRot * Quaternion.Euler(tilt, 0f, 0f),
                new Vector3(w, h, 0.45f));
            batch.Add(_cube, m, StoneTint(rng), SurfaceCodes.Stone);

            // Завал у основания
            if (rng.NextDouble() < 0.7)
                AddRubble(batch, world, px, pz, rng, 2);

            // Шаг вдоль линии стены
            float stepLen = w + (float)RR(rng, 0.1f, 0.6f);
            px += dir.x * stepLen;
            pz += dir.z * stepLen;
        }
    }

    /// <summary>Колоннада: ряд обломанных колонн, иногда с капителями; часть колонн повалена.</summary>
    private static void BuildColonnade(ProceduralMesh.Batch batch, WorldGenerator world, float x, float z, System.Random rng)
    {
        float ground = world.GetHeight(x, z);
        float angle = (float)RR(rng, 0f, 360f);
        int count = rng.Next(3, 7);
        float spacing = (float)RR(rng, 2.2f, 3.2f);

        for (int i = 0; i < count; i++)
        {
            float off = (i - (count - 1) * 0.5f) * spacing;
            Vector3 pos = new Vector3(x, ground, z) + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * off;
            pos.y = world.GetHeight(pos.x, pos.z);

            if (rng.NextDouble() < 0.25)
            {
                // Поваленная колонна: лежит поперёк, полупогружена
                Matrix4x4 m = ProceduralMesh.TRS(
                    pos + Vector3.up * 0.18f,
                    Quaternion.Euler(90f, angle + (float)RR(rng, -20f, 20f), 0f),
                    new Vector3(1f, (float)RR(rng, 1.6f, 2.6f), 1f));
                batch.Add(_columnTpl, m, StoneTint(rng), SurfaceCodes.Stone);
            }
            else
            {
                float h = (float)RR(rng, 1.2f, 3.2f);
                Matrix4x4 m = ProceduralMesh.TRS(
                    pos + Vector3.up * (h * 0.5f - 0.1f),
                    Quaternion.Euler((float)RR(rng, -4f, 4f), angle, (float)RR(rng, -4f, 4f)),
                    new Vector3(1f, h, 1f));
                batch.Add(_columnTpl, m, StoneTint(rng), SurfaceCodes.Stone);

                // Капитель иногда на месте
                if (rng.NextDouble() < 0.4)
                    batch.Add(_cube, ProceduralMesh.TRS(pos + Vector3.up * (h + 0.1f), Quaternion.Euler(0f, angle, 0f), new Vector3(0.7f, 0.22f, 0.7f)), StoneTint(rng), SurfaceCodes.Stone);
            }
            if (rng.NextDouble() < 0.5) AddRubble(batch, world, pos.x, pos.z, rng, 2);
        }
    }

    /// <summary>Каменное кольцо: круг из вертикальных плит, центр — жертвенный камень.</summary>
    private static void BuildStoneRing(ProceduralMesh.Batch batch, WorldGenerator world, float x, float z, System.Random rng)
    {
        float ground = world.GetHeight(x, z);
        int stones = rng.Next(7, 13);
        float radius = (float)RR(rng, 3.5f, 6f);

        for (int i = 0; i < stones; i++)
        {
            float a = i / (float)stones * Mathf.PI * 2f + (float)RR(rng, -0.1f, 0.1f);
            float sx = x + Mathf.Cos(a) * radius;
            float sz = z + Mathf.Sin(a) * radius;
            float g = world.GetHeight(sx, sz);

            // Иногда stones "упали" — лежат рядом
            if (rng.NextDouble() < 0.2)
            {
                batch.Add(_cube, ProceduralMesh.TRS(
                    new Vector3(sx + (float)RR(rng, -1f, 1f), g + 0.15f, sz + (float)RR(rng, -1f, 1f)),
                    Quaternion.Euler(90f, a * Mathf.Rad2Deg + (float)RR(rng, 0f, 60f), 0f),
                    new Vector3(0.5f, (float)RR(rng, 0.8f, 1.4f), 0.35f)), StoneTint(rng), SurfaceCodes.Stone);
                continue;
            }

            float h = (float)RR(rng, 0.9f, 2.4f);
            batch.Add(_cube, ProceduralMesh.TRS(
                new Vector3(sx, g + h * 0.5f - 0.12f, sz),
                Quaternion.Euler((float)RR(rng, -6f, 6f), a * Mathf.Rad2Deg, (float)RR(rng, -6f, 6f)),
                new Vector3(0.55f, h, 0.3f)), StoneTint(rng), SurfaceCodes.Stone);
        }

        // Жертвенный камень в центре
        float cg = world.GetHeight(x, z);
        batch.Add(_cube, ProceduralMesh.TRS(new Vector3(x, cg + 0.45f, z), Quaternion.Euler(0f, (float)RR(rng, 0f, 90f), 0f), new Vector3(0.9f, 0.9f, 0.9f)), StoneTint(rng), SurfaceCodes.Stone);
        AddRubble(batch, world, x, z, rng, 4);
    }

    /// <summary>Фундамент разрушенной башни: прямоугольное кольцо стен с проломами, угловые столбы.</summary>
    private static void BuildTowerFoundation(ProceduralMesh.Batch batch, WorldGenerator world, float x, float z, System.Random rng)
    {
        float ground = world.GetHeight(x, z);
        float w = (float)RR(rng, 4f, 7f);   // размер стороны
        float angle = (float)RR(rng, 0f, 90f);
        Quaternion rot = Quaternion.Euler(0f, angle, 0f);

        // Четыре стороны, каждая — серия сегментов с проломами
        for (int side = 0; side < 4; side++)
        {
            float segs = rng.Next(2, 5);
            for (int i = 0; i < segs; i++)
            {
                float t = (i + 0.5f) / segs - 0.5f;
                Vector3 pos;
                if (side == 0) pos = new Vector3(t * w, 0f, -w * 0.5f);
                else if (side == 1) pos = new Vector3(t * w, 0f, w * 0.5f);
                else if (side == 2) pos = new Vector3(-w * 0.5f, 0f, t * w);
                else pos = new Vector3(w * 0.5f, 0f, t * w);

                Vector3 wp = new Vector3(x, 0f, z) + rot * pos;
                wp.y = world.GetHeight(wp.x, wp.z);

                float h = (float)RR(rng, 0.5f, 2.0f);
                float segW = w / segs * 0.85f;
                Vector3 scale = (side < 2) ? new Vector3(segW, h, 0.4f) : new Vector3(0.4f, h, segW);
                batch.Add(_cube, ProceduralMesh.TRS(wp + Vector3.up * (h * 0.5f - 0.12f), rot * Quaternion.Euler(0f, 0f, (float)RR(rng, -5f, 5f)), scale), StoneTint(rng), SurfaceCodes.Stone);
            }
        }

        // Угловые столбы (выше стен)
        for (int c = 0; c < 4; c++)
        {
            Vector3 corner = new Vector3(c % 2 == 0 ? -w * 0.5f : w * 0.5f, 0f, c < 2 ? -w * 0.5f : w * 0.5f);
            Vector3 wp = new Vector3(x, 0f, z) + rot * corner;
            wp.y = world.GetHeight(wp.x, wp.z);
            float h = (float)RR(rng, 1.8f, 3.4f);
            batch.Add(_columnTpl, ProceduralMesh.TRS(wp + Vector3.up * (h * 0.5f - 0.1f), rot, new Vector3(1.1f, h, 1.1f)), StoneTint(rng), SurfaceCodes.Stone);
        }

        AddRubble(batch, world, x, z, rng, 6);
    }

    /// <summary>Завал: несколько мелких кубов-обломков вокруг точки.</summary>
    private static void AddRubble(ProceduralMesh.Batch batch, WorldGenerator world, float x, float z, System.Random rng, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float rx = x + (float)RR(rng, -1.6f, 1.6f);
            float rz = z + (float)RR(rng, -1.6f, 1.6f);
            float g = world.GetHeight(rx, rz);
            float s = (float)RR(rng, 0.15f, 0.5f);
            batch.Add(_cube, ProceduralMesh.TRS(
                new Vector3(rx, g + s * 0.3f, rz),
                Quaternion.Euler((float)RR(rng, 0f, 40f), (float)RR(rng, 0f, 360f), (float)RR(rng, 0f, 40f)),
                Vector3.one * s), StoneTint(rng), SurfaceCodes.Stone);
        }
    }
}