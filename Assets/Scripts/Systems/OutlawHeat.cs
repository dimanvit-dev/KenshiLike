using UnityEngine;

/// <summary>
/// T-358 (HB18): розыск и беззаконие — преступления в красной зоне не повышают розыск городов,
/// в серой — повышают; уровень heat, штраф, реакция охотников.
/// API: CommitCrime(pos, severity), HeatLevel(), PayFine(), HunterResponse(heat).
/// Интегрируется в Bandit/Combat (при убийстве NPC в серой зоне) и Stats (розыск по P).
/// </summary>
public static class OutlawHeat
{
    private static int _heat; // 0..100: уровень розыска
    private static int _crimesCommitted;
    private static int _finesPaid;
    private static int _totalFinesPaid;

    /// <summary>Уровень розыска (0..100).</summary>
    public static int HeatLevel => _heat;
    /// <summary>Сколько преступлений совершено (для самопроверки).</summary>
    public static int CrimesCommitted => _crimesCommitted;
    /// <summary>Сколько штрафов уплачено (для самопроверки).</summary>
    public static int FinesPaid => _finesPaid;
    /// <summary>Всего уплачено штрафов (для самопроверки).</summary>
    public static int TotalFinesPaid => _totalFinesPaid;

    /// <summary>
    /// Совершить преступление: в красной зоне heat не растёт (беззаконие), в серой — растёт на severity (1–10),
    /// в безопасной — растёт на severity ×2 (строже наказание).
    /// </summary>
    public static void CommitCrime(Vector3 pos, int severity = 5, bool silent = false)
    {
        var mode = ZoneRisk.RiskModeAt(pos);
        int heatGain;
        switch (mode)
        {
            case ZoneRisk.RiskMode.Safe: heatGain = severity * 2; break; // безопасная зона — строгие города
            case ZoneRisk.RiskMode.Gray: heatGain = severity; break;      // серая — обычное наказание
            default: heatGain = 0; break;                                  // красная — беззаконие, heat не растёт
        }

        _heat = Mathf.Clamp(_heat + heatGain, 0, 100);
        _crimesCommitted++;
        if (!silent && heatGain > 0)
            ControlsHint.Notice($"Преступление: розыск +{heatGain} (всего {_heat})");
        Debug.Log($"[OutlawHeat] преступление в {ZoneRisk.ModeName(mode)} зоне: heat +{heatGain}, всего {_heat}");

        // Реакция охотников: при high heat спавнятся охотники за головой (упрощённо — лог)
        if (_heat >= 50 && _heat - heatGain < 50)
            Debug.Log("[OutlawHeat] розыск ≥50 — города начинают охоту за героем");
    }

    /// <summary>Уплатить штраф: списывает золото (heat × 2), сбрасывает heat до 0.</summary>
    public static bool PayFine(bool silent = false)
    {
        if (_heat <= 0)
        {
            if (!silent) ControlsHint.Notice("Розыск отсутствует");
            return false;
        }
        int fine = _heat * 2;
        if (Inventory.Get("золото") < fine)
        {
            if (!silent) ControlsHint.Notice($"Не хватает золота для штрафа: нужно {fine}, есть {Inventory.Get("золото")}");
            return false;
        }
        Inventory.Remove("золото", fine);
        _finesPaid++;
        _totalFinesPaid += fine;
        _heat = 0;
        if (!silent) ControlsHint.Notice($"Штраф уплачен: -{fine} золота, розыск сброшен");
        Debug.Log($"[OutlawHeat] штраф уплачен: -{fine} золота, heat сброшен");
        return true;
    }

    /// <summary>Реакция охотников: при heat ≥ 50 — города выдают квест на поимку (упрощённо — лог + уведомление).</summary>
    public static void HunterResponse(bool silent = false)
    {
        if (_heat >= 50 && !silent)
            ControlsHint.Notice("Города в розыске: охотники за головой уже в пути");
    }

    /// <summary>Естественное снижение heat со временем (вызывается периодически): -1 в безопасных зонах, -0.5 в серых.</summary>
    public static void TickDecay(Vector3 playerPos)
    {
        if (_heat <= 0) return;
        var mode = ZoneRisk.RiskModeAt(playerPos);
        float decay = mode == ZoneRisk.RiskMode.Safe ? 1f : 0.5f;
        _heat = Mathf.Clamp(_heat - Mathf.RoundToInt(decay), 0, 100);
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _heat = 0;
        _crimesCommitted = 0;
        _finesPaid = 0;
        _totalFinesPaid = 0;
        Debug.Log("[OutlawHeat] сброшено при новой игре");
    }
}