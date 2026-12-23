using UnityEngine;

/// <summary>
/// T-187: Вооружённые ограбления и шантаж (Red Dead Redemption 2). Можно запугать торговца
/// или богатого горожанина ради золота и припасов; успех поднимает награду за голову, а
/// свидетели доносят страже. Упрощённо:
/// — Robberies.Rob(target): ограбление (шанс 50%: успех/провал);
/// — счётчики: Robbed, Wanted.
/// </summary>
public static class Robberies
{
    private static int _robbed;
    private static int _wanted;
    private static int _goldStolen;

    /// <summary>Ограблений совершено.</summary>
    public static int Robbed => _robbed;
    /// <summary>Розыска объявлено.</summary>
    public static int Wanted => _wanted;
    /// <summary>Золота украдено.</summary>
    public static int GoldStolen => _goldStolen;

    /// <summary>T-187: ограбить цель. Возвращает true, если успешно (50%).</summary>
    public static bool Rob(string target)
    {
        if (Random.value < 0.5f)
        {
            _robbed++;
            int gold = Random.Range(20, 80);
            Inventory.Add("золото", gold, false);
            _goldStolen += gold;
            ControlsHint.Notice($"💰 Ограбление успешно: +{gold} золота");
            Debug.Log($"[Robberies] ограбление #{_robbed}: {target}, +{gold}");

            // Розыск: 30%
            if (Random.value < 0.3f)
            {
                _wanted++;
                ControlsHint.Notice("⚠️ Розыск объявлен!");
                Debug.Log($"[Robberies] розыск #{_wanted}");
            }
            return true;
        }

        _wanted++;
        ControlsHint.Notice("⚠️ Ограбление провалено: розыск!");
        Debug.Log($"[Robberies] провал: {target}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _robbed = 0;
        _wanted = 0;
        _goldStolen = 0;
    }
}