using UnityEngine;

/// <summary>
/// Раны в духе Kenshi (Agent A): тяжёлые удары калечат руку или ногу.
///  - нога: герой хромает и идёт медленнее (сильная рана — ещё и без уклонения);
///  - рука: удары слабее и медленнее, взмах вялый.
/// Рана лечится бинтом (Healing) или сама заживает: лёгкая — за 45 с, тяжёлая — за 150 с.
/// Стойкость снижает шанс получить рану. Состояние сохраняется в save.json (F5/F9).
/// </summary>
public static class Wounds
{
    /// <summary>Максимальная тяжесть раны: 0 — здоров, 1 — лёгкая, 2 — тяжёлая.</summary>
    public static int ArmSeverity { get; private set; }
    public static int LegSeverity { get; private set; }

    // T-012: Постоянные шрамы после тяжёлых ран — видны навсегда (визуальный след + лёгкий дебафф).
    // Шрам остаётся после заживления тяжёлой раны (severity 2): ×0.95 урон/скорость (очень слабый),
    // лечится у лекаря за 50 золота (WanderingHealer) или в лагере (костёр + еда).
    private static int _armScars;   // 0..3 — сколько шрамов на руке
    private static int _legScars;   // 0..3 — сколько шрамов на ноге
    public static int ArmScars => _armScars;
    public static int LegScars => _legScars;
    public static int TotalScars => _armScars + _legScars;

    /// <summary>T-012: множитель урона от шрамов (×0.95 за каждый, мин 0.85).</summary>
    public static float ScarDamageMultiplier => Mathf.Max(0.85f, 1f - 0.05f * _armScars);

    /// <summary>T-012: множитель скорости от шрамов ноги (×0.95 за каждый, мин 0.85).</summary>
    public static float ScarMoveMultiplier => Mathf.Max(0.85f, 1f - 0.05f * _legScars);

    // Сколько секунд осталось до самостоятельного заживления (0 — ран нет)
    private static float _armHeal;
    private static float _legHeal;

    private static float _lastWoundTime = -100f;
    private static WoundsTicker _ticker;

    /// <summary>Множитель скорости ходьбы от раны ноги (T-012: + шрамы ×0.95 за каждый).</summary>
    public static float MoveMultiplier =>
        (LegSeverity <= 0 ? 1f : (LegSeverity == 1 ? 0.62f : 0.38f)) * ScarMoveMultiplier;

    /// <summary>Множитель урона от раны руки.</summary>
    public static float DamageMultiplier =>
        (ArmSeverity <= 0 ? 1f : (ArmSeverity == 1 ? 0.78f : 0.58f)) * ScarDamageMultiplier;

    /// <summary>Множитель задержки удара от раны руки (1.0 — здоров).</summary>
    public static float CooldownMultiplier =>
        ArmSeverity <= 0 ? 1f : (ArmSeverity == 1 ? 1.18f : 1.42f);

    /// <summary>С перебитой ногой уклонение недоступно.</summary>
    public static bool CanDodge => LegSeverity < 2;

    /// <summary>Хромает — для анимации походки.</summary>
    public static bool Limping => LegSeverity > 0 || _legScars > 0;

    /// <summary>0..1 для анимации хромоты: чем тяжелее рана/шрамы, тем заметнее перекос.</summary>
    public static float LimpAmount => LegSeverity <= 0 ? (_legScars > 0 ? 0.15f * _legScars : 0f) : (LegSeverity == 1 ? 0.55f : 1f);

    public static bool AnyWound => ArmSeverity > 0 || LegSeverity > 0;

    /// <summary>Строка статуса для HUD; пустая, если герой цел.</summary>
    public static string StatusText
    {
        get
        {
            if (!AnyWound) return "";
            string arm = ArmSeverity > 0
                ? $"рука {(ArmSeverity == 1 ? "ранена" : "перебита")}: удар ×{DamageMultiplier:0.00}"
                : "";
            string leg = LegSeverity > 0
                ? $"нога {(LegSeverity == 1 ? "ранена" : "перебита")}: скорость ×{MoveMultiplier:0.00}" +
                  (LegSeverity == 2 ? ", уклонение недоступно" : "")
                : "";
            return "Раны: " + (arm.Length > 0 && leg.Length > 0 ? arm + "   |   " + leg : arm + leg);
        }
    }

    /// <summary>Создаёт тикер заживления (вызывается из GameBootstrap один раз).</summary>
    public static void EnsureTicker(GameObject host)
    {
        if (_ticker != null || host == null) return;
        _ticker = host.AddComponent<WoundsTicker>();
    }

    /// <summary>
    /// Попытка получить рану от пропущенного удара: чем тяжелее удар, тем выше шанс.
    /// Стойкость героя снижает шанс, но не убирает его полностью.
    /// </summary>
    public static void TryWound(float damage)
    {
        if (damage < 12f) return;

        int toughness = Stats.Level(Stats.Kind.Toughness);
        float chance = Mathf.Clamp(0.20f - 0.010f * toughness, 0.05f, 0.20f);
        chance += Mathf.Clamp01((damage - 12f) / 60f) * 0.25f;
        if (Random.value > chance) return;

        // Тяжёлый удар может сразу перебить конечность
        int severity = damage >= 34f && Random.value < 0.4f ? 2 : 1;

        if (Random.value < 0.5f)
        {
            if (severity <= ArmSeverity) return;
            ArmSeverity = severity;
            _armHeal = severity == 2 ? 150f : 45f;
            ControlsHint.Notice(severity == 2
                ? "Рука перебита — удары слабые и медленные (бинт вылечит)"
                : "Рука ранена — удары слабее");
        }
        else
        {
            if (severity <= LegSeverity) return;
            LegSeverity = severity;
            _legHeal = severity == 2 ? 150f : 45f;
            ControlsHint.Notice(severity == 2
                ? "Нога перебита — герой хромает и не может уклоняться (бинт вылечит)"
                : "Нога ранена — герой хромает");
        }

        _lastWoundTime = Time.time;
        GameAudio.PlayAt(PlayerPos(), GameAudio.Thud, 0.5f, 0.8f);

        // T-047: рана может дать инфекцию (25%)
        Infections.TryInfect();
    }

