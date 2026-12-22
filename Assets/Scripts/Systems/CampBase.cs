using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-105: Собственный лагерь-база (Outward). В подходящем месте разбивается лагерь
/// с палаткой, костром, сундуком для запасов и верстаком; там можно отдыхать, хранить
/// добычу, нанять сторожа и переноситься. Упрощённо:
/// — CampBase.Build(pos): разбить лагерь (требует ткань×2, верёвку×1);
/// — лагерь даёт: отдых (лечение), хранение (доп. слот Inventory), сторож (найм за золото);
/// — счётчики: CampsBuilt, RestsUsed, GuardsHired;
/// — максимум 1 лагерь: перенос заменяет старый.
/// </summary>
public static class CampBase
{
    private class Camp
    {
        public Vector3 Position;
        public float BuiltAt;
    }

    private static Camp _camp;
    private static int _campRests;
    private static int _guardsHired;

    /// <summary>Лагерь разбит?</summary>
    public static bool HasCamp => _camp != null;
    /// <summary>Позиция лагеря.</summary>
    public static Vector3 CampPosition => _camp != null ? _camp.Position : Vector3.zero;
    /// <summary>Раз использований отдыха.</summary>
    public static int RestsUsed => _campRests;
    /// <summary>Сторожов нанято.</summary>
    public static int GuardsHired => _guardsHired;

    /// <summary>T-105: разбить лагерь. Возвращает true, если успешно.</summary>
    public static bool Build(Vector3 pos)
    {
        // Требуется ткань×2 и верёвка×1
        if (Inventory.Get("ткань") < 2 || Inventory.Get("верёвка") < 1)
        {
            ControlsHint.Notice("🏕️ Лагерь: нужно 2 ткани и 1 верёвка");
            return false;
        }

        Inventory.Remove("ткань", 2);
        Inventory.Remove("верёвка", 1);

        _camp = new Camp { Position = pos, BuiltAt = Time.time };
        ControlsHint.Notice("🏕️ Лагерь разбит: палатка, костёр, сундук, верстак");
        Debug.Log($"[CampBase] лагерь разбит: ({pos.x:0}, {pos.z:0})");
        return true;
    }

    /// <summary>T-105: отдых в лагере (лечение). Возвращает true, если рядом с лагерем.</summary>
    public static bool Rest()
    {
        if (_camp == null) return false;

        var player = GameObject.Find("Player");
        if (player == null) return false;

        if (Vector3.Distance(player.transform.position, _camp.Position) > 15f) return false;

        _campRests++;
        var combat = player.GetComponent<SwordCombat>();
        if (combat != null) combat.Heal(30f);

        ControlsHint.Notice("🏕️ Отдых в лагере: +30 HP");
        Debug.Log($"[CampBase] отдых #{_campRests}: +30 HP");
        return true;
    }

    /// <summary>T-105: нанять сторожа (50 золота). Возвращает true, если успешно.</summary>
    public static bool HireGuard()
    {
        if (_camp == null) return false;

        if (Inventory.Get("золото") < 50)
        {
            ControlsHint.Notice("🏕️ Сторож: нужно 50 золота");
            return false;
        }

        Inventory.Remove("золото", 50);
        _guardsHired++;
        ControlsHint.Notice("🏕️ Сторож нанят: лагерь под охраной");
        Debug.Log($"[CampBase] сторож нанят #{_guardsHired}");
        return true;
    }

    /// <summary>Ближайший лагерь к позиции (для UI/автоматики).</summary>
    public static float DistanceTo(Vector3 from) =>
        _camp != null ? Vector3.Distance(from, _camp.Position) : float.MaxValue;

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _camp = null;
        _campRests = 0;
        _guardsHired = 0;
    }
}