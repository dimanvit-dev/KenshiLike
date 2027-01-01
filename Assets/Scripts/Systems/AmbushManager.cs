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
        _nextAmbushTime = Time.time + Random.Range(240f, 420f); // M43: первые 4–7 минут — нападений реже
    }

    private void Update()
    {
        if (Time.time < _nextAmbushTime) return;
        if (_ambushActive) return; // не больше одной засады

        var player = GameObject.Find("Player");
        if (player == null) return;

        // M28: в Долине новичка засад нет; после выхода из неё — передышка
        Vector3 here = player.transform.position;
        if (BiomeMap.InStarterValley(here.x, here.z, 5f))
        {
            _nextAmbushTime = Time.time + Random.Range(180f, 300f);
            return;
        }

        // M27 (Agent A): засада — только когда герой идёт пешком (не стоит и не плывёт)
        var pc = player.GetComponent<PlayerController>();
        if (pc == null || pc.LastSpeed < 1.5f || PlayerController.Swimming) return;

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
        _nextAmbushTime = Time.time + Random.Range(240f, 420f);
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
        // M27 (Agent A): засада в 30–40 м ЗА СПИНОЙ идущего героя (против направления движения,
        // если герой стоит — за спиной относительно взгляда), на суше и не на крутом склоне
        var player = GameObject.Find("Player");
        var wg = WorldGenerator.Instance;
        Vector3 behind = heroPos;
        if (player != null)
        {
            var pc = player.GetComponent<PlayerController>();
            Vector3 back = pc != null && pc.LastMove.sqrMagnitude > 0.01f
                ? -new Vector3(pc.LastMove.x, 0f, pc.LastMove.z).normalized
                : -new Vector3(player.transform.forward.x, 0f, player.transform.forward.z).normalized;
            float dist = Random.Range(30f, 40f);
            Vector3 candidate = heroPos + back * dist;
            bool ok = wg == null || (wg.WaterDepthAt(candidate.x, candidate.z) < 0.2f && wg.GetSlope(candidate.x, candidate.z, 2f) < 0.5f);
            if (!ok)
            {
                // за спиной вода/склон — ищем сторону по кругу
                for (int k = 1; k <= 8 && !ok; k++)
                {
                    Vector3 dir = Quaternion.Euler(0f, k * 40f * (k % 2 == 0 ? 1f : -1f), 0f) * back;
                    candidate = heroPos + dir * dist;
                    if (wg == null || (wg.WaterDepthAt(candidate.x, candidate.z) < 0.2f && wg.GetSlope(candidate.x, candidate.z, 2f) < 0.5f)) ok = true;
                }
            }
            behind = candidate;
        }

        // M28: засада не появляется в самой Долине новичка — при вызове выносим точку за её границу
        if (BiomeMap.InStarterValley(behind.x, behind.z, 5f))
        {
            Vector2 dir = new Vector2(behind.x - heroPos.x, behind.z - heroPos.z);
            if (dir.sqrMagnitude < 0.01f) dir = new Vector2(0f, 1f);
            dir.Normalize();
            float outR = BiomeMap.ValleySafeRadius + 18f;
            float bx = dir.x * outR, bz = dir.y * outR;
            behind = new Vector3(bx, wg != null ? wg.GetHeight(bx, bz) : 0f, bz);
        }

        int count = Random.Range(2, 4); // M43: 2–3 бандита в засаде (было 2–4)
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

        // B-35: выкуп у засады — G рядом с бандитами засады (10 м) при ≥ 60 золота
        if (Input.GetKeyDown(KeyCode.G))
        {
            TryPayRansom(player.transform.position);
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

    /// <summary>B-35: выкуп у засады — G рядом с бандитами (10 м) при ≥ 60 золота: списать 60, бандиты мирные и исчезают через 3 с.</summary>
    private void TryPayRansom(Vector3 heroPos)
    {
        Debug.Log("[Ambush] TryPayRansom вызван");
        
        // Найти ближайшего бандита засады в 10 м
        Bandit nearest = null;
        float bestDist = float.MaxValue;
        foreach (var b in _ambushBandits)
        {
            if (b == null || b.IsDead) continue;
            float d = Vector3.Distance(b.transform.position, heroPos);
            if (d < bestDist) { bestDist = d; nearest = b; }
        }

        if (nearest == null || bestDist > 10f)
        {
            Debug.Log($"[Ambush] TryPayRansom отказ: nearest={(nearest == null ? "null" : "есть")}, bestDist={bestDist:0}");
            ControlsHint.Notice("Рядом нет бандитов засады");
            return;
        }

        // Проверка: есть ли 60 золота?
        int gold = Inventory.Get("золото");
        if (gold < 60)
        {
            ControlsHint.Notice("Нужно 60 золота для выкупа");
            Debug.Log("[Ambush] отказ: не хватает золота для выкупа");
            return;
        }

        // Списание золота
        Inventory.Remove("золото", 60);

        // Бандиты становятся мирными и исчезают через 3 с
        foreach (var b in _ambushBandits)
        {
            if (b == null || b.IsDead) continue;
            b.SetHostile(false);
            // Исчезновение через 3 с — упрощённо: Destroy сразу или через Invoke
            Destroy(b.gameObject, 3f);
        }

        ControlsHint.Notice("Засада взяла выкуп: 60 золота");
        Debug.Log("[Ambush] засада взяла выкуп: 60 золота, бандиты разойдутся через 3 с");
        _ambushActive = false;
        _ambushBandits.Clear();
    }
}