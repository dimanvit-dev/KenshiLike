using UnityEngine;

/// <summary>
/// T-213: Специализация отряда (Bannerlord). Отряд выбирает путь наёмников, охотников
/// или караванщиков: свои бонусы, типы заказов, цены и отношение фракций.
/// Упрощённо:
/// — SquadSpecialization.Choose(path): выбрать путь отряда;
/// — счётчики: Choose, byPath.
/// </summary>
public static class SquadSpecialization
{
    public enum SquadPath { Mercenaries, Hunters, Caravaneers }

    private static int _mercenaries;
    private static int _hunters;
    private static int _caravaneers;

    /// <summary>Путь наёмников выбран.</summary>
    public static int Mercenaries => _mercenaries;
    /// <summary>Путь охотников выбран.</summary>
    public static int Hunters => _hunters;
    /// <summary>Путь караванщиков выбран.</summary>
    public static int Caravaneers => _caravaneers;

    /// <summary>T-213: выбрать путь отряда.</summary>
    public static void Choose(SquadPath path)
    {
        switch (path)
        {
            case SquadPath.Mercenaries: _mercenaries++; ControlsHint.Notice("⚔️ Отряд: путь наёмников"); break;
            case SquadPath.Hunters: _hunters++; ControlsHint.Notice("🏹 Отряд: путь охотников"); break;
            case SquadPath.Caravaneers: _caravaneers++; ControlsHint.Notice("🐫 Отряд: путь караванщиков"); break;
        }
        Debug.Log($"[SquadSpecialization] путь отряда: {path}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _mercenaries = 0;
        _hunters = 0;
        _caravaneers = 0;
    }
}