using UnityEngine;

/// <summary>
/// Сытость в духе Kenshi (Agent A): герой постепенно голодает, еда — расходник пустоши.
///  - 100..30 — норма; ниже 30 — «голоден»: HP не заживает, скорость ×0.92;
///  - 0 — «истощение»: силы уходят (−0.6 HP/с), скорость ×0.85.
/// Еда: **B** съедает лучший паёк из рюкзака (сушёное мясо +35, хлеб +25).
/// Сушёное мясо падает с волков и продаётся у торговцев, хлеб — у торговцев.
/// Сытость сохраняется в save.json и видна в HUD тонкой полоской под здоровьем.
/// </summary>
public class Hunger : MonoBehaviour
{
    public const string DriedMeat = "сушёное мясо";
    public const string Bread = "хлеб";

    [SerializeField] private float startValue = 90f;
    [SerializeField] private float decayPerSecond = 0.06f;   // 100 → 0 примерно за 28 минут игры
    [SerializeField] private float hungryThreshold = 30f;
    [SerializeField] private float starveDamagePerSecond = 0.6f;
    [SerializeField] private float eatCooldown = 1.2f;

    public static float Value { get; private set; } = 90f;
    public static float Max => 100f;

    /// <summary>M28: сколько пайков съедено (шаг обучения «Еда»).</summary>
    public static int MealsEaten { get; private set; }

    /// <summary>Голоден: HP не заживает, шаг тяжелее.</summary>
    public static bool Hungry => Value < 30f;

    /// <summary>Истощён: здоровье уходит само.</summary>
    public static bool Starving => Value <= 0f;

    /// <summary>Множитель естественного заживления (0 — на голодный желудок не заживает).</summary>
    public static float RegenMultiplier => Hungry ? 0f : 1f;

    /// <summary>Множитель скорости от сытости.</summary>
    public static float MoveMultiplier => Starving ? 0.85f : (Hungry ? 0.92f : 1f);

    private SwordCombat _combat;
    private float _eatCd;
    private bool _warnedHungry;
    private bool _warnedStarving;

    /// <summary>Компонент игрока: автопилот ест через него.</summary>
    public static Hunger Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        _combat = GetComponent<SwordCombat>();
        Value = startValue;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        // Голод растёт всегда — даже в бою: Kenshi не делает поблажек
        Value = Mathf.Max(0f, Value - decayPerSecond * dt);

        if (!_warnedHungry && Value < hungryThreshold)
        {
            _warnedHungry = true;
            ControlsHint.Notice("Вы голодны — еда в рюкзаке (B)");
        }
        if (!_warnedStarving && Value <= 0f)
        {
            _warnedStarving = true;
            ControlsHint.Notice("Истощение! Срочно нужна еда (B)");
        }
        if (Value > hungryThreshold + 5f) { _warnedHungry = false; _warnedStarving = false; }

        if (Starving && _combat != null && _combat.Health > 0f)
        {
            // M36: без периодической тряски камеры — истощение видно по HUD и урону HP
            _combat.Starve(starveDamagePerSecond * dt);
        }

        _eatCd -= dt;
        if (_eatCd <= 0f && Input.GetKeyDown(KeyCode.B) &&
            !InventoryUI.IsOpen && !CraftingUI.IsOpen && !BigMapUI.IsOpen &&
            !DialogueSystem.IsOpen && !QuestEditor.IsOpen)
        {
            if (!TryEat(false)) _eatCd = 0.4f;
        }
    }

    /// <summary>
    /// Съесть лучший паёк. silent — без уведомлений (автопилот опрашивает сам).
    /// Возвращает false, если еды нет или герой уже сыт.
    /// </summary>
    public bool TryEat(bool silent)
    {
        if (Value >= Max - 2f)
        {
            if (!silent) ControlsHint.Notice("Вы сыты");
            return false;
        }

        string food = null;
        float gain = 0f, heal = 0f;
        if (Inventory.Get(DriedMeat) > 0) { food = DriedMeat; gain = 35f; heal = 5f; }
        else if (Inventory.Get(Bread) > 0) { food = Bread; gain = 25f; heal = 2f; }

        if (food == null)
        {
            if (!silent) ControlsHint.Notice("Еды нет — сушёное мясо падает с волков, хлеб продают торговцы");
            return false;
        }

        Inventory.Remove(food, 1);
        MealsEaten++; // M28: шаг обучения «Еда»
        Value = Mathf.Min(Max, Value + gain);
        if (_combat != null && heal > 0f) _combat.Heal(heal);
        _eatCd = eatCooldown;

        GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Step, 0.4f, 0.7f);
        if (!silent) ControlsHint.Notice($"Съедено: {food} (+{gain:0} сытости)");
        return true;
    }

    public static void Restore(float value) => Value = Mathf.Clamp(value, 0f, Max);

    public static void ResetForNewGame() => Value = 90f;
}
