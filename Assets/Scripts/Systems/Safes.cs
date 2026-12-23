using UnityEngine;

/// <summary>
/// T-249: Сейфы и банковские ячейки (Kenshi/Bannerlord). В богатых домах и банках
/// встречаются сейфы; их вскрывают инструментами, отмычками или шумом, рискуя привлечь
/// стражу и потратить время. Упрощённо:
/// — Safes.Open(): вскрыть сейф (шанс 50%; стража 20%);
/// — счётчики: Opened, Alarm.
/// </summary>
public static class Safes
{
    private static int _opened;
    private static int _alarm;
    private static int _lootTaken;

    /// <summary>Сейфов вскрыто.</summary>
    public static int Opened => _opened;
    /// <summary>Тревог.</summary>
    public static int Alarm => _alarm;
    /// <summary>Лута получено.</summary>
    public static int LootTaken => _lootTaken;

    /// <summary>T-249: вскрыть сейф. Возвращает true, если вскрыт (50%).</summary>
    public static bool Open()
    {
        if (Random.value < 0.5f)
        {
            _opened++;
            int gold = Random.Range(30, 120);
            Inventory.Add("золото", gold, false);
            _lootTaken += gold;
            ControlsHint.Notice($"🔓 Сейф вскрыт: +{gold} золота");
            Debug.Log($"[Safes] вскрытие #{_opened}: +{gold}");
            // Стража: 20%
            if (Random.value < 0.2f)
            {
                _alarm++;
                ControlsHint.Notice("🚨 Стража поднята!");
                Debug.Log($"[Safes] тревога #{_alarm}");
            }
            return true;
        }

        ControlsHint.Notice("🔒 Сейф не поддаётся");
        Debug.Log("[Safes] вскрытие провалено");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _opened = 0;
        _alarm = 0;
        _lootTaken = 0;
    }
}