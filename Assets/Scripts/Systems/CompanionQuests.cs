using UnityEngine;

/// <summary>
/// T-170: Личные квесты и лояльность спутников (Gothic / Elex). У спутников появляются
/// личные просьбы и история; выполнение повышает лояльность и открывает приёмы, а отказ
/// может привести к уходу. Упрощённо:
/// — CompanionQuests.Accept(): принять просьбу (требует времени);
/// — CompanionQuests.Complete(): выполнить (лояльность +);
/// — счётчики: Accepted, Completed, Left.
/// </summary>
public static class CompanionQuests
{
    private static int _accepted;
    private static int _completed;
    private static int _left;
    private static int _loyalty;

    /// <summary>Просьб принято.</summary>
    public static int Accepted => _accepted;
    /// <summary>Выполнено.</summary>
    public static int Completed => _completed;
    /// <summary>Ушло спутников.</summary>
    public static int Left => _left;
    /// <summary>Лояльность.</summary>
    public static int Loyalty => _loyalty;

    /// <summary>T-170: принять просьбу. Возвращает true, если принято.</summary>
    public static bool Accept()
    {
        _accepted++;
        ControlsHint.Notice($"📜 Личная просьба принята (всего {_accepted})");
        Debug.Log($"[CompanionQuests] принято #{_accepted}");
        return true;
    }

    /// <summary>T-170: выполнить просьбу. Возвращает true, если выполнено (80% успех).</summary>
    public static bool Complete()
    {
        if (_accepted <= 0) { ControlsHint.Notice("📜 Нет активных просьб"); return false; }

        if (Random.value < 0.8f)
        {
            _completed++;
            _loyalty += 10;
            ControlsHint.Notice($"🤝 просьба выполнена: лояльность {_loyalty}");
            Debug.Log($"[CompanionQuests] выполнено #{_completed}: лояльность {_loyalty}");
            return true;
        }

        _left++;
        ControlsHint.Notice("💔 Спутник ушёл: отказ");
        Debug.Log($"[CompanionQuests] уход #{_left}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _accepted = 0;
        _completed = 0;
        _left = 0;
        _loyalty = 0;
    }
}