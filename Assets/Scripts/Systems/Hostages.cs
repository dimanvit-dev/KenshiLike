using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-113: Заложники и выкуп (Mount & Blade). Раненые главари и офицеры сдаются в плен;
/// их можно держать в лагере, требовать выкуп золотом или обменивать на союзников.
/// Упрощённо:
/// — Hostages.Capture(name): пленник добавлен (главарь/офицер);
/// — Hostages.DemandRansom(): требовать выкуп (шанс 60%: +золото, пленник освобождён);
/// — Hostages.Exchange(): обменять на союзника (репутация +, пленник ушёл);
/// — счётчики: Captured, RansomsPaid, Exchanged.
/// </summary>
public static class Hostages
{
    public class Prisoner
    {
        public string Name;
        public bool Wounded;
    }

    private static readonly List<Prisoner> _prisoners = new List<Prisoner>();
    private static int _captured;
    private static int _ransomsPaid;
    private static int _exchanged;

    /// <summary>Пленников захвачено.</summary>
    public static int Captured => _captured;
    /// <summary>Выкупов получено.</summary>
    public static int RansomsPaid => _ransomsPaid;
    /// <summary>Обменовлено.</summary>
    public static int Exchanged => _exchanged;
    /// <summary>Пленников держится.</summary>
    public static int HeldCount => _prisoners.Count;

    /// <summary>T-113: захватить пленника.</summary>
    public static Prisoner Capture(string name, bool wounded = true)
    {
        _captured++;
        var p = new Prisoner { Name = name, Wounded = wounded };
        _prisoners.Add(p);
        ControlsHint.Notice($"⛓️ Пленник захвачен: {name}");
        Debug.Log($"[Hostages] пленник #{_captured}: {name}");
        return p;
    }

    /// <summary>T-113: требовать выкуп. Возвращает true, если выкуп получен.</summary>
    public static int DemandRansom()
    {
        if (_prisoners.Count == 0) return 0;

        if (Random.value < 0.6f)
        {
            var p = _prisoners[0];
            _prisoners.RemoveAt(0);
            int gold = Random.Range(50, 150);
            Inventory.Add("золото", gold, false);
            _ransomsPaid++;
            ControlsHint.Notice($"💰 Выкуп за {p.Name}: +{gold} золота");
            Debug.Log($"[Hostages] выкуп #{_ransomsPaid}: {p.Name} = {gold}");
            return gold;
        }

        ControlsHint.Notice("❌ Выкуп отказан");
        return 0;
    }

    /// <summary>T-113: обменять пленника на союзника (репутация +).</summary>
    public static bool Exchange()
    {
        if (_prisoners.Count == 0) return false;

        _prisoners.RemoveAt(0);
        _exchanged++;
        ControlsHint.Notice("🤝 Обмен состоялся: пленник отпущен, союзник свободен");
        Debug.Log($"[Hostages] обмен #{_exchanged}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _prisoners.Clear();
        _captured = 0;
        _ransomsPaid = 0;
        _exchanged = 0;
    }
}