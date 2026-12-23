using UnityEngine;

/// <summary>
/// T-279: Плен героя и побег (Kenshi/Bannerlord). Проиграв бандитам, герой может
/// очнуться в плену: откупиться, подкупить охрану, сбежать из клетки или ждать помощи
/// союзников. Упрощённо:
/// — HeroCaptivity.BribeGuards(): подкупить охрану (шанс 50%);
/// — HeroCaptivity.Escape(): сбежать из клетки (шанс 40%);
/// — счётчики: Ransomed, Escaped, Rescued.
/// </summary>
public static class HeroCaptivity
{
    private static int _ransomed;
    private static int _escaped;
    private static int _rescued;

    /// <summary>Откупов.</summary>
    public static int Ransomed => _ransomed;
    /// <summary>Побегов.</summary>
    public static int Escaped => _escaped;
    /// <summary>Спасений союзниками.</summary>
    public static int Rescued => _rescued;

    /// <summary>T-279: подкупить охрану. Возвращает true, если удалось (50%).</summary>
    public static bool BribeGuards()
    {
        if (Random.value < 0.5f)
        {
            _ransomed++;
            ControlsHint.Notice("💰 Охрана откупилась — герой на свободе");
            Debug.Log($"[HeroCaptivity] откуп #{_ransomed}");
            return true;
        }
        Debug.Log("[HeroCaptivity] подкуп провален");
        return false;
    }

    /// <summary>T-279: сбежать из клетки. Возвращает true, если удалось (40%).</summary>
    public static bool Escape()
    {
        if (Random.value < 0.4f)
        {
            _escaped++;
            ControlsHint.Notice("⛓️ Побег из клетки удался!");
            Debug.Log($"[HeroCaptivity] побег #{_escaped}");
            return true;
        }
        Debug.Log("[HeroCaptivity] побег провален");
        return false;
    }

    /// <summary>T-279: спасение союзниками.</summary>
    public static void NoteRescued()
    {
        _rescued++;
        Debug.Log($"[HeroCaptivity] спасение #{_rescued}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _ransomed = 0;
        _escaped = 0;
        _rescued = 0;
    }
}