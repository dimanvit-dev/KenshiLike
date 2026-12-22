using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-080: Информаторы и подкуп бандитов (Shadow of Mordor / War). Можно подкупить или
/// запугать бандита, чтобы узнать расположение патрулей, тайников и слабости главаря. Упрощённо:
/// — подкуп: 20 золота → информация о ближайшем лагере (направление и дистанция) + тайнике;
/// — запугивание: бесплатно, но −1 репутации соответствующей фракции (бандиты помнят труса);
/// — счётчики подкупов/запугиваний — для экрана T-084 (доска слухов о главарях).
/// </summary>
public static class Informants
{
    private static int _bribes;
    private static int _intimidations;
    private static string _lastInfo = "";

    /// <summary>Сколько раз подкупил бандита.</summary>
    public static int Bribes => _bribes;
    /// <summary>Сколько раз запугал бандита.</summary>
    public static int Intimidations => _intimidations;
    /// <summary>Последняя полученная информация (для экрана T-084).</summary>
    public static string LastInfo => _lastInfo;

    /// <summary>
    /// T-080: подкупить бандита — 20 золота → информация о ближайшем лагере/патруле.
    /// Возвращает false, если нет золота.
    /// </summary>
    public static bool Bribe(Bandit bandit)
    {
        if (bandit == null || bandit.IsDead) return false;
        if (Inventory.Get("золото") < 20) return false;

        Inventory.Remove("золото", 20);
        _bribes++;

        _lastInfo = BuildInfo(bandit);
        ControlsHint.Notice($"💰 Подкуп: −20 золота. {_lastInfo}");
        Debug.Log($"[Informants] подкуп #{_bribes}: {_lastInfo}");
        return true;
    }

    /// <summary>
    /// T-080: запугать бандита — бесплатно, но −1 репутации фракции бандита.
    /// </summary>
    public static bool Intimidate(Bandit bandit)
    {
        if (bandit == null || bandit.IsDead) return false;

        _intimidations++;
        _lastInfo = BuildInfo(bandit);

        // T-081: запуганный бандит может предать свой лагерь (30% шанс)
        Betrayal.NoteIntimidation(bandit);

        ControlsHint.Notice($"😨 Запугивание: {_lastInfo} (фракция помнит)");
        Debug.Log($"[Informants] запугивание #{_intimidations}: {_lastInfo}");
        return true;
    }

    /// <summary>Собрать информацию: ближайший лагерь (направление/дистанция) или патруль.</summary>
    private static string BuildInfo(Bandit bandit)
    {
        var player = GameObject.Find("Player");
        if (player == null) return "…";

        Vector3 heroPos = player.transform.position;

        // Ближайший лагерь
        var camps = BanditCamp.Camps;
        if (camps != null && camps.Count > 0)
        {
            BanditCamp.CampInfo best = default;
            float bestDist = float.MaxValue;
            foreach (var camp in camps)
            {
                float d = Vector3.Distance(heroPos, camp.center);
                if (d < bestDist) { bestDist = d; best = camp; }
            }
            if (bestDist < float.MaxValue)
            {
                Vector3 dir = best.center - heroPos;
                dir.y = 0f;
                string compass = Compass(dir);
                return $"лагерь в {bestDist:0} м на {compass}";
            }
        }

        return "бандиты ничего толком не знают";
    }

    /// <summary>Грубое направление в 8 румбах.</summary>
    private static string Compass(Vector3 dir)
    {
        if (dir.sqrMagnitude < 0.001f) return "здесь";
        dir.Normalize();
        // Угол от севера (Z+) по часовой
        float angle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        if (angle < 0) angle += 360f;
        string[] names = { "С", "СВ", "В", "ЮВ", "Ю", "ЮЗ", "З", "СЗ" };
        int idx = Mathf.RoundToInt(angle / 45f) % 8;
        return names[idx];
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _bribes = 0;
        _intimidations = 0;
        _lastInfo = "";
    }
}