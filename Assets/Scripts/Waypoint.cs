using UnityEngine;

/// <summary>
/// Метка на большой карте (N): игрок кликает по карте — герой получает цель для похода.
/// Метка видна в HUD («до метки 213 м, СВ»), на мини-карте и на большой карте;
/// автопилот (Y) идёт к метке, когда рядом нет врагов. ПКМ или повторный клик снимают.
/// </summary>
public static class Waypoint
{
    public static bool Has { get; private set; }
    public static Vector3 Position { get; private set; }

    /// <summary>Расстояние от героя до метки (0, если метки нет).</summary>
    public static float Distance
    {
        get
        {
            var p = PlayerTransform();
            if (!Has || p == null) return 0f;
            Vector3 d = Position - p.position;
            d.y = 0f;
            return d.magnitude;
        }
    }

    public static void Set(Vector3 worldPoint)
    {
        Position = new Vector3(worldPoint.x, 0f, worldPoint.z);
        Has = true;
        ControlsHint.Notice($"Метка на карте: {Distance:0} м {Compass()}");
    }

    public static void Clear()
    {
        if (!Has) return;
        Has = false;
        ControlsHint.Notice("Метка снята");
    }

    /// <summary>Герой дошёл: метка снимается сама.</summary>
    public static void ClearIfReached(float radius = 3f)
    {
        if (Has && Distance <= radius) Clear();
    }

    /// <summary>Сторона света на метку — для HUD.</summary>
    public static string Compass()
    {
        var p = PlayerTransform();
        if (!Has || p == null) return "";
        Vector3 d = Position - p.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.0001f) return "";

        float angle = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;   // 0 = север (+Z)
        if (angle < 0f) angle += 360f;

        if (angle < 22.5f || angle >= 337.5f) return "С";
        if (angle < 67.5f) return "СВ";
        if (angle < 112.5f) return "В";
        if (angle < 157.5f) return "ЮВ";
        if (angle < 202.5f) return "Ю";
        if (angle < 247.5f) return "ЮЗ";
        if (angle < 292.5f) return "З";
        return "СЗ";
    }

    /// <summary>Строка для HUD; пустая, если метки нет.</summary>
    public static string HudText =>
        Has ? $"Метка: {Distance:0} м · {Compass()}   (N — карта, ПКМ — снять)" : "";

    private static Transform PlayerTransform()
    {
        var go = GameObject.Find("Player");
        return go != null ? go.transform : null;
    }
}
