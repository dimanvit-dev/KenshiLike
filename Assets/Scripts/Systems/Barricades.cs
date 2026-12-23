using UnityEngine;

/// <summary>
/// T-150: Баррикады и укрепление убежища (Project Zomboid). Двери и окна можно
/// баррикадировать досками, ставить шипы и сигнальные растяжки; укреплённое убежище
/// лучше защищено от налётов. Упрощённо:
/// — Barricades.Fortify(type): баррикада/шипы/растяжка установлена (тратит дерево/металл);
/// — защита: +20% за каждый тип укрепления;
/// — счётчики: Fortified, byType.
/// </summary>
public static class Barricades
{
    public enum FortifyType { Barricade, Spikes, Tripwire }

    private static int _barricades;
    private static int _spikes;
    private static int _tripwires;

    /// <summary>Баррикад.</summary>
    public static int BarricadesCount => _barricades;
    /// <summary>Шипов.</summary>
    public static int Spikes => _spikes;
    /// <summary>Растяжек.</summary>
    public static int Tripwires => _tripwires;

    /// <summary>Общая защита (0-100%).</summary>
    public static float DefensePercent => Mathf.Min(100f, (_barricades + _spikes + _tripwires) * 20f);

    /// <summary>T-150: укрепить убежище. Возвращает true, если успешно.</summary>
    public static bool Fortify(FortifyType type)
    {
        // Требуется ресурс: баррикада — дерево ×2; шипы — металл ×1; растяжка — верёвка ×1
        switch (type)
        {
            case FortifyType.Barricade:
                if (Inventory.Get("дерево") < 2) { ControlsHint.Notice("🪵 Баррикада: нужно 2 дерева"); return false; }
                Inventory.Remove("дерево", 2);
                _barricades++;
                ControlsHint.Notice($"🪵 Баррикада установлена (всего {_barricades}): защита {_barricades * 20f:0}%");
                break;
            case FortifyType.Spikes:
                if (Inventory.Get("металл") < 1) { ControlsHint.Notice("⚙️ Шипы: нужен металл"); return false; }
                Inventory.Remove("металл", 1);
                _spikes++;
                ControlsHint.Notice($"⚙️ Шипы установлены (всего {_spikes})");
                break;
            case FortifyType.Tripwire:
                if (Inventory.Get("верёвка") < 1) { ControlsHint.Notice("🪢 Растяжка: нужна верёвка"); return false; }
                Inventory.Remove("верёвка", 1);
                _tripwires++;
                ControlsHint.Notice($"🪢 Растяжка установлена (всего {_tripwires})");
                break;
        }

        Debug.Log($"[Barricades] укрепление: {type}, защита {DefensePercent:0}%");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _barricades = 0;
        _spikes = 0;
        _tripwires = 0;
    }
}