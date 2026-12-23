using UnityEngine;

/// <summary>
/// T-177: Кодекс врагов и бестиарий (Shadow of Mordor / War). Журнал с описанием бандитов,
/// волков, роботов и главарей: слабости, приёмы, трофеи и замеченные особенности открываются
/// по мере боёв. Упрощённо:
/// — Bestiary.Record(enemyType): запись врага (открывает弱点/трофеи);
/// — счётчики: Recorded, byType.
/// </summary>
public static class Bestiary
{
    public enum EnemyType { Bandit, Wolf, Robot, Chief }

    private static int _bandits;
    private static int _wolves;
    private static int _robots;
    private static int _chiefs;

    /// <summary>Бандитов записано.</summary>
    public static int Bandits => _bandits;
    /// <summary>Волков записано.</summary>
    public static int Wolves => _wolves;
    /// <summary>Роботов записано.</summary>
    public static int Robots => _robots;
    /// <summary>Главарей записано.</summary>
    public static int Chiefs => _chiefs;

    /// <summary>T-177: записать врага. Возвращает true, если записано.</summary>
    public static bool Record(EnemyType enemyType)
    {
        switch (enemyType)
        {
            case EnemyType.Bandit: _bandits++; ControlsHint.Notice("📖 Бандит записан: слабости и трофеи"); break;
            case EnemyType.Wolf: _wolves++; ControlsHint.Notice("📖 Волк записан: приёмы и трофеи"); break;
            case EnemyType.Robot: _robots++; ControlsHint.Notice("📖 Робот записан: слабости и трофеи"); break;
            case EnemyType.Chief: _chiefs++; ControlsHint.Notice("📖 Главарь записан: приёмы и трофеи"); break;
        }

        Debug.Log($"[Bestiary] запись: {enemyType}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _bandits = 0;
        _wolves = 0;
        _robots = 0;
        _chiefs = 0;
    }
}