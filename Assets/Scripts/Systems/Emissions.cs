using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-039: Периодические выбросы и укрытия (S.T.A.L.K.E.R.). Катаклизм накрывает регион;
/// нужно успеть в укрытие (лагерь, город, пещера), после него меняются аномалии и лут.
/// Упрощённо: выброс раз в 10–15 минут; если герой не в укрытии (≤5 м от лагеря/города),
/// получает урон 20 HP; после выброса аномальные зоны (AnomalyZones) перемещаются.
/// </summary>
public static class Emissions
{
    private static float _nextEmissionTime;
    private const float MinInterval = 600f, MaxInterval = 900f; // 10–15 минут
    private static int _emissionCount;

    /// <summary>Число выбросов (для тестов).</summary>
    public static int EmissionCount => _emissionCount;

    /// <summary>Вызывается каждый кадр из EmissionsDriver.</summary>
    public static void Tick()
    {
        if (_nextEmissionTime < 0f) _nextEmissionTime = Time.time + Random.Range(MinInterval, MaxInterval);

        if (Time.time >= _nextEmissionTime)
        {
            TriggerEmission();
            _nextEmissionTime = Time.time + Random.Range(MinInterval, MaxInterval);
        }
    }

    private static void TriggerEmission()
    {
        _emissionCount++;

        // Урон, если герой не в укрытии
        var player = GameObject.Find("Player");
        if (player != null)
        {
            bool inShelter = IsHeroInShelter(player.transform.position);
            if (!inShelter)
            {
                var combat = player.GetComponent<SwordCombat>();
                if (combat != null)
                {
                    combat.TakeDamage(20f);
                    ControlsHint.Notice("⚡ Выброс! −20 HP (нет укрытия)");
                    WorldEventFeed.Report("Выброс: урон без укрытия", 2, player.transform.position);
                    Debug.Log($"[Emissions] выброс #{_emissionCount}: урон 20 HP (герой не в укрытии)");
                }
            }
            else
            {
                ControlsHint.Notice("⚡ Выброс (вы в укрытии — безопасно)");
                Debug.Log($"[Emissions] выброс #{_emissionCount}: герой в укрытии");
            }
        }

        // После выброса: переместить аномальные зоны (AnomalyZones)
        AnomalyZones.ShuffleZones();
        StoryTeller.ReportNews($"Произошёл выброс #{_emissionCount}: аномалии переместились");
    }

    private static bool IsHeroInShelter(Vector3 heroPos)
    {
        // Проверка: лагерь (BanditCamp.Camps) или город (CityManager?)
        foreach (var camp in BanditCamp.Camps)
        {
            float dist = Vector3.Distance(heroPos, camp.center);
            if (dist <= 5f) return true;
        }

        // TODO: проверка города (CityManager?)
        return false;
    }

    /// <summary>T-039: форсировать выброс (для теста -emissiontest).</summary>
    public static void ForceEmission() => TriggerEmission();

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _nextEmissionTime = -1f;
        _emissionCount = 0;
    }
}

/// <summary>Драйвер выбросов.</summary>
public class EmissionsDriver : MonoBehaviour
{
    private void Update() => Emissions.Tick();
}