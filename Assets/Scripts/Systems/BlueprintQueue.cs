using UnityEngine;

/// <summary>
/// T-224: Чертежи и очередь строительства (Kenshi/Bannerlord). Режим чертежей позволяет
/// заранее разметить постройки и очередь работ; строители расходуют ресурсы по мере
/// выполнения. Упрощённо:
/// — BlueprintQueue.Enqueue(): добавить постройку в очередь;
/// — счётчики: Queued, Completed.
/// </summary>
public static class BlueprintQueue
{
    private static int _queued;
    private static int _completed;

    /// <summary>Построек в очереди.</summary>
    public static int Queued => _queued;
    /// <summary>Построек завершено.</summary>
    public static int Completed => _completed;

    /// <summary>T-224: добавить постройку в очередь.</summary>
    public static void Enqueue()
    {
        _queued++;
        ControlsHint.Notice("📐 Чертёж: постройка добавлена в очередь");
        Debug.Log($"[BlueprintQueue] очередь #{_queued}");
    }

    /// <summary>T-224: постройка завершена.</summary>
    public static void NoteCompleted()
    {
        _completed++;
        Debug.Log($"[BlueprintQueue] завершено #{_completed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _queued = 0;
        _completed = 0;
    }
}