using UnityEngine;

/// <summary>
/// T-088: Растущая награда за голову (Red Dead Redemption 2). Система репутации и розыска:
/// чем больше преступлений, тем сильнее отряды охотников и выше награда. Упрощённо:
/// — счётчик преступлений героя (NoteCrime): убийство нейтрала, кража, нападение;
/// — награда за голову растёт: Bounty = 10 + 5 × Crimes (макс 500);
/// — размер отряда охотников (B-23 BountyHunters) растёт с преступлениями:
///   SquadSize = 2 + Crimes/10 (макс 6) — читается BountyHunters;
/// — счётчик сбрасывается при новой игре.
/// </summary>
public static class BountyTracker
{
    private static int _crimes;

    /// <summary>Сколько преступлений совершено.</summary>
    public static int Crimes => _crimes;

    /// <summary>Текущая награда за голову: 10 + 5 × Crimes (макс 500).</summary>
    public static int Bounty => Mathf.Min(500, 10 + 5 * _crimes);

    /// <summary>Размер отряда охотников: 2 + Crimes/10 (макс 6). Читается BountyHunters (B-23).</summary>
    public static int SquadSize => Mathf.Min(6, 2 + _crimes / 10);

    /// <summary>T-088: преступление совершено — счётчик +1, награда растёт.</summary>
    public static void NoteCrime()
    {
        _crimes++;
        Debug.Log($"[BountyTracker] преступление #{_crimes}, награда={Bounty}, отряд охотников={SquadSize}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _crimes = 0;
    }
}