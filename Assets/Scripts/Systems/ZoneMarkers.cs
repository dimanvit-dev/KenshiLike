using System.Collections.Generic;
using UnityEngine;

/// <summary>Граница между двумя тирами зон: позиция и тиры по обе стороны.</summary>
public struct ZoneBoundary
{
    public Vector3 pos;
    public int tierA;
    public int tierB;
    public string key;
}

/// <summary>
/// T-318 (HB12): пограничные знаки и указатели — процедурные столбы на границах тиров зон.
/// Сетка ячеек ZoneMarkers.CellSize вокруг героя: где тир соседней ячейки отличается,
/// там ставится столб (цвет тира ZoneDanger.ColorOf, табличка «T1 → T2», стрелки к соседям).
/// Дедупликация по ключу ребра («hcx|cz» / «vcx|cz») — знаки не дублируются; далёкие столбы убираются.
/// </summary>
public static class ZoneMarkers
{
    /// <summary>Раз ячейки сетки разведки границ, метров.</summary>
    public const float CellSize = 40f;
    /// <summary>Радиус обхода вокруг героя, метров.</summary>
    public const float SweepRadius = 320f;
    /// <summary>Сколько всего столбов держим в памяти (страховка).</summary>
    public const int MaxMarkers = 400;

    private static readonly Dictionary<string, GameObject> _active = new Dictionary<string, GameObject>();
    private static WorldGenerator _world;
    private static Font _font;

    /// <summary>Сколько столбов сейчас стоит (для самопроверки).</summary>
    public static int MarkerCount => _active.Count;

    /// <summary>Ключи всех активных столбов (для самопроверки: нет ли дублей).</summary>
    public static List<string> ActiveKeys() => new List<string>(_active.Keys);

    private static Font Font()
    {
        if (_font != null) return _font;
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return _font;
    }

    /// <summary>
    /// Чистый расчёт границ на сетке вокруг center: для каждого горизонтального и вертикального
    /// ребра ячеек, где тир отличается, возвращает точку на общем ребре и два тира.
    /// </summary>
    public static List<ZoneBoundary> ComputeBoundaries(Vector3 center, float radius)
    {
        var result = new List<ZoneBoundary>();
        if (radius <= 0f || CellSize <= 0f) return result;

        int cells = Mathf.CeilToInt(radius / CellSize);
        int ccx = Mathf.FloorToInt(center.x / CellSize);
        int ccz = Mathf.FloorToInt(center.z / CellSize);

        for (int dx = -cells; dx < cells; dx++)
        {
            for (int dz = -cells; dz < cells; dz++)
            {
                int cx = ccx + dx;
                int cz = ccz + dz;
                int tier = ZoneDanger.TierAt(cx * CellSize, cz * CellSize);

                // Горизонтальное ребро: ячейка (cx,cz) — (cx+1,cz)
                int tierRight = ZoneDanger.TierAt((cx + 1) * CellSize, cz * CellSize);
                if (tierRight != tier)
                {
                    var b = new ZoneBoundary
                    {
                        pos = new Vector3((cx + 1) * CellSize, 0f, (cz + 0.5f) * CellSize),
                        tierA = tier,
                        tierB = tierRight,
                        key = "h" + cx + "|" + cz
                    };
                    result.Add(b);
                }

                // Вертикальное ребро: ячейка (cx,cz) — (cx,cz+1)
                int tierDown = ZoneDanger.TierAt(cx * CellSize, (cz + 1) * CellSize);
                if (tierDown != tier)
                {
                    var b = new ZoneBoundary
                    {
                        pos = new Vector3((cx + 0.5f) * CellSize, 0f, (cz + 1) * CellSize),
                        tierA = tier,
                        tierB = tierDown,
                        key = "v" + cx + "|" + cz
                    };
                    result.Add(b);
                }
            }
        }
        return result;
    }

