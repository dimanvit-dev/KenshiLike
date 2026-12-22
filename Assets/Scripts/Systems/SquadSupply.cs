using UnityEngine;

/// <summary>
/// T-061: Снабжение отряда припасами (Starsector). Спутники расходуют еду: раз в 3 минуты
/// 1 «еда» за живого спутника; запаса нет — спутники слабеют (−5 HP) и отряд ропщет.
/// Пополнение: у торговцев и в лагерях (существующая еда). Вызывается каждый кадр из
/// SquadSupplyDriver.
/// </summary>
public static class SquadSupply
{
    private static float _nextFeedTime = -1f;
    private const float FeedInterval = 180f; // раз в 3 минуты

    private static int _consumed;
    private static int _starveEvents;

    /// <summary>Сколько еды съедено отрядом.</summary>
    public static int Consumed => _consumed;

    /// <summary>Сколько раз отряду не хватало еды.</summary>
    public static int StarveEvents => _starveEvents;

    /// <summary>Вызывается каждый кадр из SquadSupplyDriver.</summary>
    public static void Tick()
    {
        if (_nextFeedTime < 0f) _nextFeedTime = Time.time + FeedInterval;

        if (Time.time >= _nextFeedTime)
        {
            _nextFeedTime = Time.time + FeedInterval;
            ConsumeForSquad();
        }
    }

    /// <summary>T-061: съесть 1 «еда» за живого спутника; нет еды — −5 HP каждому и уведомление.</summary>
    public static void ConsumeForSquad()
    {
        int companions = Companion.AliveCount;
        if (companions <= 0) return;

        int have = Inventory.Get("еда");
        if (have >= companions)
        {
            Inventory.Remove("еда", companions);
            _consumed += companions;
            ControlsHint.Notice($"🍞 Снабжение отряда: −{companions} еды ({companions} спутник(ов))");
            Debug.Log($"[SquadSupply] съедено {companions} еды");
        }
        else
        {
            _starveEvents++;
            ControlsHint.Notice("⚠️ Еды на отряд не хватает — спутники слабеют (−5 HP)");
            foreach (var c in Companion.Companions)
                if (c != null && !c.IsDead) c.TakeDamage(5f, Vector3.zero, true);
            Debug.Log($"[SquadSupply] голод отряда #{_starveEvents}");
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _nextFeedTime = -1f;
        _consumed = 0;
        _starveEvents = 0;
    }
}

/// <summary>Драйвер снабжения отряда.</summary>
public class SquadSupplyDriver : MonoBehaviour
{
    private void Update() => SquadSupply.Tick();
}