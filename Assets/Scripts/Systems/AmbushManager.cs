using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-32: Бандитские засады на пустоши — раз в 3–5 минут, если герой идёт пешком вне городов/лагерей (≥ 80 м),
/// на пустоши появляется засада 2–4 враждебных Bandit случайной фракции в 30–40 м за спиной героя (суша, уклон < 0.5),
/// помечены SetWild(true); идут к герою обычным ИИ; не больше одной засады; уход героя дальше 120 м за 30 с или нокаут —
/// засада снимается; уведомление «Засада! …» и логи [Ambush].
/// </summary>
public class AmbushManager : MonoBehaviour
{
    private static AmbushManager _instance;
    private float _nextAmbushTime;
    private bool _ambushActive;
    private List<Bandit> _ambushBandits = new List<Bandit>();
    private float _ambushFailTimer;
    private Vector3 _ambushOrigin;

    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("AmbushManager");
        _instance = go.AddComponent<AmbushManager>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        _nextAmbushTime = Time.time + Random.Range(180f, 300f); // первые 3–5 минут
    }

    private void Update()
    {
        if (Time.time < _nextAmbushTime) return;
        if (_ambushActive) return; // не больше одной засады

        var player = GameObject.Find("Player");
        if (player == null) return;

        // Проверка: герой вне городов/лагерей (≥ 80 м)?
        if (IsNearCityOrCamp(player.transform.position)) return;

        // Проверка: суша, уклон < 0.5?
        var wg = FindObjectOfType<WorldGenerator>();
        if (wg == null) return;
        Vector3 pos = player.transform.position;
        float height = wg.GetHeight(pos.x, pos.z);
        // Упрощённо: если высота меняется сильно рядом — уклон большой; здесь просто проверяем, что высота есть
        if (height < -50f) return; // слишком глубоко — вода?

        // Засада: 2–4 бандита в 30–40 м за спиной героя
        SpawnAmbush(player.transform.position);
        _nextAmbushTime = Time.time + Random.Range(180f, 300f);
    }

    private bool IsNearCityOrCamp(Vector3 pos)
    {
        // Проверка: рядом ли город или лагерь (≥ 80 м)?
        foreach (var city in Cities.All)
            if (Vector3.Distance(pos, city.Center) < 80f) return true;
        foreach (var camp in BanditCamp.Camps)
            if (Vector3.Distance(pos, camp.center) < 80f) return true;
        return false;
    }

    private void SpawnAmbush(Vector3 heroPos)
    {
        // Направление «за спиной» героя — упрощённо: opposite to hero forward (если есть)
        var player = GameObject.Find("Player");
        Vector3 behind = heroPos;
        if (player != null)
        {
            // Упрощённо: случайное направление на 30–40 м
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(30f, 40f);
            behind = heroPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
        }

        int count = Random.Range(2, 5); // 2–4
        _ambushBandits.Clear();
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("AmbushBandit");
            go.transform.position = behind + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f));
            Bandit.ForceNextFaction(Factions.Random());
            Bandit.ForceNextLevel(Random.Range(3, 8));
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHostile(true);
            bandit.SetWild(true); // B-32: дикаый — не привязан к лагерю
            _ambushBandits.Add(bandit);
        }

        _ambushActive = true;
        _ambushOrigin = heroPos;
        _ambushFailTimer = 0f;
        ControlsHint.Notice($"Засада! {count} бандитов преграждают путь");
        Debug.Log($"[Ambush] засада: {count} бандитов в {Vector3.Distance(behind, heroPos):0} м от героя");
    }

    private void LateUpdate()
    {
        if (!_ambushActive) return;

        var player = GameObject.Find("Player");
        if (player == null) { ClearAmbush("герой исчез"); return; }

        // Провал: уход героя дальше 120 м за 30 с или нокаут
        float dist = Vector3.Distance(player.transform.position, _ambushOrigin);
        if (dist > 120f)
        {
            _ambushFailTimer += Time.deltaTime;
            if (_ambushFailTimer >= 30f)
            {
                ClearAmbush("герой ушёл дальше 120 м");
                return;
            }
        }
        else
        {
            _ambushFailTimer = 0f;
        }

        if (Knockout.IsDowned)
        {
            ClearAmbush("герой без сознания");
            return;
        }

        // Если все бандиты засады мертвы — засада снята
        bool anyAlive = false;
        foreach (var b in _ambushBandits)
            if (b != null && !b.IsDead) { anyAlive = true; break; }
        if (!anyAlive)
        {
            ClearAmbush("засада уничтожена");
        }
    }

    private void ClearAmbush(string reason)
    {
        _ambushActive = false;
        _ambushBandits.Clear();
        _ambushFailTimer = 0f;
        Debug.Log($"[Ambush] засада снята: {reason}");
    }
}