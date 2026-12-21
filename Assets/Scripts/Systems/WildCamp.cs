using UnityEngine;

/// <summary>
/// T-055: Привалы с палаткой в дикой местности (Outward). Можно разбить лагерь вне POI,
/// отдохнуть и приготовить еду, но погода или враги могут помешать. Упрощённо: если герой
/// стоит на месте 60 с вне POI (≥ 60 м от лагеря/города) — привал активен: +2 сытости/10 с,
/// уведомление «Привал разбит». Враги/погода могут прервать (ночная стыковка — враг рядом).
/// </summary>
public static class WildCamp
{
    private static float _stillTime;          // время бездействия
    private static Vector3 _lastPos;
    private static bool _hasLast;
    private static bool _campActive;
    private static float _lastFeedTime;
    private const float StillThreshold = 60f; // 60 с бездействия → привал
    private const float PoiRadius = 60f;       // ≥ 60 м от POI

    /// <summary>Привал активен?</summary>
    public static bool CampActive => _campActive;

    /// <summary>Вызывается каждый кадр из WildCampDriver.</summary>
    public static void Tick(float dt)
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 pos = player.transform.position;

        // Счётчик бездействия
        if (_hasLast && Vector3.Distance(pos, _lastPos) < 0.5f)
            _stillTime += dt;
        else
            _stillTime = 0f;

        _lastPos = pos;
        _hasLast = true;

        // Привал: 60 с бездействия вне POI
        if (!_campActive && _stillTime >= StillThreshold && !IsNearPoi(pos))
        {
            _campActive = true;
            ControlsHint.Notice("⛺ Привал разбит: отдых и приготовление еды (+2 сытости/10 с)");
            WorldEventFeed.Report("Привал разбит в дикой местности", 0, pos);
            Debug.Log($"[WildCamp] привал активен: бездействие {_stillTime:0} с");
        }

        // Прерывание привала: движение
        if (_campActive && _stillTime < 5f)
        {
            _campActive = false;
            _stillTime = 0f;
            ControlsHint.Notice("Привал брошен (движение)");
            Debug.Log("[WildCamp] привал прерван (движение)");
        }

        // Эффекты привала: +2 сытости/10 с
        if (_campActive && Time.time - _lastFeedTime >= 10f)
        {
            _lastFeedTime = Time.time;
            Hunger.Restore(Hunger.Value + 2f);
            Debug.Log($"[WildCamp] привал: сытость {Hunger.Value:0}");
        }
    }

    private static bool IsNearPoi(Vector3 pos)
    {
        // Лагеря
        foreach (var camp in BanditCamp.Camps)
            if (Vector3.Distance(pos, camp.center) <= PoiRadius) return true;

        // Города (упрощённо: нет публичAPI — проверим по имени GameObject?)
        // TODO: если есть CityManager — проверить здесь

        return false;
    }

    /// <summary>T-055: форсировать привал (для теста -wildcamptest).</summary>
    public static void ForceCamp()
    {
        _campActive = true;
        _stillTime = StillThreshold;
        ControlsHint.Notice("⛺ Привал форсирован (тест)");
        Debug.Log("[WildCamp] привал форсирован (тест)");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _stillTime = 0f;
        _hasLast = false;
        _campActive = false;
        _lastFeedTime = 0f;
    }
}

/// <summary>Драйвер привалов.</summary>
public class WildCampDriver : MonoBehaviour
{
    private void Update() => WildCamp.Tick(Time.deltaTime);
}