    /// <summary>Перевязка лечит все раны (бинт расходуется в Healing).</summary>
    public static void CureAll()
    {
        if (!AnyWound) return;
        ArmSeverity = 0;
        LegSeverity = 0;
        _armHeal = 0f;
        _legHeal = 0f;
        ControlsHint.Notice("Раны обработаны — конечности снова слушаются");
    }

    /// <summary>
    /// T-012: лечение шрамов у лекаря (WanderingHealer) — 50 золота за один шрам.
    /// Списывает золото из инвентаря. Возвращает количество вылеченных шрамов (0 — нечего лечить или нет золота).
    /// </summary>
    public static int TreatScars(int goldAvailable)
    {
        const int scarCost = 50;
        int treated = 0;
        int gold = goldAvailable;

        // Лечим руку, потом ногу (по одному шраму за 50 золота)
        while (_armScars > 0 && gold >= scarCost)
        {
            _armScars--;
            gold -= scarCost;
            treated++;
        }
        while (_legScars > 0 && gold >= scarCost)
        {
            _legScars--;
            gold -= scarCost;
            treated++;
        }

        if (treated > 0)
        {
            // Списываем золото из инвентаря
            Inventory.Remove("золото", treated * scarCost);
            ControlsHint.Notice($"Шрамы пролечены: {treated} шт. (−{treated * scarCost} золота). Урон ×{ScarDamageMultiplier:0.00}, скорость ×{ScarMoveMultiplier:0.00}");
            Debug.Log($"[T-012] шрамы пролечены: {treated}, осталось руки={_armScars} ноги={_legScars}, золота −{treated * scarCost}");
        }
        return treated;
    }

    /// <summary>T-012: сколько шрамов всего (для теста).</summary>
    public static int ScarsCount => _armScars + _legScars;

    /// <summary>Заживление по таймеру; вызывается тикером.</summary>
    public static void Tick()
    {
        float dt = Time.deltaTime;

        if (ArmSeverity > 0)
        {
            _armHeal -= dt;
            if (_armHeal <= 0f)
            {
                int prevSeverity = ArmSeverity;
                ArmSeverity = 0;
                // T-012: тяжёлая рана оставляет шрам (макс. 3)
                if (prevSeverity == 2 && _armScars < 3)
                {
                    _armScars++;
                    ControlsHint.Notice($"Шрам на руке ({_armScars}/3): удар ×{ScarDamageMultiplier:0.00} — лечится у лекаря");
                    Debug.Log($"[T-012] шрам на руке: {_armScars}/3, урон ×{ScarDamageMultiplier:0.00}");
                }
                else
                {
                    ControlsHint.Notice("Рука зажила");
                }
            }
        }

        if (LegSeverity > 0)
        {
            _legHeal -= dt;
            if (_legHeal <= 0f)
            {
                int prevSeverity = LegSeverity;
                LegSeverity = 0;
                // T-012: тяжёлая рана оставляет шрам (макс. 3)
                if (prevSeverity == 2 && _legScars < 3)
                {
                    _legScars++;
                    ControlsHint.Notice($"Шрам на ноге ({_legScars}/3): скорость ×{ScarMoveMultiplier:0.00} — лечится у лекаря");
                    Debug.Log($"[T-012] шрам на ноге: {_legScars}/3, скорость ×{ScarMoveMultiplier:0.00}");
                }
                else
                {
                    ControlsHint.Notice("Нога зажила");
                }
            }
        }
    }

    public static int[] ToSave() => new[] { ArmSeverity, LegSeverity, _armScars, _legScars };

    /// <summary>Восстановление из сохранения: таймер заживления сбрасывается на полный.</summary>
    public static void Load(int[] values)
    {
        if (values == null || values.Length < 2)
        {
            ArmSeverity = 0;
            LegSeverity = 0;
            _armHeal = 0f;
            _legHeal = 0f;
            _armScars = 0;
            _legScars = 0;
            return;
        }

        ArmSeverity = Mathf.Clamp(values[0], 0, 2);
        LegSeverity = Mathf.Clamp(values[1], 0, 2);
        _armHeal = ArmSeverity == 2 ? 150f : (ArmSeverity == 1 ? 45f : 0f);
        _legHeal = LegSeverity == 2 ? 150f : (LegSeverity == 1 ? 45f : 0f);
        // T-012: шрамы (старые сейвы могут не содержать — тогда 0)
        _armScars = values.Length > 2 ? Mathf.Clamp(values[2], 0, 3) : 0;
        _legScars = values.Length > 3 ? Mathf.Clamp(values[3], 0, 3) : 0;
    }

    /// <summary>Новая игра: герой цел, шрамов нет.</summary>
    public static void Clear()
    {
        ArmSeverity = 0;
        LegSeverity = 0;
        _armHeal = 0f;
        _legHeal = 0f;
        _armScars = 0;
        _legScars = 0;
    }

    private static Vector3 PlayerPos()
    {
        var p = GameObject.Find("Player");
        return p != null ? p.transform.position + Vector3.up * 0.9f : Vector3.zero;
    }
}

/// <summary>Тикер заживления ран: живёт на объекте-хосте GameBootstrap.</summary>
public class WoundsTicker : MonoBehaviour
{
    private void Update() => Wounds.Tick();
}
