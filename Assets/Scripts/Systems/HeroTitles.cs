using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-112: Слава и титулы героя (Mount & Blade). За подвиги и репутацию присваиваются
/// звания (наёмник, ветеран, защитник); NPC обращаются по-новому, открываются скидок.
/// Упрощённо:
/// — HeroTitles.AddExp(amount): опыт славы за подвиги;
/// — титулы по порогам: Бродяга (0), Наёмник (100), Ветеран (300), Защитник (700), Легенда (1500);
/// — каждый титул даёт скидку (счётчик DiscountsGiven упрощённо: TitleIndex).
/// </summary>
public static class HeroTitles
{
    private static int _fame;
    private static int _titleIndex;

    private static readonly string[] Titles = { "Бродяга", "Наёмник", "Ветеран", "Защитник", "Легенда" };
    private static readonly int[] Thresholds = { 0, 100, 300, 700, 1500 };

    /// <summary>Очки славы.</summary>
    public static int Fame => _fame;
    /// <summary>Текущий титул.</summary>
    public static string Title => Titles[_titleIndex];
    /// <summary>Индекс титула (0-4).</summary>
    public static int TitleIndex => _titleIndex;

    /// <summary>T-112: добавить славу. Возвращает true, если титул повышен.</summary>
    public static bool AddFame(int amount)
    {
        _fame += amount;

        int newIndex = 0;
        for (int i = 0; i < Thresholds.Length; i++)
            if (_fame >= Thresholds[i]) newIndex = i;

        if (newIndex > _titleIndex)
        {
            _titleIndex = newIndex;
            ControlsHint.Notice($"🏅 Новый титул: {Titles[_titleIndex]}!");
            Debug.Log($"[HeroTitles] титул повышен до «{Titles[_titleIndex]}» (слава {_fame})");
            return true;
        }
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _fame = 0;
        _titleIndex = 0;
    }
}