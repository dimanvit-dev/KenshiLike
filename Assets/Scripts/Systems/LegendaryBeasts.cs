using UnityEngine;

/// <summary>
/// T-188: Легендарные звери и логова (Red Dead Redemption 2). В глуши обитают матёрые
/// волки и редкие звери с собственными логовами; охота на них опасна, но даёт уникальные
/// шкуры и трофеи. Упрощённо:
/// — LegendaryBeasts.Hunt(): охота на легендарного зверя (шанс 40%: успех/провал);
/// — счётчики: Hunted, byType.
/// </summary>
public static class LegendaryBeasts
{
    public enum BeastType { AlphaWolf, RareDeer, MysticBear }

    private static int _alphaWolves;
    private static int _rareDeer;
    private static int _mysticBears;
    private static int _failures;

    /// <summary>Альфа-волков убито.</summary>
    public static int AlphaWolves => _alphaWolves;
    /// <summary>Редких оленей убито.</summary>
    public static int RareDeer => _rareDeer;
    /// <summary>Мистических медведей убито.</summary>
    public static int MysticBears => _mysticBears;
    /// <summary>Провалов охоты.</summary>
    public static int Failures => _failures;

    /// <summary>T-188: охота на легендарного зверя. Возвращает true, если зверь убит (40%).</summary>
    public static bool Hunt(BeastType type)
    {
        if (Random.value < 0.4f)
        {
            switch (type)
            {
                case BeastType.AlphaWolf: _alphaWolves++; ControlsHint.Notice("🐺 Альфа-волк убит!"); break;
                case BeastType.RareDeer: _rareDeer++; ControlsHint.Notice("🦌 Редкий олень убит!"); break;
                case BeastType.MysticBear: _mysticBears++; ControlsHint.Notice("🐻 Мистический медведь убит!"); break;
            }
            Debug.Log($"[LegendaryBeasts] охота: {type}");
            return true;
        }

        _failures++;
        ControlsHint.Notice("💀 Охота провалена: зверь ушёл");
        Debug.Log($"[LegendaryBeasts] провал: {type}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _alphaWolves = 0;
        _rareDeer = 0;
        _mysticBears = 0;
        _failures = 0;
    }
}