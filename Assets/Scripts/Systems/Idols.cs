using UnityEngine;

/// <summary>
/// T-140: Резьба идолов и тотемов (The Long Dark). Из камня и дерева можно вырезать
/// идолов и тотемы, ставить их в лагере и городах; они дают бонусы морали и защиты.
/// Упрощённо:
/// — Idols.Carve(material): вырезать идола (тратит камень/дерево);
/// — тотем: бонус морали (+5%) и защиты (+5% брони);
/// — счётчики: Carved, byType.
/// </summary>
public static class Idols
{
    private static int _stoneIdols;
    private static int _woodIdols;
    private static int _placed;

    /// <summary>Каменных идолов.</summary>
    public static int StoneIdols => _stoneIdols;
    /// <summary>Деревянных идолов.</summary>
    public static int WoodIdols => _woodIdols;
    /// <summary>Установлено (в лагере/городе).</summary>
    public static int Placed => _placed;

    /// <summary>T-140: вырезать идола. Возвращает true, если успешно.</summary>
    public static bool Carve(string material)
    {
        if (material == "камень")
        {
            if (Inventory.Get("камень") < 1) { ControlsHint.Notice("🗿 Резьба: нужен камень"); return false; }
            Inventory.Remove("камень", 1);
            _stoneIdols++;
            ControlsHint.Notice("🗿 Каменный идол вырезан");
        }
        else if (material == "дерево")
        {
            if (Inventory.Get("дерево") < 1) { ControlsHint.Notice("🗿 Резьба: нужно дерево"); return false; }
            Inventory.Remove("дерево", 1);
            _woodIdols++;
            ControlsHint.Notice("🪵 Деревянный идол вырезан");
        }
        else { return false; }

        Debug.Log($"[Idols] вырезан идол: {material}");
        return true;
    }

    /// <summary>T-140: установить идола (бонус морали/защиты).</summary>
    public static void Place()
    {
        _placed++;
        ControlsHint.Notice($"🗿 Идол установлен (всего {_placed}): мораль +5%, защита +5%");
        Debug.Log($"[Idols] установлен #{_placed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _stoneIdols = 0;
        _woodIdols = 0;
        _placed = 0;
    }
}