using UnityEngine;

/// <summary>
/// T-052: Выжившие соседи с потребностями (Project Zomboid). Нейтралы просят еду или
/// защиту, могут стать союзниками, но при голоде способны предать. Упрощённо: раз в 2–5 минут
/// у героя появляется выживший (нейтральный бандит «Survivor»); если дать еду (герой в 3 м
/// и еда в инвентаре) — +2 репутации Нейтралов, выживший уходит союзником; если игнорировать
/// 120 с — −1 репутации; если выживший ждёт 60 с без еды — предательство (становится врагом).
/// </summary>
public static class Survivors
{
    private static float _nextSpawnTime;
    private const float MinInterval = 120f, MaxInterval = 300f; // 2–5 минут
    private static GameObject _survivor;
    private static float _survivorSpawnedAt;
    private static int _aidCount;
    private static int _betrayCount;

    /// <summary>Число помощи выжившим (для тестов).</summary>
    public static int AidCount => _aidCount;

    /// <summary>Число предательств (для тестов).</summary>
    public static int BetrayCount => _betrayCount;

    /// <summary>Вызывается каждый кадр из SurvivorsDriver.</summary>
    public static void Tick()
    {
        if (_nextSpawnTime < 0f) _nextSpawnTime = Time.time + Random.Range(MinInterval, MaxInterval);

        // Спавн выжившего
        if (_survivor == null && Time.time >= _nextSpawnTime)
        {
            SpawnSurvivor();
            _nextSpawnTime = Time.time + Random.Range(MinInterval, MaxInterval);
        }

        if (_survivor == null) return;

        var player = GameObject.Find("Player");
        if (player == null) return;

        float dist = Vector3.Distance(player.transform.position, _survivor.transform.position);
        float waited = Time.time - _survivorSpawnedAt;

        // Give food: герой в 3 м и есть еда
        if (dist <= 3f && Inventory.Get("еда") > 0)
        {
            Inventory.Remove("еда", 1);
            Reputation.Add(Faction.Neutral, 2);
            _aidCount++;
            ControlsHint.Notice("🍞 Выживший накормлен: Нейтралы +2 репутации");
            WorldEventFeed.Report("Выживший накормлен", 0, _survivor.transform.position);
            Object.Destroy(_survivor);
            _survivor = null;
            Debug.Log($"[Survivors] выживший накормлен: помощи {_aidCount}");
            return;
        }

        // Предательство: ждёт 60 с без еды
        if (waited >= 60f && Inventory.Get("еда") == 0)
        {
            var bandit = _survivor.GetComponent<Bandit>();
            if (bandit != null) bandit.SetHostile(true);
            _betrayCount++;
            ControlsHint.Notice("😡 Выживший предательски напал (голод)!");
            WorldEventFeed.Report("Выживший предал (голод)", 1, _survivor.transform.position);
            Debug.Log($"[Survivors] предательство #{_betrayCount}");
            _survivor = null;
            return;
        }

        // Игнор 120 с: −1 репутации
        if (waited >= 120f)
        {
            Reputation.Add(Faction.Neutral, -1);
            ControlsHint.Notice("Выживший ушёл ни с чем: Нейтралы −1 репутации");
            Object.Destroy(_survivor);
            _survivor = null;
            Debug.Log("[Survivors] выживший проигнорирован: −1 репутации");
        }
    }

    private static void SpawnSurvivor()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 heroPos = player.transform.position;
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(8f, 15f);
        Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

        var wg = WorldGenerator.Instance;
        float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
        Vector3 pos = new Vector3(flat.x, y, flat.y);

        var go = new GameObject("Survivor");
        go.transform.position = pos;
        var bandit = go.AddComponent<Bandit>();
        bandit.SetFaction(Faction.Neutral);
        bandit.SetHostile(false); // нейтральный

        _survivor = go;
        _survivorSpawnedAt = Time.time;

        ControlsHint.Notice("🧍 Выживший просит еду (подойдите в 3 м)");
        WorldEventFeed.Report("Выживший просит еду", 0, pos);
        Debug.Log("[Survivors] выживший появился рядом");
    }

    /// <summary>T-052: форсировать появление выжившего (для теста -survivortest).</summary>
    public static void ForceSpawnSurvivor() => SpawnSurvivor();

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _nextSpawnTime = -1f;
        _survivor = null;
        _survivorSpawnedAt = 0f;
        _aidCount = 0;
        _betrayCount = 0;
    }
}

/// <summary>Драйвер выживших соседей.</summary>
public class SurvivorsDriver : MonoBehaviour
{
    private void Update() => Survivors.Tick();
}