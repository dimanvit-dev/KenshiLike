using UnityEngine;

/// <summary>
/// T-133: Календарь и планирование (Mount & Blade). Экран календаря с событиями: ярмарки,
/// турниры, дедлайны контрактов, выбросы и дни жалованья. Упрощённо:
/// — Calendar.AddEvent(day, type, description): событие добавлено;
/// — события показываются в UI (упрощённо: счётчик + лог);
/// — счётчики: EventsAdded, byType.
/// </summary>
public static class Calendar
{
    public enum EventType { Festival, Tournament, ContractDeadline, Emission, Payday }

    private static int _eventsAdded;
    private static int _festivals;
    private static int _tournaments;
    private static int _deadlines;
    private static int _emissions;
    private static int _paydays;

    /// <summary>Событий добавлено.</summary>
    public static int EventsAdded => _eventsAdded;
    /// <summary>Ярмарок.</summary>
    public static int Festivals => _festivals;
    /// <summary>Турниров.</summary>
    public static int Tournaments => _tournaments;
    /// <summary>Дедлайнов.</summary>
    public static int Deadlines => _deadlines;
    /// <summary>Выбросов.</summary>
    public static int Emissions => _emissions;
    /// <summary>Дней жалованья.</summary>
    public static int Paydays => _paydays;

    /// <summary>T-133: добавить событие в календарь.</summary>
    public static void AddEvent(int day, EventType type, string description)
    {
        _eventsAdded++;
        switch (type)
        {
            case EventType.Festival: _festivals++; break;
            case EventType.Tournament: _tournaments++; break;
            case EventType.ContractDeadline: _deadlines++; break;
            case EventType.Emission: _emissions++; break;
            case EventType.Payday: _paydays++; break;
        }
        Debug.Log($"[Calendar] событие день {day}: {type} — {description}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _eventsAdded = 0;
        _festivals = 0;
        _tournaments = 0;
        _deadlines = 0;
        _emissions = 0;
        _paydays = 0;
    }
}