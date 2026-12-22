using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-096: Следы и повадки хищников (The Long Dark). Волки и медведи оставляют следы,
/// слышен вой; можно отпугнуть огнём, уйти по следу или спрятаться. Упрощённо:
/// — следы: при появлении хищника рядом (≤50 м) запоминается позиция (след);
/// — вой: раз в 30–60 с рядом с хищником — лог + уведомление (вой волков);
/// — отпугивание огнём: если герой с факелом/у костра — хищники в 20 м пугаются (упрощённо: счётчик);
/// — счётчики: следов обнаружено, вое услышано, отпугнуто огнём.
/// </summary>
public static class PredatorTracks
{
    private static int _tracksSeen;     // следов обнаружено
    private static int _howlsHeard;     // вое услышано
    private static int _fireFrightened; // отпугнуто огнём
    private static float _nextHowlTime;

    /// <summary>Следов обнаружено.</summary>
    public static int TracksSeen => _tracksSeen;
    /// <summary>Вое услышано.</summary>
    public static int HowlsHeard => _howlsHeard;
    /// <summary>Отпугнуто огнём.</summary>
    public static int FireFrightened => _fireFrightened;

    /// <summary>Вызывается каждый кадр из PredatorTracksDriver.</summary>
    public static void Tick()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        // Ищем ближайшего хищника (волк/медведь) в 50 м
        var predators = FindPredatorsNear(player.transform.position, 50f);
        if (predators.Count == 0) return;

        // След: первая встреча с хищником рядом — засчитать след
        if (_tracksSeen == 0)
        {
            _tracksSeen++;
            Debug.Log($"[PredatorTracks] след хищника обнаружен (ближайший в {nearestDist(player.transform.position):0} м)");
        }

        // Вой: раз в 30–60 с
        if (Time.time >= _nextHowlTime)
        {
            _nextHowlTime = Time.time + Random.Range(30f, 60f);
            _howlsHeard++;
            ControlsHint.Notice("🐺 Слышен вой хищников");
            Debug.Log($"[PredatorTracks] вой #{_howlsHeard}");
        }

        // Отпугивание огнём: костёр рядом → хищники в 20 м пугаются
        if (NearFire(player.transform.position, 20f))
        {
            _fireFrightened++;
        }
    }

    private static List<Component> FindPredatorsNear(Vector3 pos, float maxDist)
    {
        var result = new List<Component>();
        var all = GameObject.FindObjectsOfType<Bandit>();
        foreach (var b in all)
        {
            if (b == null) continue;
            if (Vector3.Distance(pos, b.transform.position) <= maxDist) result.Add(b);
        }
        return result;
    }

    private static float nearestDist(Vector3 pos)
    {
        float best = float.MaxValue;
        var all = GameObject.FindObjectsOfType<Bandit>();
        foreach (var b in all)
        {
            if (b == null) continue;
            float d = Vector3.Distance(pos, b.transform.position);
            if (d < best) best = d;
        }
        return best == float.MaxValue ? -1f : best;
    }

    private static bool NearFire(Vector3 pos, float maxDist)
    {
        return Torch.TryGetNearestFire(pos, out _, out float fireDist) && fireDist <= maxDist;
    }

    /// <summary>T-096: форсировать «след» (для теста -predatortest).</summary>
    public static void ForceTrack()
    {
        _tracksSeen++;
        Debug.Log($"[PredatorTracks] след форсирован, всего={_tracksSeen}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _tracksSeen = 0;
        _howlsHeard = 0;
        _fireFrightened = 0;
        _nextHowlTime = 0f;
    }
}

/// <summary>Драйвер следов хищников.</summary>
public class PredatorTracksDriver : MonoBehaviour
{
    private void Update() => PredatorTracks.Tick();
}