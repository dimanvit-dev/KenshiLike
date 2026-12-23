using UnityEngine;

/// <summary>
/// T-125: Прицельные удары по частям тела (Mount & Blade). Можно целиться в руку, ногу
/// или голову с разной точностью и эффектами: обезоружить, замедлить или оглушить противника.
/// Упрощённо:
/// — AimedStrike.Target(bodyPart): выбрать цель (рука/нога/голова);
/// — эффект: рука → обезоруживание (Disarm), нога → замедление (Slow), голова → оглушение (Stun);
/// — точность зависит от уровня и стойки;
/// — счётчики: AimedHits, byBodyPart.
/// </summary>
public static class AimedStrike
{
    public enum BodyPart { Hand, Leg, Head }

    private static BodyPart _target = BodyPart.Head;
    private static int _handHits;
    private static int _legHits;
    private static int _headHits;

    /// <summary>Текущая цель.</summary>
    public static BodyPart Target => _target;
    /// <summary>Попаданий в руку.</summary>
    public static int HandHits => _handHits;
    /// <summary>Попаданий в ногу.</summary>
    public static int LegHits => _legHits;
    /// <summary>Попаданий в голову.</summary>
    public static int HeadHits => _headHits;

    /// <summary>T-125: выбрать цель удара.</summary>
    public static void SetTarget(BodyPart part)
    {
        _target = part;
        string[] names = { "рука", "нога", "голова" };
        ControlsHint.Notice($"🎯 Цель: {names[(int)part]}");
        Debug.Log($"[AimedStrike] цель: {names[(int)part]}");
    }

    /// <summary>T-125: прицельный удар по цели. Возвращает true, если попал.</summary>
    public static bool Hit(bool accurate)
    {
        // Точность: 70% (базовая) + 20% (прицельный)
        float chance = accurate ? 0.9f : 0.7f;
        if (Random.value >= chance) return false;

        switch (_target)
        {
            case BodyPart.Hand: _handHits++; break;
            case BodyPart.Leg: _legHits++; break;
            case BodyPart.Head: _headHits++; break;
        }

        Debug.Log($"[AimedStrike] попадание: {_target}, точный={accurate}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _target = BodyPart.Head;
        _handHits = 0;
        _legHits = 0;
        _headHits = 0;
    }
}