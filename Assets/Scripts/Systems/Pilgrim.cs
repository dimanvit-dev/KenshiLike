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

        // Путник уходит
        if (_pilgrim != null && !_pilgrim.IsDead)
        {
            _pilgrim.SetHome(Vector3.zero, 0f);
        }
        _pilgrim = null;
    }
}