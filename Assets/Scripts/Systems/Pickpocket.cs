using UnityEngine;

/// <summary>
/// T-109: Карманные кражи и взлом замков (Project Zomboid). Кража у торговцев и горожан
/// и вскрытие сундуков или дверей в городах зависят от скрытности и навыка; провал —
/// репутация/стража. Упрощённо:
/// — Pickpocket.TrySteal(): попытка кражи (шанс = 0.3 + Stealth bonus); успех → +золото;
/// — провал → репутация города −1 (упрощённо: счётчик Failures);
/// — Lockpick.TryOpen(): вскрытие замка (шанс 0.4 + навык); успех →+loot; провал → Failure;
/// — счётчики: Steals, PickpocketFailures, Lockpicks.
/// </summary>
public static class Pickpocket
{
    private static int _steals;
    private static int _failures;
    private static int _lockpicks;

    /// <summary>Успешных краж.</summary>
    public static int Steals => _steals;
    /// <summary>Провалов (кража/взлом).</summary>
    public static int Failures => _failures;
    /// <summary>Вскрыто замков.</summary>
    public static int Lockpicks => _lockpicks;

    /// <summary>T-109: попытка карманной кражи. Возвращает true при успехе.</summary>
    public static bool TrySteal()
    {
        // Упрощённо: в скрытности шанс выше
        float chance = Stealth.IsSneaking ? 0.6f : 0.3f;
        if (Random.value < chance)
        {
            _steals++;
            int gold = Random.Range(5, 20);
            Inventory.Add("золото", gold, false);
            ControlsHint.Notice($"🪙 Кража удалась: +{gold} золота");
            Debug.Log($"[Pickpocket] кража #{_steals}: +{gold} золота");
            return true;
        }

        _failures++;
        ControlsHint.Notice("🚨 Кража провалена!");
        Debug.Log($"[Pickpocket] кража провалена #{_failures}");
        return false;
    }

    /// <summary>T-109: попытка вскрыть замок. Возвращает true при успехе.</summary>
    public static bool TryLockpick()
    {
        float chance = Stealth.IsSneaking ? 0.55f : 0.4f;
        if (Random.value < chance)
        {
            _lockpicks++;
            ControlsHint.Notice("🔓 Замок вскрыт");
            Debug.Log($"[Pickpocket] вскрытие #{_lockpicks}");
            return true;
        }

        _failures++;
        ControlsHint.Notice("🔒 Замок не поддаётся!");
        Debug.Log($"[Pickpocket] вскрытие провалено #{_failures}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _steals = 0;
        _failures = 0;
        _lockpicks = 0;
    }
}