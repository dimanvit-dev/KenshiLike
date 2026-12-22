using UnityEngine;

/// <summary>
/// T-047: Болезни и инфекции (Project Zomboid). Грязная вода, раны и укусы дают инфекции
/// с симптомами; лечатся травами, зельями или у лекаря. Упрощённо: при получении раны
/// (Wounds.TryWound) — шанс 25% на инфекцию; симптом: 1 HP/с урона пока инфекция активна;
/// лечится у лекаря (WanderingHealer, B-68) или самостоятельно через 180 с (иммунитет).
/// </summary>
public static class Infections
{
    private static bool _infected;
    private static float _infectedAt;
    private static float _lastNotice;
    private const float AutoCureTime = 180f; // самостоятельное выздоровление через 3 минуты

    /// <summary>Герой болен инфекцией?</summary>
    public static bool IsInfected => _infected;

    /// <summary>Попытка заразиться (вызывается из Wounds.TryWound при получении раны).</summary>
    public static void TryInfect()
    {
        if (_infected) return;
        if (Random.value < 0.25f) // 25% шанс
        {
            _infected = true;
            _infectedAt = Time.time;
            ControlsHint.Notice("🤒 Инфекция! Рана гноится — 1 HP/с, ищите лекаря");
            WorldEventFeed.Report("Инфекция: рана гноится", 1);
            Debug.Log("[Infections] инфекция получена (рана гноится)");
        }
    }

    /// <summary>Вылечить инфекцию (лекарь или иммунная система).</summary>
    public static void Cure()
    {
        if (!_infected) return;
        _infected = false;
        ControlsHint.Notice("Инфекция вылечена");
        Debug.Log("[Infections] инфекция вылечена");
    }

    /// <summary>Вызывается каждый кадр из InfectionsDriver: урон 1 HP/с при инфекции.</summary>
    public static void Tick()
    {
        if (!_infected) return;

        var player = GameObject.Find("Player");
        if (player == null) return;

        // Самостоятельное выздоровление через 180 с
        if (Time.time - _infectedAt >= AutoCureTime)
        {
            Cure();
            return;
        }

        // Урон: 1 HP/с
        var combat = player.GetComponent<SwordCombat>();
        if (combat != null)
        {
            combat.TakeDamage(1f * Time.deltaTime);

            // Уведомление раз в 15 с
            if (Time.time - _lastNotice > 15f)
            {
                _lastNotice = Time.time;
                ControlsHint.Notice("Инфекция: −1 HP/с (лекарь или 180 с)");
            }
        }
    }

    /// <summary>T-047: форсировать инфекцию (для теста -infectiontest).</summary>
    public static void ForceInfect()
    {
        if (_infected) return;
        _infected = true;
        _infectedAt = Time.time;
        ControlsHint.Notice("🤒 Инфекция (тест)!");
        Debug.Log("[Infections] инфекция форсирована (тест)");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _infected = false;
        _infectedAt = 0f;
        _lastNotice = 0f;
    }
}

/// <summary>Драйвер инфекций.</summary>
public class InfectionsDriver : MonoBehaviour
{
    private void Update() => Infections.Tick();
}