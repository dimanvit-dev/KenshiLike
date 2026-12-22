using UnityEngine;

/// <summary>
/// T-099: Сигнальный дым и спасение (The Long Dark). Можно подать сигнал дымом, костром
/// или ракетой, привлекая караван и охотников или врагов; NPC реагируют. Упрощённо:
/// — сигнал: игрок подаёт сигнал (клавиша G или событие) — тип (дым/костёр/ракета);
/// — реакция: караван/охотники/бандиты притягиваются к точке сигнала (упрощённо: счётчик + лог);
/// — счётчики: сигналов подано, караванов привлечено, врагов приманено.
/// </summary>
public static class SignalSmoke
{
    private static int _signalsSent;        // сигналов подано
    private static int _caravansAttracted; // караванов привлечено
    private static int _enemiesAttracted;  // врагов приманено

    /// <summary>Сигналов подано.</summary>
    public static int SignalsSent => _signalsSent;
    /// <summary>Караванов привлечено.</summary>
    public static int CaravansAttracted => _caravansAttracted;
    /// <summary>Врагов приманено.</summary>
    public static int EnemiesAttracted => _enemiesAttracted;

    /// <summary>T-099: подать сигнал (дым/костёр/ракета). Возвращает тип сигнала.</summary>
    public static string SendSignal(string type)
    {
        _signalsSent++;
        Debug.Log($"[SignalSmoke] сигнал #{_signalsSent}: {type}");

        // Упрощённо: каждый 3-й сигнал привлекает караван, каждый 4-й — врагов
        if (_signalsSent % 3 == 0)
        {
            _caravansAttracted++;
            ControlsHint.Notice($"🚨 Сигнал привлёк караван! (сигналов {_signalsSent})");
            WorldEventFeed.Report("Сигнал: караван привлечён", 0);
        }
        else if (_signalsSent % 4 == 0)
        {
            _enemiesAttracted++;
            ControlsHint.Notice($"⚠️ Сигнал приманил врагов! (сигналов {_signalsSent})");
            WorldEventFeed.Report("Сигнал: враги приманены", 1);
        }
        else
        {
            ControlsHint.Notice($"🔥 Сигнал подан: {type} (всего {_signalsSent})");
        }

        return type;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _signalsSent = 0;
        _caravansAttracted = 0;
        _enemiesAttracted = 0;
    }
}

/// <summary>Драйвер сигнального дыма: клавиша G.</summary>
public class SignalSmokeDriver : MonoBehaviour
{
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.G)) SignalSmoke.SendSignal("дым");
    }
}