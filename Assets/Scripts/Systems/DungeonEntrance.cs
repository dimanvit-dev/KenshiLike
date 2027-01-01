using UnityEngine;

/// <summary>
/// T-375 (HB21): вход в подземелье в POI — интеграция DungeonRun в RuinFort/PoiManager:
/// лестница/портал по F, проверка тира, переход на арену-подземелье, возврат после победы/провала.
/// API: TryEnterDungeon(playerPos), ExitDungeon(). Драйвер DungeonEntranceDriver следит за proxимостью POI.
/// </summary>
public static class DungeonEntrance
{
    private static bool _inDungeon;
    private static Vector3 _exitPosition;
    private static int _entriesPerformed;
    private static int _exitsPerformed;

    /// <summary>Находимся ли в подземелье.&lt;/summary&gt;
    public static bool InDungeon => _inDungeon;
    /// <summary>Сколько входов в подземелье сделано (для самопроверки).&lt;/summary&gt;
    public static int EntriesPerformed => _entriesPerformed;
    /// <summary>Сколько выходов из подземелья сделано (для самопроверки).&lt;/summary&gt;
    public static int ExitsPerformed => _exitsPerformed;

    /// <summary>Пытаться войти в подземелье: проверить proxимость к входу, тир игрока, запустить DungeonRun.&lt;/summary&gt;
    public static bool TryEnterDungeon(Vector3 playerPos, int playerTier = 1, bool silent = false)
    {
        if (_inDungeon)
        {
            if (!silent) ControlsHint.Notice("Вы уже в подземелье");
            return false;
        }

        // Проверка: есть ли nearby POI-вход (упрощённо — любой RuinFort в радиусе 20 м)
        // В полной реализации — поиск PoiManager.Register'd POI типа RuinFort
        bool hasEntrance = FindNearestEntrance(playerPos) != null;
        if (!hasEntrance)
        {
            if (!silent) ControlsHint.Notice("Рядом нет входа в подземелье");
            return false;
        }

        _exitPosition = playerPos; // запомнить позицию для возврата
        _inDungeon = true;
        _entriesPerformed++;

        // Запустить забег (T-371) + модификаторы (T-373) + таймер (T-374)
        DungeonRun.StartRun(playerTier, silent: true);
        DungeonModifiers.RollModifiers(playerTier, silent: true);
        DungeonTimer.StartTimer(playerTier, silent: true);

        if (!silent) ControlsHint.Notice($"Вход в подземелье T{playerTier} (F — выход)");
        Debug.Log($"[DungeonEntrance] вход в подземелье: тир {playerTier}, позиция возврата {_exitPosition}");
        return true;
    }

    /// <summary>Выйти из подземелья: вернуть игрока на позицию входа, завершить забег.&lt;/summary&gt;
    public static void ExitDungeon(bool silent = false)
    {
        if (!_inDungeon)
        {
            if (!silent) ControlsHint.Notice("Вы не в подземелье");
            return;
        }

        _inDungeon = false;
        _exitsPerformed++;

        // Завершить забег/таймер
        bool cleared = DungeonRun.CurrentState == DungeonRun.RunState.Cleared;
        int tier = DungeonRun.CurrentTier;
        DungeonTimer.EndTimer(cleared, tier, silent: true);
        DungeonModifiers.ClearModifiers();

        // Вернуть игрока (упрощённо — лог; в полной реализации — телепорт Player)
        var player = GameObject.Find("Player");
        if (player != null)
            player.transform.position = _exitPosition;

        if (!silent) ControlsHint.Notice("Выход из подземелья");
        Debug.Log($"[DungeonEntrance] выход из подземелья, возврат на {_exitPosition}");
    }

    private static Vector3? FindNearestEntrance(Vector3 playerPos)
    {
        // Упрощённо: ищем PoiManager POI типа RuinFort в радиусе 20 м
        // В полной реализации — перебор PoiManager.Register'd POI
        var pois = Poi.PoiManager.All;
        if (pois == null) return null;

        foreach (var poi in pois)
        {
            if (poi.Kind != Poi.PoiKind.RuinFort) continue;
            float dist = Vector3.Distance(playerPos, poi.Pos);
            if (dist <= 20f) return poi.Pos;
        }
        return null;
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        _inDungeon = false;
        _exitPosition = Vector3.zero;
        _entriesPerformed = 0;
        _exitsPerformed = 0;
        Debug.Log("[DungeonEntrance] сброшено при новой игре");
    }
}

/// <summary>Драйвер входа в подземелье: следит за proxимостью игрока к входу, обрабатывает клавишу F.&lt;/summary&gt;
public class DungeonEntranceDriver : MonoBehaviour
{
    private float _checkTimer;

    private void Update()
    {
        _checkTimer -= Time.deltaTime;
        if (_checkTimer > 0f) return;
        _checkTimer = 0.5f;

        var player = GameObject.Find("Player");
        if (player == null) return;

        // клавиша F — вход/выход
        if (Input.GetKeyDown(KeyCode.F))
        {
            if (DungeonEntrance.InDungeon)
                DungeonEntrance.ExitDungeon();
            else
                DungeonEntrance.TryEnterDungeon(player.transform.position, playerTier: 1);
        }
    }
}