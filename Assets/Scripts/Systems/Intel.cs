using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-065: Разведка и слухи о врагах (Starsector). Покупка разведданных показывает
/// направление вражеских отрядов, цели рейдов и слабые места лагерей. Упрощённо:
/// — раз в 2–4 минуты у героя появляется «разведчик» (невидимая точка);
/// — если заплатить 30 золота (авто при подходе ≤3 м), герой получает разведку:
///   направление и дистанцию до ближайшего вражеского лагеря, слабое место (фракция);
/// — разведка логируется и попадает в WorldEventFeed.
/// </summary>
public static class Intel
{
    private static float _nextScoutTime = -1f;
    private static Vector3 _scoutPos;
    private static bool _scoutActive;
    private static int _purchases;

    /// <summary>Сколько раз куплена разведка.</summary>
    public static int Purchases => _purchases;

    /// <summary>Вызывается каждый кадр из IntelDriver.</summary>
    public static void Tick()
    {
        // Появление разведчика: раз в 2–4 минуты
        if (_nextScoutTime < 0f) _nextScoutTime = Time.time + Random.Range(120f, 240f);
        if (Time.time >= _nextScoutTime && !_scoutActive)
        {
            SpawnScout();
            _nextScoutTime = Time.time + Random.Range(120f, 240f);
        }

        if (!_scoutActive) return;

        var player = GameObject.Find("Player");
        if (player == null) return;

        // Покупка разведки: герой в 3 м от разведчика и есть 30 золота
        if (Vector3.Distance(player.transform.position, _scoutPos) <= 3f && Inventory.Get("золото") >= 30)
        {
            Inventory.Remove("золото", 30);
            _scoutActive = false;
            _purchases++;
            RevealIntel(player.transform.position);
        }
    }

    private static void SpawnScout()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 heroPos = player.transform.position;
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(8f, 15f);
        Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

        var wg = WorldGenerator.Instance;
        float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
        _scoutPos = new Vector3(flat.x, y, flat.y);
        _scoutActive = true;

        ControlsHint.Notice("🕵️ Разведчик рядом: 30 золота за разведданные о врагах");
        WorldEventFeed.Report("Разведчик появился рядом", 0, _scoutPos);
        Debug.Log($"[Intel] разведчик появился: ({_scoutPos.x:0}, {_scoutPos.z:0})");
    }

    private static void RevealIntel(Vector3 heroPos)
    {
        // Ближайший вражеский лагерь
        var camps = BanditCamp.Camps;
        if (camps.Count == 0)
        {
            ControlsHint.Notice("🕵️ Разведка: вражеских лагерей рядом не замечено");
            return;
        }

        BanditCamp.CampInfo nearest = camps[0];
        float nearestDist = Vector3.Distance(heroPos, nearest.center);
        foreach (var camp in camps)
        {
            float d = Vector3.Distance(heroPos, camp.center);
            if (d < nearestDist) { nearestDist = d; nearest = camp; }
        }

        Vector3 dir = nearest.center - heroPos;
        dir.y = 0f;
        string direction = dir.magnitude > 0.01f ? Vector3.Angle(Vector3.forward, dir).ToString("0") + "°" : "—";

        string factionName = Factions.Russian(nearest.faction);
        ControlsHint.Notice($"🕵️ Разведка: лагерь {factionName} в {nearestDist:0} м, направление {direction}");
        WorldEventFeed.Report($"Разведка: лагерь {factionName} ({nearestDist:0} м)", 0, nearest.center);
        Debug.Log($"[Intel] разведка #{_purchases}: лагерь {factionName}, {nearestDist:0} м");
    }

    /// <summary>T-065: форсировать появление разведчика (для теста -inteltest).</summary>
    public static void ForceSpawnScout() => SpawnScout();

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _nextScoutTime = -1f;
        _scoutActive = false;
        _purchases = 0;
    }
}

/// <summary>Драйвер разведки.</summary>
public class IntelDriver : MonoBehaviour
{
    private void Update() => Intel.Tick();
}