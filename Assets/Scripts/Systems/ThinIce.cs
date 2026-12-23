using UnityEngine;

/// <summary>
/// T-295: Тонкий лёд и полыньи (Kenshi/Bannerlord). Замёрзшие реки и озёра
/// опасны: лёд трескается от бега, тяжести и тепла; провал в воду резко снижает
/// тепло и грозит гибелью. Упрощённо:
/// — ThinIce.Cross(): пересесть лёд (шанс 70%);
/// — счётчики: Crossed, Fell.
/// </summary>
public static class ThinIce
{
    private static int _crossed;
    private static int _fell;

    /// <summary>Пересечено льда.</summary>
    public static int Crossed => _crossed;
    /// <summary>Провалов.</summary>
    public static int Fell => _fell;

    /// <summary>T-295: пересечь лёд. Возвращает true, если пересёк безопасно (70%).</summary>
    public static bool Cross()
    {
        if (Random.value < 0.7f)
        {
            _crossed++;
            ControlsHint.Notice("🧊 Лёд выдержал");
            Debug.Log($"[ThinIce] пересечение #{_crossed}");
            return true;
        }
        _fell++;
        ControlsHint.Notice("🧊 Лёд треснул — провал в воду!");
        Debug.Log($"[ThinIce] провал #{_fell}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _crossed = 0;
        _fell = 0;
    }
}