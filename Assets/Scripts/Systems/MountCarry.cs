using UnityEngine;

/// <summary>T-331/T-335/T-336: маунт — грузоподъёмность, скорость, выносливость (F8 — сесть/слезть).</summary>
public static class MountCarry
{
    public const float MaxStamina = 100f;
    public static bool HasMount { get; private set; } = true;
    public static int Tier { get; private set; } = 1;
    public static bool Mounted { get; private set; }
    public static float Stamina { get; private set; } = MaxStamina;

    /// <summary>T-332 (HB13): публичный сеттер выносливости для MountTiers (корм/стойло).</summary>
    public static void SetStamina(float value) { Stamina = Mathf.Clamp(value, 0f, MaxStamina); }

    /// <summary>T-340 (HB14): публичный сеттер наличия маунта для SaveSystem/Stables (загрузка/покупка).</summary>
    public static void SetHasMount(bool value) { HasMount = value; }

    public static float CarryBonusKg => HasMount && Mounted ? 8f * Mathf.Clamp(Tier, 1, 4) : 0f;
    public static float SpeedMultiplier
    {
        get
        {
            if (!HasMount || !Mounted) return 1f;
            float m = Stamina > 5f ? 1.25f + 0.07f * (Tier - 1) : 0.9f;
            if (Weight.OverEncumbered) m *= 0.85f;
            return m;
        }
    }

    public static void SetTier(int tier)
    {
        Tier = Mathf.Clamp(tier, 1, 4);
        Weight.ExtraCapacity = CarryBonusKg;
    }

    public static void ToggleMount()
    {
        if (!HasMount) return;
        Mounted = !Mounted;
        Weight.ExtraCapacity = CarryBonusKg;
        ControlsHint.Notice(Mounted ? $"Верхом на коне T{Tier}: груз +{CarryBonusKg:0} кг, скорость выше (F8 — слезть)" : "Спешился");
    }

    public static void Tick(float dt, bool moving)
    {
        Weight.ExtraCapacity = CarryBonusKg;
        if (Mounted && moving) Stamina = Mathf.Max(0f, Stamina - dt * (Weight.OverEncumbered ? 2.2f : 1.2f));
        else Stamina = Mathf.Min(MaxStamina, Stamina + dt * 3.5f);
    }

    public static void ResetForNewGame()
    {
        HasMount = true; Tier = 1; Mounted = false; Stamina = MaxStamina;
        Weight.ExtraCapacity = 0f;
    }
}

/// <summary>Драйвер маунта: F8 — сесть/слезть, выносливость и груз обновляются каждый кадр.</summary>
public class MountDriver : MonoBehaviour
{
    private PlayerController _move;

    private void Update()
    {
        if (MainMenu.IsOpen || ControlsHint.IsGameOver) return;
        if (Input.GetKeyDown(KeyCode.F8)) MountCarry.ToggleMount();
        if (_move == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _move = p.GetComponent<PlayerController>();
        }
        MountCarry.Tick(Time.deltaTime, _move != null && _move.LastSpeed > 0.8f);
    }
}
