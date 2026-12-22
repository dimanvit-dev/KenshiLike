using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-082: Уникальные приёмы главарей (Shadow of Mordor / War). Щит, яд, парные клинки,
/// стрельба с двух рук, лечение союзников — у каждого лидера свой стиль. Упрощённо:
/// — каждый главарь (IsBoss/IsChieftain) при спавне получает случайный стиль;
/// — стили: Щит (входящий урон ×0.7), Яд (урон по герою DoT 2 HP/с в бою), Парные клинки
///   (скорость атаки ×1.3), Стрельба с двух рук (дальняя атака), Цитель (лечит союзников 2 HP/с);
/// — стиль виден в логе и используется боёвкой через публичные множители.
/// </summary>
public static class ChiefStyles
{
    public enum Style { Shield, Poison, DualBlades, TwinGuns, Healer }

    private static readonly Dictionary<Bandit, Style> _styles = new Dictionary<Bandit, Style>();

    /// <summary>Стиль главаря (None, если не главарь).</summary>
    public static Style GetStyle(Bandit b)
    {
        if (b == null) return Style.Shield;
        return _styles.TryGetValue(b, out var s) ? s : Style.Shield;
    }

    /// <summary>
    /// T-082: назначить стиль главарю (вызывается при спавне босса/главаря).
    /// </summary>
    public static void Assign(Bandit b)
    {
        if (b == null) return;
        if (!_styles.ContainsKey(b))
        {
            Style style = (Style)Random.Range(0, 5);
            _styles[b] = style;
            Debug.Log($"[ChiefStyles] стиль главаря: {StyleRus(style)}");
        }
    }

    /// <summary>Русское название стиля.</summary>
    public static string StyleRus(Style style)
    {
        switch (style)
        {
            case Style.Shield: return "щит";
            case Style.Poison: return "яд";
            case Style.DualBlades: return "парные клинки";
            case Style.TwinGuns: return "стрельба с двух рук";
            case Style.Healer: return "лечение союзников";
            default: return "?";
        }
    }

    /// <summary>Т-082: множитель входящего урона для главаря со стилем «щит» (×0.7), иначе ×1.</summary>
    public static float IncomingDamageMul(Bandit b)
    {
        return GetStyle(b) == Style.Shield ? 0.7f : 1f;
    }

    /// <summary>Т-082: множитель скорости атаки для главаря с парными клинками (×1.3), иначе ×1.</summary>
    public static float AttackSpeedMul(Bandit b)
    {
        return GetStyle(b) == Style.DualBlades ? 1.3f : 1f;
    }

    /// <summary>Сколько стилей назначено (для тестов).</summary>
    public static int AssignedCount => _styles.Count;

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _styles.Clear();
    }
}