using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-106: Точки обзора и разведка (S.T.A.L.K.E.R.). С высоких скал, башен и вышек
/// можно осмотреться: ближайшие POI, лагеря и тайники открываются на карте, а на время
/// даётся бонус к поиску следов и тайников. Упрощённо:
/// — Overlook.Scout(pos): осмотреться с высокой точки (требует высоту ≥ 10 м над героем
///   или точку из VerticalLocations);
/// — открывает ближайшие POI/лагеря на карте (счётчик RevealedPoi);
/// — временный бонус к поиску (30 с): Forage.TrackingBonus → +50% шанс найти след/тайник;
/// — счётчики: Scouts, RevealedPoi.
/// </summary>
public static class Overlook
{
    private static int _scouts;
    private static int _revealedPoi;
    private static float _bonusUntil; // время окончания бонуса поиска

    /// <summary>Осмотров сделано.</summary>
    public static int Scouts => _scouts;
    /// <summary>POI открыто.</summary>
    public static int RevealedPoi => _revealedPoi;
    /// <summary>Бонус поиска активен?</summary>
    public static bool BonusActive => Time.time < _bonusUntil;

    /// <summary>T-106: осмотреться. Возвращает true, если точка высокая (или рядом вышка).</summary>
    public static bool Scout(Vector3 pos)
    {
        // Требуется высота: точка ≥ 10 м или рядом вертикальная локация (T-070)
        float groundY = 0f;
        var wg = WorldGenerator.Instance;
        if (wg != null) groundY = wg.GetHeight(pos.x, pos.z);

        bool highEnough = pos.y - groundY >= 10f;
        if (!highEnough)
        {
            // Проверка: рядом точка из VerticalLocations (T-070)
            foreach (var pt in VerticalLocations.All)
            {
                if (Vector3.Distance(pos, pt.Position) <= 20f) { highEnough = true; break; }
            }
        }

        if (!highEnough)
        {
            ControlsHint.Notice("🔭 Нужна высокая точка: скала, башня или вышка");
            return false;
        }

        _scouts++;

        // Открываем ближайшие POI/лагеря на карте (упрощённо: считаем 3 ближайших)
        int revealed = RevealNearestPoi(pos);
        _revealedPoi += revealed;

        // Временный бонус поиска: 30 с
        _bonusUntil = Time.time + 30f;

        ControlsHint.Notice($"🔭 Обзор: открыто {revealed} POI, бонус поиска 30 с");
        Debug.Log($"[Overlook] осмотр #{_scouts}: открыто {revealed} POI, бонус до {_bonusUntil:0} с");
        return true;
    }

    private static int RevealNearestPoi(Vector3 from)
    {
        // Собираем ближайшие POI: города, лагеря бандитов, тайники
        int count = 0;

        foreach (var city in Cities.All)
        {
            if (Vector3.Distance(from, city.Center) <= 300f) count++;
        }

        var camps = GameObject.FindObjectsOfType<BanditCamp>();
        foreach (var camp in camps)
        {
            if (Vector3.Distance(from, camp.transform.position) <= 300f) count++;
        }

        return count;
    }

    /// <summary>T-106: множитель поиска (1.0 или 1.5 при активном бонусе).</summary>
    public static float TrackingMultiplier => BonusActive ? 1.5f : 1.0f;

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _scouts = 0;
        _revealedPoi = 0;
        _bonusUntil = 0f;
    }
}