using UnityEngine;

/// <summary>
/// T-131: Приручение питомцев (The Long Dark). Можно приручить волчонка или пса:
/// питомец следует за героем, помогает в бою и ищет добычу, требует еды.
/// Упрощённо:
/// — Pets.Tame(type): приручить питомца (волчонок/пёс);
/// — питомец: следует за героем, помогает в бою (+урон), ищет добычу (мясо/шкура);
/// — требует еды (тратит сытость героя);
/// — счётчики: Tamed, byType.
/// </summary>
public static class Pets
{
    public enum PetType { WolfCub, Dog }

    private static int _wolfCubs;
    private static int _dogs;
    private static int _battlesFought;
    private static int _lootFound;

    /// <summary>Волчат приручено.</summary>
    public static int WolfCubs => _wolfCubs;
    /// <summary>Псов приручено.</summary>
    public static int Dogs => _dogs;
    /// <summary>Боев участвовали питомцы.</summary>
    public static int BattlesFought => _battlesFought;
    /// <summary>Добычи нашли.</summary>
    public static int LootFound => _lootFound;

    /// <summary>T-131: приручить питомца. Возвращает true, если успешно.</summary>
    public static bool Tame(PetType type)
    {
        // Требуется еда (сытость > 30) — питомец голоден
        if (Hunger.Value <= 30f) { ControlsHint.Notice("🍖 Приручение: нужна еда (сытость > 30)"); return false; }

        switch (type)
        {
            case PetType.WolfCub: _wolfCubs++; ControlsHint.Notice("🐺 Волчонок приручён!"); break;
            case PetType.Dog: _dogs++; ControlsHint.Notice("🐕 Пёс приручён!"); break;
        }

        Debug.Log($"[Pets] питомец приручён: {type}");
        return true;
    }

    /// <summary>T-131: питомец сражался в бою.</summary>
    public static void NoteBattle()
    {
        _battlesFought++;
        Debug.Log($"[Pets] питомец сражался #{_battlesFought}");
    }

    /// <summary>T-131: питомец нашёл добычу.</summary>
    public static void NoteLoot(string item)
    {
        _lootFound++;
        Inventory.Add(item, 1, false);
        Debug.Log($"[Pets] питомец нашёл: {item} (всего {_lootFound})");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _wolfCubs = 0;
        _dogs = 0;
        _battlesFought = 0;
        _lootFound = 0;
    }
}