using UnityEngine;

/// <summary>
/// T-231: Музей трофеев (Kenshi/Bannerlord). Редкие находки, оружие и трофеи
/// выставляются в лагере или городе: коллекция привлекает посетителей, торговцев
/// и повышает репутацию. Упрощённо:
/// — TrophyMuseum.Exhibit(): выставить экспонат;
/// — счётчики: Exhibits, Visitors.
/// </summary>
public static class TrophyMuseum
{
    private static int _exhibits;
    private static int _visitors;

    /// <summary>Экспонатов выставлено.</summary>
    public static int Exhibits => _exhibits;
    /// <summary>Посетителей принято.</summary>
    public static int Visitors => _visitors;

    /// <summary>T-231: выставить экспонат.</summary>
    public static void Exhibit()
    {
        _exhibits++;
        ControlsHint.Notice("🏛️ Экспонат выставлен в музее");
        Debug.Log($"[TrophyMuseum] экспонат #{_exhibits}");
    }

    /// <summary>T-231: посетитель музея.</summary>
    public static void NoteVisitor()
    {
        _visitors++;
        Debug.Log($"[TrophyMuseum] посетитель #{_visitors}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _exhibits = 0;
        _visitors = 0;
    }
}