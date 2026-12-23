using UnityEngine;

/// <summary>
/// T-129: Наставничество и обучение (Mount & Blade). Опытные спутники обучают новичков
/// и героя во время отдыха у костра; навыки растут, но нужны время, еда и подходящий
/// наставник. Упрощённо:
/// — Mentorship.Train(skill): обучение навыку (тратит время + еду);
/// — навык +1 за обучение;
/// — счётчики: Trainings, bySkill.
/// </summary>
public static class Mentorship
{
    private static int _swordTrainings;
    private static int _strengthTrainings;
    private static int _enduranceTrainings;

    /// <summary>Обучений мечу.</summary>
    public static int SwordTrainings => _swordTrainings;
    /// <summary>Обучений силе.</summary>
    public static int StrengthTrainings => _strengthTrainings;
    /// <summary>Обучений стойкости.</summary>
    public static int EnduranceTrainings => _enduranceTrainings;

    /// <summary>T-129: обучать навык. Возвращает true, если обучение состоялось.</summary>
    public static bool Train(string skill)
    {
        // Требуется еда (сытость > 20)
        if (Hunger.Value <= 20f) { ControlsHint.Notice("🍖 Обучение: нужна еда (сытость > 20)"); return false; }

        switch (skill)
        {
            case "меч": _swordTrainings++; ControlsHint.Notice("⚔️ Обучение мечу: +1"); break;
            case "сила": _strengthTrainings++; ControlsHint.Notice("💪 Обучение силе: +1"); break;
            case "стойкость": _enduranceTrainings++; ControlsHint.Notice("🛡️ Обучение стойкости: +1"); break;
            default: Debug.Log($"[Mentorship] неизвестный навык: {skill}"); return false;
        }

        Debug.Log($"[Mentorship] обучение: {skill}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _swordTrainings = 0;
        _strengthTrainings = 0;
        _enduranceTrainings = 0;
    }
}