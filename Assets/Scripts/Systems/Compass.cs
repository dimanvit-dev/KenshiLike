using UnityEngine;

/// <summary>
/// T-157: Компас и ориентирование (The Long Dark). Компас показывает стороны света
/// и метки; на маршруте можно сверяться с солнцем, звёздами и природными ориентирами.
/// Упрощённо:
/// — Compass.Bearing(from, to): азимут (градусы) и направление;
/// — природные ориентиры: солнце (день/ночь), звёзды, реки;
/// — счётчики: Bearings, NaturalReferences.
/// </summary>
public static class Compass
{
    private static int _bearings;
    private static int _naturalReferences;

    /// <summary>Азимутов снято.</summary>
    public static int Bearings => _bearings;
    /// <summary>Природных ориентиров использовано.</summary>
    public static int NaturalReferences => _naturalReferences;

    /// <summary>T-157: азимут от A к B. Возвращает (градусы, название).</summary>
    public static (float degrees, string name) Bearing(Vector3 from, Vector3 to)
    {
        Vector2 dir = new Vector2(to.x - from.x, to.z - from.z);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        angle = (angle + 360f) % 360f;

        string[] dirs = { "восток", "юго-восток", "юг", "юго-запад", "запад", "северо-запад", "север", "северо-восток" };
        int idx = Mathf.FloorToInt(angle / 45f) % 8;

        _bearings++;
        Debug.Log($"[Compass] азимут: {angle:0}°, {dirs[idx]}");
        return (angle, dirs[idx]);
    }

    /// <summary>T-157: природный ориентир (солнце/звёзды/река).</summary>
    public static void NoteNaturalReference(string reference)
    {
        _naturalReferences++;
        Debug.Log($"[Compass] природный ориентир #{_naturalReferences}: {reference}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _bearings = 0;
        _naturalReferences = 0;
    }
}