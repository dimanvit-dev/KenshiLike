using UnityEngine;

/// <summary>
/// T-218: Комнаты и обстановка (Kenshi). В лагере или доме можно обустроить спальни,
/// столы, лампы и сундуки; комнаты дают отдых, мораль и дополнительное хранение.
/// Упрощённо:
/// — RoomFurnishing.Furnish(): обставить комнату (тратит дерево);
/// — счётчики: Furnished.
/// </summary>
public static class RoomFurnishing
{
    private static int _furnished;
    private static int _woodUsed;

    /// <summary>Комнат обставлено.</summary>
    public static int Furnished => _furnished;
    /// <summary>Дерева использовано.</summary>
    public static int WoodUsed => _woodUsed;

    /// <summary>T-218: обставить комнату. Возвращает true, если обставлено.</summary>
    public static bool Furnish()
    {
        // Требуется дерево ×3
        if (Inventory.Get("дерево") < 3) { ControlsHint.Notice("🛏️ Комната: нужно 3 дерева"); return false; }

        Inventory.Remove("дерево", 3);
        _furnished++;
        _woodUsed += 3;
        ControlsHint.Notice("🛏️ Комната обставлена");
        Debug.Log($"[RoomFurnishing] комната #{_furnished}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _furnished = 0;
        _woodUsed = 0;
    }
}