using UnityEngine;

/// <summary>
/// T-136: Суды и наказания городов (Mount & Blade). Преступления в городе ведут к суду:
/// штраф, тюрьма, изгнание или поединок; можно оправдаться или взяткой. Упрощённо:
/// — Trials.Judge(crimeType): суд (преступление → наказание);
/// — наказания: штраф (золото), тюрьма (время), изгнание (репутация −), поединок (бой);
/// — счётчики: Trials, byType.
/// </summary>
public static class Trials
{
    public enum CrimeType { Theft, Assault, Murder, Trespass }
    public enum PunishmentType { Fine, Jail, Exile, Duel }

    private static int _theftTrials;
    private static int _assaultTrials;
    private static int _murderTrials;
    private static int _trespassTrials;
    private static int _fines;
    private static int _jails;
    private static int _exiles;
    private static int _duels;

    /// <summary>Судов за кражу.</summary>
    public static int TheftTrials => _theftTrials;
    /// <summary>Судов за нападение.</summary>
    public static int AssaultTrials => _assaultTrials;
    /// <summary>Судов за убийство.</summary>
    public static int MurderTrials => _murderTrials;
    /// <summary>Судов за незаконное проникновение.</summary>
    public static int TrespassTrials => _trespassTrials;
    /// <summary>Штрафов.</summary>
    public static int Fines => _fines;
    /// <summary>Тюрьм.</summary>
    public static int Jails => _jails;
    /// <summary>Изгнаний.</summary>
    public static int Exiles => _exiles;
    /// <summary>Поединков.</summary>
    public static int Duels => _duels;

    /// <summary>T-136: суд за преступление. Возвращает true, если наказание назначено.</summary>
    public static bool Judge(CrimeType crime, PunishmentType punishment)
    {
        switch (crime)
        {
            case CrimeType.Theft: _theftTrials++; break;
            case CrimeType.Assault: _assaultTrials++; break;
            case CrimeType.Murder: _murderTrials++; break;
            case CrimeType.Trespass: _trespassTrials++; break;
        }

        switch (punishment)
        {
            case PunishmentType.Fine:
                _fines++;
                int gold = Random.Range(20, 100);
                Inventory.Remove("золото", gold);
                ControlsHint.Notice($"💰 Штраф: −{gold} золота");
                break;
            case PunishmentType.Jail:
                _jails++;
                ControlsHint.Notice("⛓️ Тюрьма: срок");
                break;
            case PunishmentType.Exile:
                _exiles++;
                ControlsHint.Notice("🚫 Изгнание из города");
                break;
            case PunishmentType.Duel:
                _duels++;
                ControlsHint.Notice("⚔️ Поединок");
                break;
        }

        Debug.Log($"[Trials] суд: {crime} → {punishment}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _theftTrials = 0;
        _assaultTrials = 0;
        _murderTrials = 0;
        _trespassTrials = 0;
        _fines = 0;
        _jails = 0;
        _exiles = 0;
        _duels = 0;
    }
}