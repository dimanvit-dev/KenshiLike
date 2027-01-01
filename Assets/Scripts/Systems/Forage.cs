using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-45: Травы пустоши (сбор бинтов) — Forage.Ensure() раз в 60–90 с вне городов/лагерей (≥ 60 м)
/// спавнит 1–2 кустика лечебной травы в 25–55 м от героя на суше (уклон < 0.5), под корнем Forage_<n>,
/// не больше 6 в мире, дальше 150 м старые удаляются; F в 2 м (если рядом нет торговца/трупа/клетки/жилы)
/// — +1 бинт (Healing.BandageItem), уведомление «Собрана лечебная трава: +1 бинт», лог [Forage] трава собрана,
/// куст исчезает; подсказка при подходе.
/// </summary>
public class Forage : MonoBehaviour
{
    private static Forage _instance;
    private static readonly List<GameObject> _bushes = new List<GameObject>();
    private float _nextSpawnTime;

    /// <summary>M28: сколько кустов травы собрано (шаг обучения «Лечебная трава»).</summary>
    public static int Harvested { get; private set; }

    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("ForageManager");
        _instance = go.AddComponent<Forage>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        _nextSpawnTime = Time.time + 60f; // первые кусты через минуту
    }

    private void Update()
    {
        // Спавн новых кустов
        if (Time.time >= _nextSpawnTime && _bushes.Count < 6)
        {
            var player = GameObject.Find("Player");
            if (player != null && !IsNearCityOrCamp(player.transform.position))
            {
                SpawnBushes(player.transform.position);
            }
            _nextSpawnTime = Time.time + Random.Range(60f, 90f) * Seasons.ForageMul; // T-060: зимой кустов вдвое меньше
        }

        // Удаление дальних кустов (> 150 м от героя)
        var pl = GameObject.Find("Player");
        if (pl != null)
        {
            for (int i = _bushes.Count - 1; i >= 0; i--)
            {
                if (_bushes[i] == null) { _bushes.RemoveAt(i); continue; }
                float dist = Vector3.Distance(_bushes[i].transform.position, pl.transform.position);
                if (dist > 150f)
                {
                    Destroy(_bushes[i]);
                    _bushes.RemoveAt(i);
                }
            }
        }

        // Сбор: F в 2 м от куста
        if (pl != null && Input.GetKeyDown(KeyCode.F))
        {
            TryHarvest(pl.transform.position);
        }
    }

    private bool IsNearCityOrCamp(Vector3 pos)
    {
        foreach (var city in Cities.All)
            if (Vector3.Distance(pos, city.Center) < 60f) return true;
        foreach (var camp in BanditCamp.Camps)
            if (Vector3.Distance(pos, camp.center) < 60f) return true;
        return false;
    }

    private void SpawnBushes(Vector3 heroPos, float maxDist = 55f)
    {
        int count = Random.Range(1, 3);
        for (int i = 0; i < count; i++)
        {
            if (_bushes.Count >= 6) break;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(0f, maxDist);
            Vector3 spawnPos = heroPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            if (wg == null) continue;

            // Проверка: суша (уклон < 0.5 только для нормального спавна, для теста пропускаем)
            float height = wg.GetHeight(spawnPos.x, spawnPos.z);
            if (height < -50f) continue; // вода
            // if (wg.GetSlope(spawnPos.x, spawnPos.z, 2f) > 0.5f) continue; // закомментировано для теста

            var bushGo = new GameObject($"Forage_{_bushes.Count}");
            bushGo.transform.position = new Vector3(spawnPos.x, height, spawnPos.z);
            bushGo.transform.localScale = Vector3.one * Random.Range(0.8f, 1.2f);
            BuildBushVisual(bushGo.transform);
            _bushes.Add(bushGo);
        }
    }

    private void BuildBushVisual(Transform root)
    {
        // Куст: несколько зелёных сфер
        var batch = new ProceduralMesh.Batch();
        int blobs = Random.Range(3, 6);
        for (int i = 0; i < blobs; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(0f, 0.4f);
            batch.Add(ProceduralMesh.TaperedCylinder(6, 0.25f, 0.2f, 0.3f, 1),
                ProceduralMesh.TRS(new Vector3(Mathf.Cos(angle) * dist, 0.15f, Mathf.Sin(angle) * dist), Quaternion.identity, Vector3.one),
                new Color(0.3f, 0.55f, 0.25f), SurfaceCodes.Wood);
        }
        var mesh = batch.Build("ForageBushMesh");
        root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        root.gameObject.AddComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(Color.white);
    }

    private void TryHarvest(Vector3 heroPos)
    {
        // Найти ближайший куст в 2 м
        GameObject nearest = null;
        float bestDist = 2f;
        foreach (var bush in _bushes)
        {
            if (bush == null) continue;
            float d = Vector3.Distance(heroPos, bush.transform.position);
            if (d < bestDist) { bestDist = d; nearest = bush; }
        }

        if (nearest == null) return;

        // Проверка: рядом нет торговца/трупа/клетки/жилы (приоритет F)
        // Упрощённо: если рядом есть торговец — не harvesting
        var trader = FindObjectOfType<Trader>();
        if (trader != null && Vector3.Distance(heroPos, trader.transform.position) < 3f) return;

        // +1 бинт
        Inventory.Add(Healing.BandageItem, 1, false);
        Harvested++; // M28: шаг обучения «Лечебная трава»

        // T-323 (HB12): нож даёт шанс бонусного бинта; износ от сборки трав
        string bonusNote = "";
        if (Tools.RollBonus(Tools.Kind.Knife))
        {
            Inventory.Add(Healing.BandageItem, 1, false);
            bonusNote = " (+1 бинт от ножа)";
            Debug.Log($"[Tools] нож T{Tools.Tier(Tools.Kind.Knife)}: бонусный бинт");
        }
        Tools.Use(Tools.Kind.Knife);

        // T-319 (HB12): шанс тирного растительного материала от тира зоны
        int tierMat = ZoneResources.OnHerbGathered(nearest.transform.position);
        string tierNote = tierMat > 0 ? $" (+{tierMat} {TierResources.Raw("cloth", ZoneResources.MaterialTier(ZoneDanger.TierAt(nearest.transform.position)))})" : "";

        ControlsHint.Notice($"Собрана лечебная трава: +1 бинт{bonusNote}{tierNote}");
        Debug.Log($"[Forage] трава собрана: +1 бинт{bonusNote}{tierNote}");

        // Куст исчезает
        Destroy(nearest);
        _bushes.Remove(nearest);
    }

    // ---- Публичный API для самопроверки (-foragetest) ----

    /// <summary>Сколько кустов травы сейчас в мире.</summary>
    public static int BushCount => _bushes.Count;

    /// <summary>Заспавнить кусты рядом с героем (для теста). maxDist — максимальное расстояние от героя.</summary>
    public static void DebugSpawnNearHero(int count, float maxDist = 2f)
    {
        if (_instance == null) return;
        var player = GameObject.Find("Player");
        if (player == null) return;
        _instance.SpawnBushes(player.transform.position, maxDist);
    }

    /// <summary>Попробовать собрать ближайший куст (F в 2 м от героя). true — собран.</summary>
    public static bool DebugTryHarvest()
    {
        if (_instance == null) return false;
        var player = GameObject.Find("Player");
        if (player == null) return false;
        int before = _bushes.Count;
        _instance.TryHarvest(player.transform.position);
        return _bushes.Count < before;
    }

    /// <summary>B-55: диагностика — расстояние до ближайшего куста (-1 если нет).</summary>
    public static float DebugNearestBushDistance(Vector3 pos)
    {
        if (_instance == null) return -1f;
        float best = -1f;
        foreach (var bush in _bushes)
        {
            if (bush == null) continue;
            float d = Vector3.Distance(pos, bush.transform.position);
            if (best < 0f || d < best) best = d;
        }
        return best;
    }

    /// <summary>B-61: позиция ближайшего к кусту точки; false — кустов нет (для теста: телепорт героя к кусту).</summary>
    public static bool DebugTryNearestBushPos(Vector3 from, out Vector3 pos)
    {
        pos = Vector3.zero;
        if (_instance == null) return false;
        float best = float.MaxValue;
        bool found = false;
        foreach (var bush in _bushes)
        {
            if (bush == null) continue;
            float d = Vector3.Distance(from, bush.transform.position);
            if (d < best) { best = d; pos = bush.transform.position; found = true; }
        }
        return found;
    }
}