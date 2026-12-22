using UnityEngine;

/// <summary>
/// T-123: Наёмные специалисты (Battle Brothers). В отряде можно держать небоевых специалистов:
/// кузнец чинит снаряжение, повар улучшает еду, разведчик предупреждает о засадах.
/// Упрощённо:
/// — Specialists.Hire(type): нанять специалиста (кузнец/повар/разведчик);
/// — каждый тип даёт бонус: кузнец → ремонт (счётчик Repairs), повар → еда (+сытость),
///   разведчик → предупреждение о засадах (счётчик AmbushWarnings);
/// — счётчики: Hired, byType.
/// </summary>
public static class Specialists
{
    public enum SpecType { Blacksmith, Cook, Scout }

    private static int _blacksmiths;
    private static int _cooks;
    private static int _scouts;
    private static int _repairs;
    private static int _ambushWarnings;

    /// <summary>Кузнецов.</summary>
    public static int Blacksmiths => _blacksmiths;
    /// <summary>Поваров.</summary>
    public static int Cooks => _cooks;
    /// <summary>Разведчиков.</summary>
    public static int Scouts => _scouts;
    /// <summary>Ремонтов сделано.</summary>
    public static int Repairs => _repairs;
    /// <summary>Предупреждений о засадах.</summary>
    public static int AmbushWarnings => _ambushWarnings;

    /// <summary>T-123: нанять специалиста. Возвращает true, если успешно.</summary>
    public static bool Hire(SpecType type)
    {
        // Плата: 100 золота
        if (Inventory.Get("золото") < 100) { ControlsHint.Notice("💰 Наём специалиста: нужно 100 золота"); return false; }

        Inventory.Remove("золото", 100);

        switch (type)
        {
            case SpecType.Blacksmith: _blacksmiths++; ControlsHint.Notice("🔨 Кузнец нанят"); break;
            case SpecType.Cook: _cooks++; ControlsHint.Notice("🍳 Повар нанят"); break;
            case SpecType.Scout: _scouts++; ControlsHint.Notice("🔭 Разведчик нанят"); break;
        }
        Debug.Log($"[Specialists] нанят: {type}");
        return true;
    }

    /// <summary>T-123: кузнец починил снаряжение (вызывается из ремонта).</summary>
    public static void NoteRepair()
    {
        if (_blacksmiths == 0) return;
        _repairs++;
        Debug.Log($"[Specialists] ремонт #{_repairs} (кузнецов {_blacksmiths})");
    }

    /// <summary>T-123: разведчик предупредил о засаде.</summary>
    public static void NoteAmbushWarning()
    {
        if (_scouts == 0) return;
        _ambushWarnings++;
        ControlsHint.Notice("🔭 Разведчик предупреждает о засаде!");
        Debug.Log($"[Specialists] предупреждение о засаде #{_ambushWarnings}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _blacksmiths = 0;
        _cooks = 0;
        _scouts = 0;
        _repairs = 0;
        _ambushWarnings = 0;
    }
}