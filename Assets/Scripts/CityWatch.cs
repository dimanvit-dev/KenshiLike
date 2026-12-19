using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Стража города: пока спокойно — нейтральна и патрулирует. Если игрок убивает
/// горожанина или торговца внутри города, стража этого города берётся за оружие
/// (Hostile = true) и преследует игрока. Срабатывает один раз на город.
/// </summary>
public class CityWatch : MonoBehaviour
{
    public static readonly List<CityWatch> _all = new List<CityWatch>();

    public string CityName;
    public float Radius = 24f;

    private readonly List<Bandit> _guards = new List<Bandit>();
    private bool _alarmed;

    public bool Alarmed => _alarmed;

    /// <summary>B-80: стража города (для NightWatch: факелы ночью, гашение на рассвете).</summary>
    public IReadOnlyList<Bandit> Guards => _guards;

    private void Awake()
    {
        // B-80 (закрыт латентный дефект): список стражников городов не пополнялся —
        // ReportCrime/тревога стражи (B-?) и факелы NightWatch не находили городов
        if (!_all.Contains(this)) _all.Add(this);
    }

    private void OnDestroy() { _all.Remove(this); }

    /// <summary>Стража города (регистрируется при постройке).</summary>
    public void Register(Bandit guard)
    {
        if (guard != null) _guards.Add(guard);
    }

    /// <summary>Преступление в точке: будим стражу того города, в чьих стенах оно случилось.</summary>
    public static void ReportCrime(Vector3 pos)
    {
        foreach (var watch in _all)
        {
            if (watch == null) continue;
            if ((watch.transform.position - pos).magnitude > watch.Radius) continue;
            watch.Alarm();
        }
    }

    private void Alarm()
    {
        if (_alarmed) return;
        _alarmed = true;

        int awake = 0;
        foreach (var guard in _guards)
        {
            if (guard == null || guard.IsDead) continue;
            guard.SetHostile(true);
            awake++;
        }

        if (awake > 0)
        {
            ControlsHint.Notice($"{CityName}: стража взялась за оружие!");
            Debug.Log($"[CityWatch] {CityName}: поднято стражников {awake}");
        }
    }
}
