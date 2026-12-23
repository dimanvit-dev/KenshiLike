using UnityEngine;

/// <summary>
/// T-270: Яды и отравления (Kenshi/Bannerlord). Яды наносятся на клинки и подмешиваются
/// в еду; действуют постепенно, имеют антидоты и симптомы, а алхимики учат рецептам.
/// Упрощённо:
/// — Poisons.Apply(): нанести яд на клинок;
/// — счётчики: Applied, Antidotes.
/// </summary>
public static class Poisons
{
    private static int _applied;
    private static int _antidotes;

    /// <summary>Ядов наложено.</summary>
    public static int Applied => _applied;
    /// <summary>Антидотов сделано.</summary>
    public static int Antidotes => _antidotes;

    /// <summary>T-270: нанести яд на клинок.</summary>
    public static void Apply()
    {
        _applied++;
        ControlsHint.Notice("☠️ Клинок отравлен");
        Debug.Log($"[Poisons] яд #{_applied}");
    }

    /// <summary>T-270: сделать антидот.</summary>
    public static void MakeAntidote()
    {
        _antidotes++;
        Debug.Log($"[Poisons] антидот #{_antidotes}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _applied = 0;
        _antidotes = 0;
    }
}