using UnityEngine;

/// <summary>
/// T-054: Болезни от холода и сырости (Outward). Промокший или замёрзший герой получает
/// дебаффы и простуду; сушка у костра и плащ помогают. Упрощённо: Сырость 0..100 (старт 0);
/// дождь (T-051 Weather.Rain) +2/с; костёр ≤6 м — сушка −5/с; плащ (T-058) — защита;
/// Сырость ≥ 60: простуда (MoveMultiplier ×0.85, RegenMultiplier ×0.5).
/// </summary>
public static class Dampness
{
    private static float _value = 0f; // 0..100
    private const float RainRate = 2f;      // +2/с в дождь
    private const float FireDryRate = 5f;  // −5/с у костра
    private const float DampThreshold = 60f; // порог сырости (простуда)

    /// <summary>Текущая сырость 0..100.</summary>
    public static float Value => _value;

    /// <summary>Промокший? (Сырость ≥ 60)</summary>
    public static bool IsDamp => _value >= DampThreshold;

    /// <summary>Множитель скорости от сырости (T-054): промокший ×0.85.</summary>
    public static float MoveMultiplier => IsDamp ? 0.85f : 1f;

    /// <summary>Множитель регена от сырости (T-054): промокший ×0.5.</summary>
    public static float RegenMultiplier => IsDamp ? 0.5f : 1f;

    /// <summary>
    /// T-058: текущая скорость намокания от дождя (0 в ясную погоду).
    /// Плащ (T-058) снижает её вдвое — защита от среды.
    /// </summary>
    public static float CurrentRainRate =>
        Weather.Current == Weather.Kind.Rain ? RainRate * (Equipment.ArmorId == "cloak" ? 0.5f : 1f) : 0f;

    /// <summary>Вызывается каждый кадр из DampnessDriver.</summary>
    public static void Tick(float dt)
    {
        float rate = 0f; // изменение сырости в секунду

        // Дождь намокает (T-058: плащ снижает вдвое)
        rate += CurrentRainRate;

        // Костёр сушит
        var player = GameObject.Find("Player");
        if (player != null && Torch.TryGetNearestFire(player.transform.position, out _, out float fireDist) && fireDist <= 6f)
            rate -= FireDryRate;

        _value = Mathf.Clamp(_value + rate * dt, 0f, 100f);
    }

    /// <summary>T-054: детерминированная установка сырости (для теста -dampness).</summary>
    public static void DebugSetValue(float value) => _value = Mathf.Clamp(value, 0f, 100f);

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame() => _value = 0f;
}

/// <summary>Драйвер сырости.</summary>
public class DampnessDriver : MonoBehaviour
{
    private void Update() => Dampness.Tick(Time.deltaTime);
}