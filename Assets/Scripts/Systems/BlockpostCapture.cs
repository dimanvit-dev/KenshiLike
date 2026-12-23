using UnityEngine;

/// <summary>
/// T-237: Захват блокпоста (Kenshi). Очищенный блокпост или вышка занимается как опорный
/// пункт с убежищем, ремонтом и торговцем; его нужно защищать от контратак. Упрощённо:
/// — BlockpostCapture.Capture(): захватить блокпост;
/// — счётчики: Captured, Defended.
/// </summary>
public static class BlockpostCapture
{
    private static int _captured;
    private static int _defended;

    /// <summary>Блокпостов захвачено.</summary>
    public static int Captured => _captured;
    /// <summary>Контратак отражено.</summary>
    public static int Defended => _defended;

    /// <summary>T-237: захватить блокпост.</summary>
    public static void Capture()
    {
        _captured++;
        ControlsHint.Notice("🏰 Блокпост захвачен: опорный пункт");
        Debug.Log($"[BlockpostCapture] захват #{_captured}");
    }

    /// <summary>T-237: контратака отражена.</summary>
    public static void NoteDefended()
    {
        _defended++;
        ControlsHint.Notice("⚔️ Контратака отражена");
        Debug.Log($"[BlockpostCapture] оборона #{_defended}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _captured = 0;
        _defended = 0;
    }
}