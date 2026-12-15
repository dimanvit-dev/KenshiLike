using UnityEngine;

/// <summary>
/// B-38: Путник просит помощи — раз в 5–8 минут вне городов/лагерей (≥ 60 м) в 25–35 м
/// появляется нейтральный «Путник» (идёт к герою, SetWild(true)); при подходе — «дай 20 золота
/// или бинт (F — помочь)»; F: −20 золота (или бинт), +2 репутации Нейтралов, путник уходит;
/// удар по путнику (30 HP) — лут 10–30 золота, −5 репутации; не больше одного путника.
/// </summary>
public class Pilgrim : MonoBehaviour
{
    private static Pilgrim _instance;
    private float _nextPilgrimTime;
    private Bandit _pilgrim;

    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("PilgrimManager");
        _instance = go.AddComponent<Pilgrim>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        _nextPilgrimTime = Time.time + Random.Range(300f, 480f); // первые 5–8 минут
    }

    private void Update()
    {
        if (Time.time < _nextPilgrimTime) return;
        if (_pilgrim != null && !_pilgrim.IsDead) return; // не больше одного путника

        var player = GameObject.Find("Player");
        if (player == null) return;

        // Проверка: герой вне городов/лагерей (≥ 60 м)?
        if (IsNearCityOrCamp(player.transform.position)) return;

        SpawnPilgrim(player.transform.position);
        _nextPilgrimTime = Time.time + Random.Range(300f, 480f);
    }

    private bool IsNearCityOrCamp(Vector3 pos)
    {
        foreach (var city in Cities.All)
            if (Vector3.Distance(pos, city.Center) < 60f) return true;
        foreach (var camp in BanditCamp.Camps)
            if (Vector3.Distance(pos, camp.center) < 60f) return true;
        return false;
    }

    private void SpawnPilgrim(Vector3 heroPos)
    {
        // Случайное направление и расстояние 25–35 м
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(25f, 35f);
        Vector3 spawnPos = heroPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);

        var go = new GameObject("Pilgrim");
        go.transform.position = spawnPos;
        go.transform.localScale = Vector3.one;

        Bandit.ForceNextFaction(Faction.Neutral);
        Bandit.ForceNextLevel(3);
        _pilgrim = go.AddComponent<Bandit>();
        _pilgrim.SetHostile(false);
        _pilgrim.SetWild(true);
        _pilgrim.SetHome(heroPos, 0f); // идёт к герою

        ControlsHint.Notice("Путник просит помощи: дай 20 золота или бинт (F — помочь)");
        Debug.Log($"[Pilgrim] путник появился в {dist:0} м от героя");
    }

    private void LateUpdate()
    {
        if (_pilgrim == null || _pilgrim.IsDead) return;

        var player = GameObject.Find("Player");
        if (player == null) return;

        float dist = Vector3.Distance(_pilgrim.transform.position, player.transform.position);

        // Подход героя к путнику (5 м) — предложить помощь
        if (dist <= 5f && Input.GetKeyDown(KeyCode.F))
        {
            HelpPilgrim();
        }
    }

    private void HelpPilgrim()
    {
        // Проверка: есть ли 20 золота или бинт?
        int gold = Inventory.Get("золото");
        bool hasBandage = Inventory.Get("бинт") > 0;

        if (gold >= 20)
        {
            Inventory.Remove("золото", 20);
            ControlsHint.Notice("Путник благодарит: +2 репутации Нейтралов");
            Debug.Log("[Pilgrim] помощь оказана: 20 золота, +2 репутации");
        }
        else if (hasBandage)
        {
            Inventory.Remove("бинт", 1);
            ControlsHint.Notice("Путник благодарит: +2 репутации Нейтралов");
            Debug.Log("[Pilgrim] помощь оказана: бинт, +2 репутации");
        }
        else
        {
            ControlsHint.Notice("Нужно 20 золота или бинт");
            return;
        }

        Reputation.Add(Faction.Neutral, 2);

        // B-57: благодарный путник указывает ближайший лагерь бандитов и ставит метку на карте
        PointToNearestCamp();

        // Путник уходит
        if (_pilgrim != null && !_pilgrim.IsDead)
        {
            _pilgrim.SetHome(Vector3.zero, 0f);
        }
        _pilgrim = null;
    }

    /// <summary>
    /// B-57: путник говорит «Видел лагерь <фракция> к <направлению>…» и ставит метку `Waypoint`
    /// на центр ближайшего лагеря (40–300 м от героя — то же «интересное» кольцо, что у слухов M14).
    /// Уже стоящая метка перезаписывается только если новый лагерь ближе. Нет лагерей в 40–300 м —
    /// путник просто благодарит (метки нет). Публичный API `Waypoint.Set/Has/Distance` — без хаков.
    /// </summary>
    private void PointToNearestCamp()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 from = player.transform.position;
        BanditCamp.CampInfo nearest = default;
        float bestDist = float.MaxValue;
        foreach (var camp in BanditCamp.Camps)
        {
            Vector3 d = camp.center - from;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist >= 40f && dist <= 300f && dist < bestDist)
            {
                bestDist = dist;
                nearest = camp;
            }
        }

        if (bestDist == float.MaxValue)
        {
            Debug.Log("[Pilgrim] рядом лагерей нет");
            return;
        }

        // Метка перезаписывается только если новый лагерь ближе текущей метки (аналогия M14)
        if (!Waypoint.Has || bestDist < Waypoint.Distance)
            Waypoint.Set(nearest.center);

        string dir = CompassDative(from, nearest.center);
        ControlsHint.Notice($"Путник указал лагерь: к {dir}, {bestDist:0} м");
        Debug.Log($"[Pilgrim] метка на лагерь: ({nearest.center.x:0},{nearest.center.z:0}), {bestDist:0} м");
    }

    /// <summary>B-57: направление в дательном падеже (к северо-востоку…), как Waypoint.Compass (север = +Z).</summary>
    private static string CompassDative(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from;
        d.y = 0f;
        if (d.sqrMagnitude < 0.0001f) return "месту";
        float angle = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; // 0 = север (+Z)
        if (angle < 0f) angle += 360f;
        if (angle < 22.5f || angle >= 337.5f) return "северу";
        if (angle < 67.5f) return "северо-востоку";
        if (angle < 112.5f) return "востоку";
        if (angle < 157.5f) return "юго-востоку";
        if (angle < 202.5f) return "югу";
        if (angle < 247.5f) return "юго-западу";
        if (angle < 292.5f) return "западу";
        return "северо-западу";
    }
}