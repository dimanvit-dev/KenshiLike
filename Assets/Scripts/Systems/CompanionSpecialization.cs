using UnityEngine;

/// <summary>
/// T-211: Ветераны-специализации спутников (Mount & Blade). С ростом уровня спутники
/// выбирают специализацию — мечник, щитоносец, лучник — и получают пассивные приёмы
/// и бонусы к снаряжению. Упрощённо:
/// — CompanionSpecialization.Choose(spec): выбрать специализацию;
/// — счётчики: Choose, byType.
/// </summary>
public static class CompanionSpecialization
{
    public enum SpecType { Swordsman, Shieldbearer, Archer }

    private static int _swordsmen;
    private static int _shieldbearers;
    private static int _archers;

    /// <summary>Мечников выбрано.</summary>
    public static int Swordsmen => _swordsmen;
    /// <summary>Щитоносцев выбрано.</summary>
    public static int Shieldbearers => _shieldbearers;
    /// <summary>Лучников выбрано.</summary>
    public static int Archers => _archers;

    /// <summary>T-211: выбрать специализацию спутника.</summary>
    public static void Choose(SpecType spec)
    {
        switch (spec)
        {
            case SpecType.Swordsman: _swordsmen++; ControlsHint.Notice("⚔️ Специализация: мечник"); break;
            case SpecType.Shieldbearer: _shieldbearers++; ControlsHint.Notice("🛡️ Специализация: щитоносец"); break;
            case SpecType.Archer: _archers++; ControlsHint.Notice("🏹 Специализация: лучник"); break;
        }
        Debug.Log($"[CompanionSpecialization] специализация: {spec}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _swordsmen = 0;
        _shieldbearers = 0;
        _archers = 0;
    }
}