using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-035: Смена владельцев POI (Dwarf Fortress). Фракции могут захватывать лагеря и руины,
/// менять там население, товары и отношение к герою. Упрощённо: раз в 5–10 минут случайный
/// лагерь фракции A захватывается фракцией B (смена владельца: население меняется на бойцов B,
/// репутация с A падает, с B растёт). Захват — визуальное событие: уведомление +WorldEventFeed +
/// StoryTeller; население лагеря не переспавнивается (бандиты A остаются, но их репутация с
/// героем падает, а с B растёт — « предали старую фракцию»).
/// </summary>
public static class PoiCapture
{
    private static float _nextCaptureTime;
    private const float MinInterval = 300f, MaxInterval = 600f; // 5–10 минут

    /// <summary>Число захватов (для тестов).</summary>
    public static int CaptureCount { get; private set; }

    /// <summary>Вызывается каждый кадр из PoiCaptureDriver.</summary>
    public static void Tick()
    {
        if (_nextCaptureTime < 0f) _nextCaptureTime = Time.time + Random.Range(MinInterval, MaxInterval);

        if (Time.time >= _nextCaptureTime && BanditCamp.Camps.Count >= 2)
        {
            TryCaptureRandomCamp();
            _nextCaptureTime = Time.time + Random.Range(MinInterval, MaxInterval);
        }
    }

    private static void TryCaptureRandomCamp()
    {
        if (BanditCamp.Camps.Count < 2) return;

        // Случайный лагерь
        int idx = Random.Range(0, BanditCamp.Camps.Count);
        var camp = BanditCamp.Camps[idx];
        Faction oldFaction = camp.faction;

        // Случайная враждебная фракция (не Нейтралы, не та же)
        List<Faction> candidates = new List<Faction>();
        foreach (Faction f in System.Enum.GetValues(typeof(Faction)))
            if (f != Faction.Neutral && f != oldFaction) candidates.Add(f);
        if (candidates.Count == 0) return;

        Faction newFaction = candidates[Random.Range(0, candidates.Count)];

        // Смена владельца: репутация со старой фракции −5, с новой +3 («предали старую»)
        Reputation.Add(oldFaction, -5);
        Reputation.Add(newFaction, 3);

        // Визуально: лагерь остаётся, но население (бандиты oldFaction) теперь враждебно к герою?
        // Упрощённо: уведомление + события. Население не переспавнивается (бандиты остаются,
        // но их отношение к герою меняется через репутацию).
        string oldName = Factions.Russian(oldFaction);
        string newName = Factions.Russian(newFaction);

        ControlsHint.Notice($"🏰 Захват лагеря: {oldName} → {newName}");
        WorldEventFeed.Report($"Лагерь захвачен: {oldName} → {newName}", 1, camp.center);
        StoryTeller.ReportNews($"Фракция «{newName}» захватила лагерь «{oldName}»");
        FactionJournal.Log($"{oldName} потерял лагерь; {newName} захватил");

        CaptureCount++;
        Debug.Log($"[PoiCapture] захват #{CaptureCount}: {oldName} → {newName}, репутация {oldFaction}={Reputation.Get(oldFaction)}, {newFaction}={Reputation.Get(newFaction)}");
    }

    /// <summary>T-035: форсировать захват (для теста -poicapuretest).</summary>
    public static void ForceCapture() => TryCaptureRandomCamp();

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _nextCaptureTime = -1f;
        CaptureCount = 0;
    }
}

/// <summary>Драйвер захватов POI.</summary>
public class PoiCaptureDriver : MonoBehaviour
{
    private void Update() => PoiCapture.Tick();
}