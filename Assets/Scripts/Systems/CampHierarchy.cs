using UnityEngine;

/// <summary>
/// T-079: Иерархия лагеря (Shadow of Mordor / War). В лагере есть вожак, капитаны и рядовые;
/// убийство капитана ослабляет лагерь и меняет поведение остальных. Упрощённо:
/// — ранг бандита: «вожак» (IsChieftain), «капитан» (IsBoss, не вожак), «рядовой» (обычный);
/// — убийство капитана → лагерь деморализуется (BanditCamp.DemoralizeCampAt) — поведение остальных
///   меняется (бандиты деморализованного лагеря трусливеют, B-20);
/// — убийство вожака → как раньше (BanditCamp.OnChieftainDead: лагерь слабеет, респавн);
/// — счётчики убийств по рангам — для экрана T-084 (доска слухов о главарях).
/// </summary>
public static class CampHierarchy
{
    private static int _chieftainsKilled;
    private static int _captainsKilled;
    private static int _rankAndFilersKilled;

    /// <summary>Сколько вожаков убито.</summary>
    public static int ChieftainsKilled => _chieftainsKilled;
    /// <summary>Сколько капитанов убито.</summary>
    public static int CaptainsKilled => _captainsKilled;
    /// <summary>Сколько рядовых убито.</summary>
    public static int RankAndFilersKilled => _rankAndFilersKilled;

    /// <summary>T-079: русское название ранга бандита.</summary>
    public static string RankRus(Bandit b)
    {
        if (b == null) return "?";
        if (b.IsChieftain) return "вожак";
        if (b.IsBoss) return "капитан";
        return "рядовой";
    }

    /// <summary>
    /// T-079: бандит убит — учитываем ранг; капитан/вожак ослабляет лагерь (деморализация).
    /// Вызывается при смерти бандита от руки героя.
    /// </summary>
    public static void NoteKilled(Bandit b)
    {
        if (b == null) return;

        if (b.IsChieftain)
        {
            _chieftainsKilled++;
            BanditCamp.OnChieftainDead(b); // вожак → лагерь слабеет, респавн состава (B-20)
            Debug.Log($"[CampHierarchy] убит вожак: лагерь деморализован");
        }
        else if (b.IsBoss)
        {
            _captainsKilled++;
            BanditCamp.DemoralizeCampAt(b.transform.position); // капитан → лагерь деморализуется
            Debug.Log($"[CampHierarchy] убит капитан: лагерь деморализован");
        }
        else
        {
            _rankAndFilersKilled++;
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _chieftainsKilled = 0;
        _captainsKilled = 0;
        _rankAndFilersKilled = 0;
    }
}