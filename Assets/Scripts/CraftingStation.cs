using System.Collections.Generic;
using UnityEngine;

/// <summary>Тип кузнечной станции: наковальня (металл) или верстак (ткань/кожа/дерево).</summary>
public enum CraftingStationKind { Anvil, Workbench }

/// <summary>
/// Кузнечная станция в городах и лагерях: наковальня или верстак.
/// Визуал — процедурный меш (пень с наковальней / стол с инструментами).
/// Крафт в CraftingUI доступен только рядом со станцией нужного типа (4.5 м).
/// </summary>
public class CraftingStation : MonoBehaviour
{
    public CraftingStationKind Kind { get; private set; }
    public string Name => Kind == CraftingStationKind.Anvil ? "Наковальня" : "Верстак";

    /// <summary>Радиус, в котором станция считается доступной.</summary>
    public const float UseRadius = 4.5f;

    private static readonly List<CraftingStation> _all = new List<CraftingStation>();
    public static IReadOnlyList<CraftingStation> All => _all;

    private static Mesh _anvilMesh, _workbenchMesh;
    private static Material _stationMat, _hotMat;

    /// <summary>Ближайшая станция в радиусе (или null).</summary>
    public static CraftingStation Nearest(Vector3 pos, float radius = UseRadius)
    {
        CraftingStation best = null;
        float bestSqr = radius * radius;
        for (int i = 0; i < _all.Count; i++)
        {
            var s = _all[i];
            if (s == null) continue;
            float d = (s.transform.position - pos).sqrMagnitude;
            if (d < bestSqr) { bestSqr = d; best = s; }
        }
        return best;
    }

    /// <summary>Поставить станцию в мире (город/лагерь).</summary>
    public static CraftingStation Build(Vector3 pos, Quaternion rot, CraftingStationKind kind)
    {
        var go = new GameObject(kind == CraftingStationKind.Anvil ? "Anvil" : "Workbench");
        go.transform.position = pos;
        go.transform.rotation = rot;

        var station = go.AddComponent<CraftingStation>();
        station.Kind = kind;

        if (kind == CraftingStationKind.Anvil && _anvilMesh == null) _anvilMesh = BuildAnvilMesh();
        if (kind == CraftingStationKind.Workbench && _workbenchMesh == null) _workbenchMesh = BuildWorkbenchMesh();

        go.AddComponent<MeshFilter>().sharedMesh = kind == CraftingStationKind.Anvil ? _anvilMesh : _workbenchMesh;
        if (_stationMat == null) _stationMat = GameShaders.CreateMaterial(Color.white);
        go.AddComponent<MeshRenderer>().sharedMaterial = _stationMat;

        // Раскалённая заготовка на наковальне: видно издалека и ночью
        if (kind == CraftingStationKind.Anvil)
        {
            var hot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(hot.GetComponent<Collider>());
            GameShaders.EnsureWhiteVertexColors(hot.GetComponent<MeshFilter>().sharedMesh);
            if (_hotMat == null) _hotMat = GameShaders.CreateUnlitMaterial(new Color(2.1f, 0.72f, 0.16f)); // M38: HDR-накал
            hot.GetComponent<MeshRenderer>().sharedMaterial = _hotMat;
            hot.transform.SetParent(go.transform, false);
            hot.transform.localPosition = new Vector3(0f, 0.90f, 0f);
            hot.transform.localScale = new Vector3(0.20f, 0.03f, 0.12f);
        }

        _all.Add(station);
        Debug.Log($"[Craft] станция: {station.Name} @ {pos.x:0},{pos.z:0}");
        return station;
    }

    private void OnDestroy() { _all.Remove(this); }

    // ---------------- меши ----------------

    /// <summary>Пень + наковальня + молот рядом.</summary>
    private static Mesh BuildAnvilMesh()
    {
        var b = new ProceduralMesh.Batch();
        var wood = new Color(0.40f, 0.28f, 0.16f);
        var woodDark = new Color(0.28f, 0.19f, 0.11f);
        var iron = new Color(0.26f, 0.28f, 0.31f);
        var ironLight = new Color(0.38f, 0.40f, 0.43f);

        // пень
        b.Add(ProceduralMesh.TaperedCylinder(8, 0.34f, 0.30f, 0.45f, 1), ProceduralMesh.TRS(Vector3.zero, Quaternion.identity, Vector3.one), wood, SurfaceCodes.Wood);
        b.Add(ProceduralMesh.TaperedCylinder(8, 0.30f, 0.30f, 0.03f, 1), ProceduralMesh.TRS(new Vector3(0f, 0.45f, 0f), Quaternion.identity, Vector3.one), woodDark);

        // основание, «талия» и рабочая площадка
        b.Add(ProceduralMesh.Prim(PrimitiveType.Cube), ProceduralMesh.TRS(new Vector3(0f, 0.56f, 0f), Quaternion.identity, new Vector3(0.56f, 0.16f, 0.36f)), iron);
        b.Add(ProceduralMesh.Prim(PrimitiveType.Cube), ProceduralMesh.TRS(new Vector3(0f, 0.70f, 0f), Quaternion.identity, new Vector3(0.26f, 0.16f, 0.22f)), iron);
        b.Add(ProceduralMesh.Prim(PrimitiveType.Cube), ProceduralMesh.TRS(new Vector3(0f, 0.82f, 0f), Quaternion.Euler(0f, 0f, 0f), new Vector3(0.80f, 0.14f, 0.36f)), ironLight);

        // рог наковальни — конус вбок
        b.Add(ProceduralMesh.TaperedCylinder(8, 0.09f, 0.015f, 0.34f, 1),
            ProceduralMesh.TRS(new Vector3(0.40f, 0.82f, 0f), Quaternion.Euler(0f, 0f, -90f), Vector3.one), ironLight);

        // молот на пне: рукоять и голова
        b.Add(ProceduralMesh.TaperedCylinder(6, 0.03f, 0.025f, 0.55f, 1),
            ProceduralMesh.TRS(new Vector3(-0.55f, 0.05f, 0.18f), Quaternion.Euler(0f, 25f, 78f), Vector3.one), wood);
        b.Add(ProceduralMesh.Prim(PrimitiveType.Cube),
            ProceduralMesh.TRS(new Vector3(-0.30f, 0.13f, 0.12f), Quaternion.Euler(0f, 25f, 78f), new Vector3(0.10f, 0.20f, 0.10f)), ironLight);

        return b.Build("AnvilMesh");
    }

