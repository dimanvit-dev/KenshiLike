using UnityEngine;

/// <summary>
/// T-205: Допрос пленных (Mount & Blade). Пленный может рассказать о расположении
/// лагеря, патрулях и тайниках, но способен обмануть или сбежать, если его плохо охранять.
/// Упрощённо:
/// — Interrogate.Question(): допрос пленного (шанс правды 60%; обман/побег 40%);
/// — счётчики: Questioned, Truths, Lies.
/// </summary>
public static class Interrogate
{
    private static int _questioned;
    private static int _truths;
    private static int _lies;
    private static int _escapes;

    /// <summary>Допрошено.</summary>
    public static int Questioned => _questioned;
    /// <summary>Правдивых ответов.</summary>
    public static int Truths => _truths;
    /// <summary>Ложных ответов.</summary>
    public static int Lies => _lies;
    /// <summary>Побегов плennых.</summary>
    public static int Escapes => _escapes;

    /// <summary>T-205: допросить пленного. Возвращает true, если ответ правдив (60%).</summary>
    public static bool Question()
    {
        _questioned++;

        if (Random.value < 0.6f)
        {
            _truths++;
            ControlsHint.Notice("🗣️ Пленный говорит правду");
            Debug.Log($"[Interrogate] правда #{_truths}");
            return true;
        }

        // Ложь или побег: 50/50
        if (Random.value < 0.5f)
        {
            _lies++;
            ControlsHint.Notice("🤥 Пленный лжёт");
            Debug.Log($"[Interrogate] ложь #{_lies}");
        }
        else
        {
            _escapes++;
            ControlsHint.Notice("💨 Пленный сбежал");
            Debug.Log($"[Interrogate] побег #{_escapes}");
        }
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _questioned = 0;
        _truths = 0;
        _lies = 0;
        _escapes = 0;
    }
}