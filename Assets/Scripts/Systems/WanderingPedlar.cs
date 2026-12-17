using UnityEngine;

/// <summary>
/// B-69: Странствующий торговец-коробейник с ослом — случайное событие. Раз в 5–8 минут, если герой
/// вне городов/лагерей (≥ 60 м) и не в Долине новичка, в 20–30 м от него появляется `WanderingPedlar`
/// с `Trader` (General, Neutral, `SetMobile()` — без охраны) и процедурным ослом `PedlarDonkey`
/// с тюками. F у коробейника открывает обычное меню торговли. Через 150 с торговец и осёл исчезают;
/// одновременно не больше одного.
/// </summary>
public class WanderingPedlar : MonoBehaviour
{
    private static WanderingPedlar _instance;
    private const float Lifetime = 150f;

    private float _nextTime;
    private GameObject _pedlar;
    private GameObject _donkey;
    private float _despawnAt;

    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("WanderingPedlarManager");
        _instance = go.AddComponent<WanderingPedlar>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        // B-69: фиксированная первая задержка (5–8 мин диапазон; не трогаем общий поток UnityEngine.Random в Awake)
        _nextTime = Time.time + 390f;
    }

    private void Update()
    {
        if (_pedlar != null && Time.time >= _despawnAt)
            Despawn("коробейник ушёл");

        if (Time.time >= _nextTime && _pedlar == null)
        {
            var player = GameObject.Find("Player");
            if (player != null && !IsNearCityOrCamp(player.transform.position)
                && !BiomeMap.InStarterValley(player.transform.position.x, player.transform.position.z, 10f))
            {
                if (TryFindSpot(player.transform.position, out Vector3 pos))
                {
                    Spawn(pos);
                    _nextTime = Time.time + Random.Range(300f, 480f);
                }
            }
        }
    }

    private void Spawn(Vector3 pos)
    {
        _pedlar = new GameObject("WanderingPedlar");
        _pedlar.transform.position = pos;
        var trader = _pedlar.AddComponent<Trader>();
        trader.Init(Trader.TraderType.General, Faction.Neutral);
        trader.SetMobile(); // без охраны, как мобильный торговец
        _despawnAt = Time.time + Lifetime;

        BuildDonkey(pos + new Vector3(1.9f, 0f, 0.7f));
        ControlsHint.Notice("Торговец-коробейник с ослом: F — торговля");
        Debug.Log("[Pedlar] коробейник появился");
    }

    private void BuildDonkey(Vector3 pos)
    {
        var wg = WorldGenerator.Instance;
        if (wg == null) return;
        _donkey = new GameObject("PedlarDonkey");
        _donkey.transform.position = pos;

        var batch = new ProceduralMesh.Batch();
        var cube = ProceduralMesh.Prim(PrimitiveType.Cube);
        Color hide = new Color(0.47f, 0.40f, 0.31f);
        Color dark = new Color(0.28f, 0.23f, 0.18f);
        Color pack = new Color(0.42f, 0.33f, 0.20f);
        Color cloth = new Color(0.30f, 0.46f, 0.30f);

        void Part(float lx, float lz, float dy, Vector3 scale, Color col, float yaw = 0f)
        {
            float wy = wg.GetHeight(pos.x + lx, pos.z + lz) - pos.y;
            batch.Add(cube, ProceduralMesh.TRS(new Vector3(lx, wy + dy, lz), Quaternion.Euler(0f, yaw, 0f), scale), col);
        }

        // Туловище, шея, голова, уши
        Part(0f, 0f, 0.95f, new Vector3(1.25f, 0.55f, 0.48f), hide);
        Part(0.62f, 0f, 1.24f, new Vector3(0.24f, 0.5f, 0.26f), hide);
        Part(0.86f, 0f, 1.5f, new Vector3(0.42f, 0.3f, 0.28f), hide);
        Part(0.84f, 0.13f, 1.72f, new Vector3(0.1f, 0.24f, 0.06f), dark);
        Part(0.84f, -0.13f, 1.72f, new Vector3(0.1f, 0.24f, 0.06f), dark);
        Part(0.72f, 0f, 1.45f, new Vector3(0.22f, 0.12f, 0.2f), dark); // морда/чёлка
        // Ноги
        Part(-0.45f, 0.17f, 0.36f, new Vector3(0.12f, 0.72f, 0.12f), dark);
        Part(-0.45f, -0.17f, 0.36f, new Vector3(0.12f, 0.72f, 0.12f), dark);
        Part(0.45f, 0.17f, 0.36f, new Vector3(0.12f, 0.72f, 0.12f), dark);
        Part(0.45f, -0.17f, 0.36f, new Vector3(0.12f, 0.72f, 0.12f), dark);
        // Хвост
        Part(-0.66f, 0f, 0.8f, new Vector3(0.06f, 0.55f, 0.06f), dark);
        // Тюки и седло-попона
        Part(0f, 0f, 1.27f, new Vector3(0.72f, 0.28f, 0.62f), cloth);
        Part(-0.2f, 0.34f, 1.12f, new Vector3(0.45f, 0.42f, 0.22f), pack);
        Part(0.2f, -0.34f, 1.12f, new Vector3(0.45f, 0.42f, 0.22f), pack);

        var mesh = batch.Build("PedlarDonkeyMesh");
        _donkey.AddComponent<MeshFilter>().sharedMesh = mesh;
        _donkey.AddComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(Color.white);
    }

    private void Despawn(string reason)
    {
        if (_donkey != null) { Destroy(_donkey); _donkey = null; }
        if (_pedlar != null) { Destroy(_pedlar); _pedlar = null; }
        ControlsHint.Notice("Торговец-коробейник ушёл");
        Debug.Log($"[Pedlar] {reason}");
    }

    private static bool IsNearCityOrCamp(Vector3 pos)
    {
        foreach (var city in Cities.All)
            if (Vector3.Distance(pos, city.Center) < 60f) return true;
        foreach (var camp in BanditCamp.Camps)
            if (Vector3.Distance(pos, camp.center) < 60f) return true;
        return false;
    }

    private static bool TryFindSpot(Vector3 heroPos, out Vector3 pos)
    {
        pos = Vector3.zero;
        var wg = WorldGenerator.Instance;
        if (wg == null) return false;
        for (int i = 0; i < 30; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(20f, 30f);
            float x = heroPos.x + Mathf.Cos(ang) * dist;
            float z = heroPos.z + Mathf.Sin(ang) * dist;
            if (BiomeMap.InStarterValley(x, z, 10f)) continue;
            if (wg.WaterDepthAt(x, z) >= 0.2f) continue;
            if (wg.GetSlope(x, z, 1.5f) > 0.5f) continue;
            if (IsOccupied(x, z, 25f)) continue;
            pos = new Vector3(x, wg.GetHeight(x, z), z);
            return true;
        }
        return false;
    }

    private static bool IsOccupied(float x, float z, float dontSpawnRadius)
    {
        var flat = new Vector3(x, 0f, z);
        foreach (var city in Cities.All)
            if (Flat(new Vector3(city.Center.x, 0f, city.Center.z), flat) < 45f) return true;
        foreach (var camp in BanditCamp.Camps)
            if (Flat(new Vector3(camp.center.x, 0f, camp.center.z), flat) < 30f) return true;
        foreach (var t in Object.FindObjectsOfType<Trader>())
            if (t != null && Flat(new Vector3(t.transform.position.x, 0f, t.transform.position.z), flat) < 12f) return true;
        foreach (var info in Poi.PoiManager.All)
            if (Flat(new Vector3(info.Pos.x, 0f, info.Pos.z), flat) < dontSpawnRadius) return true;
        bool healerNear = false;
        foreach (var b in Object.FindObjectsOfType<Bandit>())
            if (b != null && b.gameObject.name == "WanderingHealer" && Flat(b.transform.position, flat) < 20f) { healerNear = true; break; }
        if (healerNear) return true;
        return false;
    }

    private static float Flat(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // ---- Отладочный API для самопроверки -peddlertest ----

    /// <summary>B-69: убрать коробейника и осла (уборка после самопроверки).</summary>
    public void DebugDespawn()
    {
        if (_pedlar != null || _donkey != null) Despawn("уборка теста");
    }

    /// <summary>B-69: заспавнить коробейника с ослом рядом с героем (для теста), в обход условий события.</summary>
    public bool DebugSpawnNearHero(float dist)
    {
        var player = GameObject.Find("Player");
        var wg = WorldGenerator.Instance;
        if (player == null || wg == null) return false;
        Vector3 p = player.transform.position + new Vector3(0f, 0f, dist);
        p.y = wg.GetHeight(p.x, p.z);
        if (_pedlar != null || _donkey != null) Despawn("переспавн");
        Spawn(p);
        return _pedlar != null && _donkey != null;
    }
}