    /// <summary>Стол с инструментами: столешница, ножки, тиски, рулон ткани и ящик.</summary>
    private static Mesh BuildWorkbenchMesh()
    {
        var b = new ProceduralMesh.Batch();
        var wood = new Color(0.46f, 0.32f, 0.18f);
        var woodDark = new Color(0.30f, 0.20f, 0.12f);
        var iron = new Color(0.30f, 0.32f, 0.35f);
        var cloth = new Color(0.70f, 0.64f, 0.48f);

        // столешница и ножки
        b.Add(ProceduralMesh.Prim(PrimitiveType.Cube), ProceduralMesh.TRS(new Vector3(0f, 0.92f, 0f), Quaternion.identity, new Vector3(1.55f, 0.10f, 0.85f)), wood, SurfaceCodes.Wood);
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? -0.68f : 0.68f;
            float z = i < 2 ? -0.33f : 0.33f;
            b.Add(ProceduralMesh.Prim(PrimitiveType.Cube), ProceduralMesh.TRS(new Vector3(x, 0.44f, z), Quaternion.identity, new Vector3(0.10f, 0.88f, 0.10f)), woodDark, SurfaceCodes.Wood);
        }

        // задний щит с полкой
        b.Add(ProceduralMesh.Prim(PrimitiveType.Cube), ProceduralMesh.TRS(new Vector3(0f, 1.22f, -0.40f), Quaternion.identity, new Vector3(1.55f, 0.52f, 0.07f)), woodDark, SurfaceCodes.Wood);
        b.Add(ProceduralMesh.Prim(PrimitiveType.Cube), ProceduralMesh.TRS(new Vector3(0f, 1.46f, -0.34f), Quaternion.identity, new Vector3(1.45f, 0.05f, 0.18f)), wood, SurfaceCodes.Wood);

        // тиски у края
        b.Add(ProceduralMesh.Prim(PrimitiveType.Cube), ProceduralMesh.TRS(new Vector3(0.52f, 1.02f, 0.18f), Quaternion.identity, new Vector3(0.22f, 0.16f, 0.22f)), iron);
        b.Add(ProceduralMesh.TaperedCylinder(6, 0.03f, 0.03f, 0.24f, 1),
            ProceduralMesh.TRS(new Vector3(0.52f, 1.02f, 0.18f), Quaternion.Euler(90f, 0f, 0f), Vector3.one), iron);

        // рулон ткани и ящик с инструментом
        b.Add(ProceduralMesh.TaperedCylinder(10, 0.09f, 0.09f, 0.45f, 1),
            ProceduralMesh.TRS(new Vector3(-0.45f, 1.02f, 0.10f), Quaternion.Euler(0f, 0f, 90f), Vector3.one), cloth);
        b.Add(ProceduralMesh.Prim(PrimitiveType.Cube), ProceduralMesh.TRS(new Vector3(-0.30f, 1.02f, -0.18f), Quaternion.identity, new Vector3(0.34f, 0.12f, 0.24f)), iron);

        // табурет рядом
        b.Add(ProceduralMesh.Prim(PrimitiveType.Cube), ProceduralMesh.TRS(new Vector3(0.55f, 0.44f, 0.75f), Quaternion.identity, new Vector3(0.34f, 0.07f, 0.34f)), wood, SurfaceCodes.Wood);
        for (int i = 0; i < 4; i++)
        {
            float x = 0.55f + (i % 2 == 0 ? -0.12f : 0.12f);
            float z = 0.75f + (i < 2 ? -0.12f : 0.12f);
            b.Add(ProceduralMesh.Prim(PrimitiveType.Cube), ProceduralMesh.TRS(new Vector3(x, 0.21f, z), Quaternion.identity, new Vector3(0.06f, 0.42f, 0.06f)), woodDark, SurfaceCodes.Wood);
        }

        return b.Build("WorkbenchMesh");
    }
}
