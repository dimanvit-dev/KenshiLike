using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-095: Ручные ориентиры и метки от руки (The Long Dark). Игрок может ставить заметки
/// и метки на карте: ключевые точки (лагерь, водоём, перевал) запоминаются вручную. Упрощённо:
/// — клавиша M: поставить метку в позиции героя (с подписью «метка»);
/// — список меток: позиция + время + подпись (T-100: фильтр по типам);
/// — удаление — на экране карты (упрощённо: ClearAll);
/// — метки — независимый от тумана войны (T-057) слой: игрок сам решает, что важно.
/// T-100: подписи меток (Label) и фильтр CountOfLabel — иконки/заметки о ресурсах и опасностях.
/// </summary>
public static class MapMarks
{
    public struct Mark
    {
        public Vector3 Position;
        public float Time;
        public string Label;   // T-100: подпись (тип: «ресурс», «опасность», «костёр»...)
    }

    private static readonly List<Mark> _marks = new List<Mark>();

    /// <summary>Сколько меток поставлено (для тестов и UI).</summary>
    public static int Count => _marks.Count;

    /// <summary>Все метки (для экрана карты/тестов).</summary>
    public static IReadOnlyList<Mark> All => _marks;

    /// <summary>T-100: меток с данной подписью (фильтр по типам).</summary>
    public static int CountOfLabel(string label)
    {
        int count = 0;
        foreach (var m in _marks) if (m.Label == label) count++;
        return count;
    }

    /// <summary>T-095/T-100: поставить метку в позиции героя (клавиша M).</summary>
    public static void PlaceMark(string label = "метка")
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        _marks.Add(new Mark { Position = player.transform.position, Time = Time.time, Label = label });
        ControlsHint.Notice($"📍 Метка [{label}] поставлена (всего {_marks.Count})");
        Debug.Log($"[MapMarks] метка #{_marks.Count} [{label}]: ({player.transform.position.x:0}, {player.transform.position.z:0})");
    }

    /// <summary>T-095: удалить все метки (экран карты).</summary>
    public static void ClearAll()
    {
        _marks.Clear();
        Debug.Log("[MapMarks] все метки удалены");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _marks.Clear();
    }
}

/// <summary>Драйвер ручных меток: клавиша M.</summary>
public class MapMarksDriver : MonoBehaviour
{
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M)) MapMarks.PlaceMark();
    }
}