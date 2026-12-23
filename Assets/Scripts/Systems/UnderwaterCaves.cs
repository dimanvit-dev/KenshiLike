using UnityEngine;

/// <summary>
/// T-250: Подводные пещеры и ныряние (Kenshi/Bannerlord). С запасом дыхания можно нырять
/// в затопленные пещеры и озёра за жемчугом, рудой и сундуками; на дне поджидают ловушки
/// и твари. Упрощённо:
/// — UnderwaterCaves.Dive(): нырнуть (шанс успеха 70%);
/// — счётчики: Dived, Treasures.
/// </summary>
public static class UnderwaterCaves
{
    private static int _dived;
    private static int _treasures;

    /// <summary>Ныров сделано.</summary>
    public static int Dived => _dived;
    /// <summary>Сокровищ найдено.</summary>
    public static int Treasures => _treasures;

    /// <summary>T-250: нырнуть. Возвращает true, если нырнул успешно (70%).</summary>
    public static bool Dive()
    {
        _dived++;
        if (Random.value < 0.7f)
        {
            _treasures++;
            ControlsHint.Notice("🌊 Сокровище найдено на дне!");
            Debug.Log($"[UnderwaterCaves] сокровище #{_treasures}");
            return true;
        }

        ControlsHint.Notice("🌊 Нырнул, но ничего не нашёл");
        Debug.Log("[UnderwaterCaves] нырнул пусто");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _dived = 0;
        _treasures = 0;
    }
}