    /// <summary>Обход: построить/обновить столбы вокруг героя, убрать далёкие. Вызывается драйвером.</summary>
    public static void Sweep(Vector3 heroPos)
    {
        if (_world == null)
        {
            var wg = Object.FindObjectOfType<WorldGenerator>();
            if (wg != null) _world = wg;
        }

        var boundaries = ComputeBoundaries(heroPos, SweepRadius);
        var keep = new HashSet<string>();

        foreach (var b in boundaries)
        {
            keep.Add(b.key);
            if (_active.ContainsKey(b.key)) continue;
            if (_active.Count >= MaxMarkers) break;
            _active[b.key] = SpawnPost(b);
        }

        // Убрать столбы вне радиуса (с запасом на дрейф героя)
        var toRemove = new List<string>();
        foreach (var kv in _active)
            if (!keep.Contains(kv.Key)) toRemove.Add(kv.Key);
        foreach (var key in toRemove)
        {
            if (_active[key] != null) Object.Destroy(_active[key]);
            _active.Remove(key);
        }
    }

    private static GameObject SpawnPost(ZoneBoundary b)
    {
        float y = _world != null ? _world.GetHeight(b.pos.x, b.pos.z) : 0f;
        int hi = Mathf.Max(b.tierA, b.tierB);
        Color col = ZoneDanger.ColorOf(hi);

        var root = new GameObject("ZoneMarker_" + b.key);
        root.transform.position = new Vector3(b.pos.x, y, b.pos.z);

        // Столб: сужающийся цилиндр в цвет высокого тира
        var postGo = new GameObject("Post");
        postGo.transform.SetParent(root.transform, false);
        var mf = postGo.AddComponent<MeshFilter>();
        mf.sharedMesh = ProceduralMesh.TaperedCylinder(6, 0.12f, 0.08f, 2.2f, 1);
        var mr = postGo.AddComponent<MeshRenderer>();
        mr.sharedMaterial = GameShaders.CreateMaterial(col);

        // Табличка с тирами по обе стороны: читаема с двух сторон (юг/север)
        string label = ZoneDanger.ShortName(b.tierA) + " → " + ZoneDanger.ShortName(b.tierB);
        for (int side = -1; side <= 1; side += 2)
        {
            var textGo = new GameObject("Label");
            textGo.transform.SetParent(root.transform, false);
            textGo.transform.localPosition = new Vector3(0f, 1.9f, -0.07f * side);
            textGo.transform.localRotation = side < 0 ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            var tm = textGo.AddComponent<TextMesh>();
            tm.text = label;
            tm.font = Font();
            tm.fontSize = 48;
            tm.characterSize = 0.05f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = col;
            var tmr = textGo.GetComponent<MeshRenderer>();
            if (tm.font != null) tmr.sharedMaterial = tm.font.material;
        }

        // Стрелки к соседним тирам: по обе стороны столба, вдоль оси границы
        SpawnArrow(root.transform, b, side: -1);
        SpawnArrow(root.transform, b, side: 1);

        return root;
    }

    private static void SpawnArrow(Transform root, ZoneBoundary b, int side)
    {
        var arrowGo = new GameObject("Arrow");
        arrowGo.transform.SetParent(root.transform, false);
        // Направление от центра ячейки tierA к центру tierB: горизонтальные границы — по X, вертикальные — по Z
        Vector3 dir = b.key.StartsWith("h") ? Vector3.right * side : Vector3.forward * side;
        arrowGo.transform.localPosition = new Vector3(dir.x * 0.7f, 0.35f, dir.z * 0.7f);
        arrowGo.transform.localRotation = Quaternion.LookRotation(dir);
        var mf = arrowGo.AddComponent<MeshFilter>();
        mf.sharedMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
        arrowGo.transform.localScale = new Vector3(0.12f, 0.12f, 0.55f);
        var mr = arrowGo.AddComponent<MeshRenderer>();
        mr.sharedMaterial = GameShaders.CreateMaterial(ZoneDanger.ColorOf(Mathf.Max(b.tierA, b.tierB)));
    }

    /// <summary>Новая игра: убрать все столбы (мир перестроится — граница может смениться).</summary>
    public static void ClearForNewGame()
    {
        foreach (var go in _active.Values)
            if (go != null) Object.Destroy(go);
        _active.Clear();
        _world = null;
    }
}

/// <summary>Драйвер T-318: раз в 6 секунд обходит границы тиров вокруг героя.</summary>
public class ZoneMarkersDriver : MonoBehaviour
{
    private Transform _player;
    private float _timer;

    private void Update()
    {
        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p == null) return;
            _player = p.transform;
        }
        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        _timer = 6f;
        ZoneMarkers.Sweep(_player.position);
    }
}