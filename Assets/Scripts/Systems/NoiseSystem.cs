using UnityEngine;

/// <summary>
/// T-045: Шум и привлекательность (Project Zomboid). Бег, бой, факел и костёр издают шум,
/// привлекающий врагов; можно красться и бросать отвлекающие предметы. Упрощённо:
/// NoiseSystem.Emit(pos, radius) — бандиты в радиусе становятся враждебными;
/// Driver отслеживает бег героя (>5 м/с) и издаёт шум (радиус 20 м).
/// </summary>
public static class NoiseSystem
{
    private static float _lastNoiseTime;
    private const float NoiseCooldown = 1f; // кулдаун шума 1 с

    /// <summary>Издать шум: бандиты в радиусе становятся враждебными.</summary>
    public static void Emit(Vector3 pos, float radius)
    {
        if (Time.time - _lastNoiseTime < NoiseCooldown) return;
        _lastNoiseTime = Time.time;

        radius *= Weather.NoiseMultiplier; // T-051: дождь усиливает шум

        int alerted = 0;
        foreach (var bandit in Object.FindObjectsOfType<Bandit>())
        {
            if (bandit.IsDead) continue;
            float dist = Vector3.Distance(bandit.transform.position, pos);
            if (dist <= radius && !bandit.Hostile)
            {
                bandit.SetHostile(true);
                alerted++;
            }
        }

        if (alerted > 0)
        {
            Debug.Log($"[NoiseSystem] шум: {(radius):0} м, разбужено бандитов: {alerted}");
            WorldEventFeed.Report($"Шум привлёк врагов ({alerted})", 1, pos);
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame() => _lastNoiseTime = 0f;
}

/// <summary>Драйвер шума: бег героя издаёт шум (радиус 20 м).</summary>
public class NoiseSystemDriver : MonoBehaviour
{
    private Vector3 _lastPos;
    private bool _hasLast;

    private void Start()
    {
        var player = GameObject.Find("Player");
        if (player != null) _lastPos = player.transform.position;
        _hasLast = player != null;
    }

    private void Update()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 pos = player.transform.position;
        if (_hasLast)
        {
            float speed = (pos - _lastPos).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            if (speed > 5f) // бег
                NoiseSystem.Emit(pos, 20f);
        }
        _lastPos = pos;
        _hasLast = true;
    }
}