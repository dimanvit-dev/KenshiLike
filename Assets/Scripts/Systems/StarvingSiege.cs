using UnityEngine;

/// <summary>
/// T-276: Блокада и измор лагеря (Bannerlord). Лагерь можно взять измором: перекрыть
/// поставки и выходы, тогда гарнизон слабеет, начинает голодать и идёт на вылазку
/// или сдаётся. Упрощённо:
/// — StarvingSiege.Blockade(): блокада лагеря;
/// — счётчики: Blockades, Surrenders.
/// </summary>
public static class StarvingSiege
{
    private static int _blockades;
    private static int _surrenders;

    /// <summary>Блокад проведено.</summary>
    public static int Blockades => _blockades;
    /// <summary>Сдалось лагерей.</summary>
    public static int Surrenders => _surrenders;

    /// <summary>T-276: блокада лагеря. Возвращает true, если лагерь сдался (30%).</summary>
    public static bool Blockade()
    {
        _blockades++;
        Debug.Log($"[StarvingSiege] блокада #{_blockades}");
        if (Random.value < 0.3f)
        {
            _surrenders++;
            ControlsHint.Notice("🏳️ Лагерь сдался измором!");
            Debug.Log($"[StarvingSiege] сдача #{_surrenders}");
            return true;
        }
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _blockades = 0;
        _surrenders = 0;
    }
}