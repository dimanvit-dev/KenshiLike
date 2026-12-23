using UnityEngine;

/// <summary>
/// T-178: Страх и уважение среди бандитов (Shadow of Mordor / War). Поступки героя формируют
/// его репутацию среди врагов: одни бандиты сдаются и бегут при встрече, другие собирают
/// отряды и мстят. Упрощённо:
/// — BanditFear.NoteAction(type): действие (страх/уважение);
/// — эффект: бандиты бегут/мстят (счётчик);
/// — счётчики: Feared, Respected.
/// </summary>
public static class BanditFear
{
    public enum FearAction { Strike, Mercy, Threat }

    private static int _feared;
    private static int _respected;
    private static int _fled;
    private static int _avenged;

    /// <summary>Страх навсeён.</summary>
    public static int Feared => _feared;
    /// <summary>Уважения заслужено.</summary>
    public static int Respected => _respected;
    /// <summary>Сбегало бандитов.</summary>
    public static int Fled => _fled;
    /// <summary>Мстило бандитов.</summary>
    public static int Avenged => _avenged;

    /// <summary>T-178: действие среди бандитов. Возвращает true, если действие состоялось.</summary>
    public static bool NoteAction(FearAction action)
    {
        switch (action)
        {
            case FearAction.Strike:
                _feared++;
                // Шанс 50%: бандиты бегут
                if (Random.value < 0.5f)
                {
                    _fled++;
                    Debug.Log($"[BanditFear] бандиты сбежали #{_fled}");
                }
                break;
            case FearAction.Mercy:
                _respected++;
                break;
            case FearAction.Threat:
                _feared++;
                // Шанс 30%: бандиты мстят
                if (Random.value < 0.3f)
                {
                    _avenged++;
                    Debug.Log($"[BanditFear] бандиты мстят #{_avenged}");
                }
                break;
        }

        Debug.Log($"[BanditFear] действие: {action}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _feared = 0;
        _respected = 0;
        _fled = 0;
        _avenged = 0;
    }
}