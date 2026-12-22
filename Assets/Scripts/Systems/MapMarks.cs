using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-095: Ручные ориентиры и метки от руки (The Long Dark). Игрок может ставить заметки
/// и метки на карте: ключевые точки (лагерь, водоём, перевал) запоминаются вручную. Упрощённо:
/// — клавиша M: поставить метку в позиции героя (счётчик меток, лог);
/// — список меток: позиция + время; удаление — на экране карты (упрощённо: ClearAll);
/// — метки — независимый от тумана войны (T-057) слой: игрок сам решает, что важно.
/// </summary>
public static class MapMarks
{
    public struct Mark
    {
        public Vector3 Position;
        public float Time;
    }

    private static readonly List<Mark> _marks = new List<Mark>();

    /// <summary>Сколько меток поставлено (для тестов и UI).</summary>
    public static int Count => _marks.Count;

    /// <summary>Все метки (для экрана карты/тестов).</summary>
    public static IReadOnlyList<Mark> All => _marks;

    /// <summary>T-095: поставить метку в позиции героя (клавиша M).</summary>
    public static void PlaceMark()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        _marks.Add(new Mark { Position = player.transform.position, Time = Time.time });
        ControlsHint.Notice($"📍 Метка поставлена (всего {_marks.Count})");
        Debug.Log($"[MapMarks] метка #{_marks.Count}: ({player.transform.position.x:0}, {player.transform.position.z:0})");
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