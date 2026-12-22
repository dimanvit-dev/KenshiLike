using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-069: Распорядок дня NPC (Gothic / Elex). Горожане, торговцы и стражники ходят по расписанию:
/// рынок, дом, смена, костёр, сон. Упрощённо:
/// — у каждого NPC (Bandit с ролью горожанина/торговца/стражника) есть распорядок:
///   • 6–12: рынок (торговец/горожанин) или смена (стражник);
///   • 12–13: обед (костёр рядом с рынком/домом);
///   • 13–18: дом (горожанин) или смена (стражник);
///   • 18–22: костёр (вечер) или дом;
///   • 22–6: сон (дом).
/// — NPC движется к целевой точке в зависимости от времени суток (DayNightCycle.TimeOfDay);
/// — вне расписания (ночь) NPC спят (не двигаются).
/// </summary>
public static class NpcSchedule
{
    /// <summary>Целевая точка NPC в зависимости от времени суток и роли.</summary>
    public static Vector3 GetTargetPos(Bandit npc, Vector3 homePos, Vector3 marketPos, float timeOfDay)
    {
        // Упрощённо: все NPC (горожане/торговцы/стражники) ходят по одному расписанию
        // 6–12: рынок; 12–13: костёр; 13–18: дом; 18–22: костёр; 22–6: сон (дом)
        if (timeOfDay >= 6f && timeOfDay < 12f)
            return marketPos; // рынок
        else if (timeOfDay >= 12f && timeOfDay < 13f)
            return marketPos + Vector3.right * 5f; // костёр рядом с рынком
        else if (timeOfDay >= 13f && timeOfDay < 18f)
            return homePos; // дом
        else if (timeOfDay >= 18f && timeOfDay < 22f)
            return homePos + Vector3.right * 3f; // костёр рядом с домом
        else
            return homePos; // сон (ночь)
    }

    /// <summary>Движется ли NPC сейчас? (ночь — нет).</summary>
    public static bool IsAwake(float timeOfDay)
    {
        // Ночь (22–6): сон
        return !(timeOfDay >= 22f || timeOfDay < 6f);
    }
}