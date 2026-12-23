using UnityEngine;

/// <summary>
/// T-258: Спасательные капсулы и обломки (Kenshi/Bannerlord). На землю падают обломки
/// и спасательные капсулы с выжившими и грузом: можно спасти людей, забрать ценности
/// или продать находку. Упрощённо:
/// — EscapedPods.Land(): капсула приземлилась;
/// — счётчики: Landed, Rescued, Looted.
/// </summary>
public static class EscapedPods
{
    private static int _landed;
    private static int _rescued;
    private static int _looted;

    /// <summary>Капсул приземлилось.</summary>
    public static int Landed => _landed;
    /// <summary>Спасено людей.</summary>
    public static int Rescued => _rescued;
    /// <summary>Грабежей.</summary>
    public static int Looted => _looted;

    /// <summary>T-258: капсула приземлилась.</summary>
    public static void Land()
    {
        _landed++;
        ControlsHint.Notice("🛬 Спасательная капсула приземлилась!");
        Debug.Log($"[EscapedPods] капсула #{_landed}");
    }

    /// <summary>T-258: спасение выжившего.</summary>
    public static void NoteRescued()
    {
        _rescued++;
        ControlsHint.Notice("🙏 Выживший спасён");
        Debug.Log($"[EscapedPods] спасение #{_rescued}");
    }

    /// <summary>T-258: грабёж капсулы.</summary>
    public static void NoteLooted()
    {
        _looted++;
        Debug.Log($"[EscapedPods] грабёж #{_looted}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _landed = 0;
        _rescued = 0;
        _looted = 0;
    }
}