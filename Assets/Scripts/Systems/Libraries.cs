using UnityEngine;

/// <summary>
/// T-176: Библиотеки и переписчики (Shadow of Mordor / War). Найденные книги и легенды
/// можно сдавать в городскую библиотеку за деньги и репутацию; переписчики открывают карты,
/// рецепты и сведения о фракциях. Упрощённо:
/// — Libraries.Donate(): сдать книгу (золото + репутация);
/// — счётчики: Donated, Reputation.
/// </summary>
public static class Libraries
{
    private static int _donated;
    private static int _reputation;

    /// <summary>Книг сдано.</summary>
    public static int Donated => _donated;
    /// <summary>Репутации получено.</summary>
    public static int Reputation => _reputation;

    /// <summary>T-176: сдать книгу. Возвращает true, если сдано.</summary>
    public static bool Donate()
    {
        if (Inventory.Get("книга") < 1) { ControlsHint.Notice("📚 Библиотека: нет книг"); return false; }

        Inventory.Remove("книга", 1);
        _donated++;
        _reputation += 5;
        ControlsHint.Notice($"📚 Книга сдана: репутация {_reputation}");
        Debug.Log($"[Libraries] сдача #{_donated}: репутация {_reputation}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _donated = 0;
        _reputation = 0;
    }
}