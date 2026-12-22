using UnityEngine;

/// <summary>
/// T-053: Дорога как испытание (Outward). Дальние переходы требуют запаса еды, воды,
/// тёплой одежды и укрытия от стихии; маршрут надо планировать. Упрощённо: Journey
/// считает пройденное расстояние; каждая веха 500 м — проверка припасов:
/// нет еды → «Дорога — испытание: без еды» + −5 сытости; холод (Temperature &lt; 25) →
/// «нужна тёплая одежда»; веха считается только если герой реально движется.
/// </summary>
public static class Journey
{
    private static float _totalDistance;
    private static int _milestones;
    private static Vector3 _lastPos;
    private static bool _hasLast;

    /// <summary>Пройденное расстояние (м).</summary>
    public static float TotalDistance => _totalDistance;

    /// <summary>Число вех (каждые 500 м).</summary>
    public static int Milestones => _milestones;

    /// <summary>Вызывается каждый кадр из JourneyDriver.</summary>
    public static void Tick()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 pos = player.transform.position;
        if (_hasLast)
        {
            float delta = Vector3.Distance(pos, _lastPos);
            if (delta < 50f) // защита от телепортаций
            {
                _totalDistance += delta;

                // Веха каждые 500 м
                if (_totalDistance >= (_milestones + 1) * 500f)
                {
                    _milestones++;
                    CheckSupplies();
                }
            }
        }
        _lastPos = pos;
        _hasLast = true;
    }

    private static void CheckSupplies()
    {
        // Еда: нет запаса → −5 сытости
        if (Inventory.Get("еда") == 0)
        {
            ControlsHint.Notice("🛤️ Дорога — испытание: нет еды (−5 сытости)");
            Hunger.Restore(Hunger.Value - 5f);
            Debug.Log($"[Journey] веха #{_milestones}: {_totalDistance:0} м — нет еды");
        }
        else
        {
            Debug.Log($"[Journey] веха #{_milestones}: {_totalDistance:0} м — еда есть");
        }

        // Холод: нет тёплой брони → уведомление
        if (Temperature.Warmth < 25f)
        {
            ControlsHint.Notice("🛤️ Дорога — испытание: холод (нужна тёплая одежда)");
            Debug.Log($"[Journey] веха #{_milestones}: холод {Temperature.Warmth:0}");
        }
    }

    /// <summary>T-053: добавить расстояние (для теста -journeytest).</summary>
    public static void AddDistance(float meters)
    {
        _totalDistance += meters;
        if (_totalDistance >= (_milestones + 1) * 500f)
        {
            _milestones++;
            CheckSupplies();
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _totalDistance = 0f;
        _milestones = 0;
        _hasLast = false;
    }
}

/// <summary>Драйвер путешествий.</summary>
public class JourneyDriver : MonoBehaviour
{
    private void Update() => Journey.Tick();
}