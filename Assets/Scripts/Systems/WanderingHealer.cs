using UnityEngine;

/// <summary>
/// B-68: Странствующий лекарь — случайное событие. Раз в 6–10 минут, если герой вне городов/лагерей
/// (≥ 60 м) и не в Долине новичка, в 20–30 м от него появляется нейтральный лекарь с маленьким
/// шатром и костром (`WanderingHealer`). F в 3.5 м: полное лечение (`RefillHealth`) и снятие ран
/// (`Wounds.CureAll()`) за 25 золота; без денег — отказ «Нужно 25 золота — лекарь не лечит в долг»;
/// если герой здоров — «Вы здоровы», деньги не списываются. Через 120 с лекарь уходит.
/// </summary>
public class WanderingHealer : MonoBehaviour
{
    private static WanderingHealer _instance;
    private const float Lifetime = 120f;
    private const int Price = 25;

    private float _nextTime;
    private Bandit _healer;
    private GameObject _camp;
    private float _despawnAt;
    private Vector3 _firePos;
    private bool _fireRegistered;

    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("WanderingHealerManager");
        _instance = go.AddComponent<WanderingHealer>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        // B-68: фиксированная первая задержка (6–10 мин диапазон; не трогаем общий поток UnityEngine.Random в Awake)
        _nextTime = Time.time + 420f;
    }

    private void Update()
    {
        // Уход лекаря через 120 с
        if (_healer != null && Time.time >= _despawnAt)
        {
            Despawn("лекарь ушёл");
        }

        if (Time.time >= _nextTime && _healer == null)
        {
            var player = GameObject.Find("Player");
            if (player != null && !IsNearCityOrCamp(player.transform.position)
                && !BiomeMap.InStarterValley(player.transform.position.x, player.transform.position.z, 10f))
            {
                if (TryFindSpot(player.transform.position, out Vector3 pos))
                {
                    Spawn(pos);
                    _nextTime = Time.time + Random.Range(360f, 600f);
                }
            }
        }

        if (_healer == null || _healer.IsDead) return;
        var pl = GameObject.Find("Player");
        if (pl == null) return;
        if (Input.GetKeyDown(KeyCode.F) && Flat(pl.transform.position, _healer.transform.position) <= 3.5f)
            DoTreat(pl.transform.position);
    }

    /// <summary>B-68: публичный API лечения — F у лекаря или самопроверка. True, если лечение оплачено и выполнено.</summary>
    public static bool TryTreat(Vector3 heroPos)
    {
        if (_instance == null) return false;
        return _instance.DoTreat(heroPos);
    }

    private bool DoTreat(Vector3 heroPos)
    {
        if (_healer == null || _healer.IsDead) return false;
        if (Flat(heroPos, _healer.transform.position) > 3.5f) return false;

        var player = GameObject.Find("Player");
        if (player == null) return false;
        var combat = player.GetComponent<SwordCombat>();
        if (combat == null) return false;

        bool needsHeal = combat.Health < combat.MaxHealth - 0.5f || Wounds.AnyWound;
        int gold = Inventory.Get("золото");
        if (gold < Price)
        {
            ControlsHint.Notice("Нужно 25 золота — лекарь не лечит в долг");
            Debug.Log($"[Healer] отказ: золото {gold} < {Price}");
            return false;
        }
        if (!needsHeal)
        {
            ControlsHint.Notice("Вы здоровы — лекарь не нужен");
            return false;
        }

        float hpBefore = combat.Health;
        Inventory.Remove("золото", Price);
        combat.RefillHealth();
        Wounds.CureAll();
        Infections.Cure(); // T-047: лекарь лечит инфекцию
        // T-012: лекарь лечит шрамы — 50 золота за шрам (TreatScars списывает золото сам)
        int goldBeforeScars = Inventory.Get("золото");
        int scarsTreated = Wounds.TreatScars(goldBeforeScars);
        string scarNote = scarsTreated > 0 ? $", шрамы пролечены: {scarsTreated} (−{scarsTreated * 50} золота)" : "";
        ControlsHint.Notice("Лекарь перевязал раны: здоровье восстановлено, раны исцелены" + scarNote);
        Debug.Log($"[Healer] лечение: золото {gold}->{Inventory.Get("золото")}, hp {hpBefore:0}->{combat.Health:0}, раны исцелены, шрамов пролечено={scarsTreated}");
        return true;
    }

    private void Spawn(Vector3 pos)
    {
        var go = new GameObject("WanderingHealer");
        go.transform.position = pos;
        Bandit.ForceNextFaction(Faction.Neutral);
        Bandit.ForceNextLevel(2);
        _healer = go.AddComponent<Bandit>();
        _healer.SetHostile(false);
        _healer.SetWild(true);
        _healer.SetHome(pos, 3f);
        _despawnAt = Time.time + Lifetime;

        BuildCamp(pos);
        ControlsHint.Notice("Странствующий лекарь: F — перевязать раны за 25 золота");
        Debug.Log($"[Healer] лекарь появился");
    }

    private void BuildCamp(Vector3 pos)
    {
        var wg = WorldGenerator.Instance;
        if (wg == null) return;
        _camp = new GameObject("HealerCamp");
        _camp.transform.position = pos;

        var batch = new ProceduralMesh.Batch();
        var cube = ProceduralMesh.Prim(PrimitiveType.Cube);
        Color canvas = new Color(0.72f, 0.68f, 0.54f);
        Color canvasShade = new Color(0.60f, 0.55f, 0.42f);
        Color wood = new Color(0.36f, 0.25f, 0.14f);
        Color stone = new Color(0.48f, 0.46f, 0.42f);
        Color cloth = new Color(0.30f, 0.62f, 0.55f);

        void Part(Mesh mesh, float lx, float lz, float dy, Vector3 scale, Color col, float yaw = 0f)
        {
            float wy = wg.GetHeight(pos.x + lx, pos.z + lz) - pos.y;
            batch.Add(mesh, ProceduralMesh.TRS(new Vector3(lx, wy + dy, lz), Quaternion.Euler(0f, yaw, 0f), scale), col);
        }

        // Шатёр лекаря слева
        Part(cube, -2.6f, -0.4f, 0.68f, new Vector3(2.3f, 1.35f, 1.9f), canvasShade, 8f);
        Part(ProceduralMesh.TaperedCylinder(4, 1.85f, 0.05f, 0.9f, 1), -2.6f, -0.4f, 1.35f, Vector3.one, canvas, 53f);
        // Шест с бирюзовым флагом лекаря
        Part(cube, 2.5f, -0.8f, 1.7f, new Vector3(0.1f, 3.4f, 0.1f), wood, 0f);
        Part(cube, 3.1f, -0.8f, 2.75f, new Vector3(1.0f, 0.55f, 0.05f), cloth, 0f);
        // Костёр: камни, брёвна, пламя
        float fx = 0.7f, fz = 0.3f;
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2f;
            Part(cube, fx + Mathf.Cos(a) * 0.55f, fz + Mathf.Sin(a) * 0.55f, 0.09f,
                new Vector3(0.22f, 0.18f, 0.2f), stone, a * Mathf.Rad2Deg);
        }
        Part(cube, fx, fz, 0.11f, new Vector3(0.8f, 0.12f, 0.14f), wood, 20f);
        Part(cube, fx, fz, 0.12f, new Vector3(0.8f, 0.12f, 0.14f), wood, 110f);
        var flame = ProceduralMesh.TaperedCylinder(5, 0.2f, 0.02f, 0.65f, 2);
        Part(flame, fx, fz, 0.45f, Vector3.one, new Color(1f, 0.55f, 0.10f));
        Part(flame, fx + 0.08f, fz - 0.05f, 0.4f, new Vector3(0.7f, 0.8f, 0.7f), new Color(1f, 0.82f, 0.28f));

        var mesh = batch.Build("HealerCampMesh");
        _camp.AddComponent<MeshFilter>().sharedMesh = mesh;
        _camp.AddComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(Color.white);

        _firePos = new Vector3(pos.x + fx, wg.GetHeight(pos.x + fx, pos.z + fz), pos.z + fz);
        Torch.RegisterFire(_firePos);
        _fireRegistered = true;
    }

    private void Despawn(string reason)
    {
        if (_fireRegistered) { Torch.UnregisterFire(_firePos); _fireRegistered = false; }
        if (_camp != null) { Destroy(_camp); _camp = null; }
        if (_healer != null) { Destroy(_healer.gameObject); _healer = null; }
        ControlsHint.Notice("Лекарь ушёл");
        Debug.Log($"[Healer] {reason}");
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
            if (IsOccupied(x, z)) continue;
            pos = new Vector3(x, wg.GetHeight(x, z), z);
            return true;
        }
        return false;
    }

    private static bool IsOccupied(float x, float z)
    {
        var flat = new Vector3(x, 0f, z);
        foreach (var city in Cities.All)
            if (Flat(new Vector3(city.Center.x, 0f, city.Center.z), flat) < 45f) return true;
        foreach (var camp in BanditCamp.Camps)
            if (Flat(new Vector3(camp.center.x, 0f, camp.center.z), flat) < 30f) return true;
        foreach (var t in Object.FindObjectsOfType<Trader>())
            if (t != null && Flat(new Vector3(t.transform.position.x, 0f, t.transform.position.z), flat) < 12f) return true;
        foreach (var info in Poi.PoiManager.All)
            if (Flat(new Vector3(info.Pos.x, 0f, info.Pos.z), flat) < 25f) return true;
        return false;
    }

    private static float Flat(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // ---- Отладочный API для самопроверки -healertest ----

    /// <summary>B-68: убрать лекаря и шатёр (уборка после самопроверки).</summary>
    public void DebugDespawn()
    {
        if (_healer != null || _camp != null || _fireRegistered) Despawn("уборка теста");
    }

    /// <summary>B-68: заспавнить лекаря рядом с героем (для теста), в обход условий события.</summary>
    public bool DebugSpawnNearHero(float dist)
    {
        var player = GameObject.Find("Player");
        var wg = WorldGenerator.Instance;
        if (player == null || wg == null) return false;
        Vector3 p = player.transform.position + new Vector3(dist, 0f, 0f);
        p.y = wg.GetHeight(p.x, p.z);
        if (_healer != null || _camp != null) Despawn("переспавн");
        Spawn(p);
        return _healer != null;
    }
}
