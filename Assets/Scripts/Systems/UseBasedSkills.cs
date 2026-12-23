using UnityEngine;

/// <summary>
/// T-255: Навыки через использование (Kenshi/Bannerlord). Готовка, крафт, бой и выживание
/// растут от реальных действий; новые уровни открывают пассивные перки и особые рецепты.
/// Упрощённо:
/// — UseBasedSkills.Train(skill): тренировать навык действием;
/// — счётчики: Trained, bySkill.
/// </summary>
public static class UseBasedSkills
{
    public enum SkillType { Cooking, Crafting, Combat, Survival }

    private static int _cookTrained;
    private static int _craftTrained;
    private static int _combatTrained;
    private static int _survivalTrained;

    /// <summary>Готовка натренирована.</summary>
    public static int CookTrained => _cookTrained;
    /// <summary>Крафт натренирован.</summary>
    public static int CraftTrained => _craftTrained;
    /// <summary>Бой натренирован.</summary>
    public static int CombatTrained => _combatTrained;
    /// <summary>Выживание натренировано.</summary>
    public static int SurvivalTrained => _survivalTrained;

    /// <summary>T-255: тренировать навык действием.</summary>
    public static void Train(SkillType skill)
    {
        switch (skill)
        {
            case SkillType.Cooking: _cookTrained++; break;
            case SkillType.Crafting: _craftTrained++; break;
            case SkillType.Combat: _combatTrained++; break;
            case SkillType.Survival: _survivalTrained++; break;
        }
        Debug.Log($"[UseBasedSkills] навык: {skill}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _cookTrained = 0;
        _craftTrained = 0;
        _combatTrained = 0;
        _survivalTrained = 0;
    }
}