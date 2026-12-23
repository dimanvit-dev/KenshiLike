using UnityEngine;

/// <summary>
/// T-192: Тюрьма, залог и побег (The Long Dark). Если героя схватила стража, можно заплатить
/// залог, отсидеть срок или сбежать; побег усложняет розыск и вооружает охотников. Упрощённо:
/// — JailEscape.Escape(): сбежать из тюрьмы (шанс 50%);
/// — счётчики: Escaped, Captured.
/// </summary>
public static class JailEscape
{
    private static int _escaped;
    private static int _captured;
    private static int _bailsPaid;

    /// <summary>Побегов совершено.</summary>
    public static int Escaped => _escaped;
    /// <summary>Поймано.</summary>
    public static int Captured => _captured;
    /// <summary>Залогов уплачено.</summary>
    public static int BailsPaid => _bailsPaid;

    /// <summary>T-192: сбежать из тюрьмы. Возвращает true, если побег successful (50%).</summary>
    public static bool Escape()
    {
        if (Random.value < 0.5f)
        {
            _escaped++;
            ControlsHint.Notice("🏃 Побег из тюрьмы successful!");
            Debug.Log($"[JailEscape] побег #{_escaped}");
            return true;
        }

        _captured++;
        ControlsHint.Notice("⛓️ Побег провален: возвращены в камеру");
        Debug.Log($"[JailEscape] провал #{_captured}");
        return false;
    }

    /// <summary>T-192: заплатить залог.</summary>
    public static bool PayBail()
    {
        if (Inventory.Get("золото") < 100) { ControlsHint.Notice("⛓️ Залог: нужно 100 золота"); return false; }

        Inventory.Remove("золото", 100);
        _bailsPaid++;
        ControlsHint.Notice("⛓️ Залог уплачен: свободен");
        Debug.Log($"[JailEscape] залог #{_bailsPaid}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _escaped = 0;
        _captured = 0;
        _bailsPaid = 0;
    }
}