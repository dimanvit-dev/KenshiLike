using UnityEngine;

/// <summary>
/// Нокаут в духе Kenshi (Agent A): смертельный удар в бою не убивает героя сразу,
/// а отправляет его в беспамятство. Через 6 секунд он приходит в себя с четвертью
/// здоровья: мародёры забирают четверть золота, голод усиливается.
/// Настоящая смерть остаётся за падением в пропасть и истощением.
/// </summary>
public class Knockout : MonoBehaviour
{
    public const float Duration = 6f;

    /// <summary>Герой без сознания: не двигается, не бьёт, урон не проходит.</summary>
    public static bool IsDowned { get; private set; }

    /// <summary>0..1 — прогресс беспамятства (для HUD).</summary>
    public static float Progress { get; private set; }

    /// <summary>0..1 — насколько сильно герой «лежит» (для анимации).</summary>
    public static float Visual { get; private set; }

    [SerializeField] private float reviveHealthPart = 0.25f;
    [SerializeField] private int hungerLoss = 15;
    [SerializeField] private float goldLossPart = 0.25f;

    private SwordCombat _combat;
    private float _timer;

    private void Awake()
    {
        _combat = GetComponent<SwordCombat>();
    }

    /// <summary>Смертельный удар: герой падает без сознания вместо мгновенной смерти.</summary>
    public bool Enter()
    {
        if (IsDowned) return false;
        IsDowned = true;
        _timer = Duration;
        Progress = 0f;
        Visual = 0f;
        GameAudio.PlayAt(transform.position + Vector3.up, GameAudio.Thud, 0.9f, 0.75f);
        ThirdPersonCamera.Shake(0.35f);
        ControlsHint.Notice("Вы без сознания...");
        Debug.Log("[Knockout] герой потерял сознание");
        return true;
    }

    private void Update()
    {
        if (!IsDowned)
        {
            Visual = Mathf.MoveTowards(Visual, 0f, Time.deltaTime * 3f);
            return;
        }

        _timer -= Time.deltaTime;
        Progress = Mathf.Clamp01(1f - _timer / Duration);
        Visual = Mathf.MoveTowards(Visual, 1f, Time.deltaTime * 4f);

        if (_timer <= 0f) Wake();
    }

    private void Wake()
    {
        IsDowned = false;
        Progress = 0f;

        // Компонент вешается раньше SwordCombat и в Awake его ещё нет — берём лениво,
        // иначе герой очнётся с 0 HP и игра объявит гибель (нашёл Agent B)
        if (_combat == null) _combat = GetComponent<SwordCombat>();
        if (_combat != null) _combat.ReviveTo(reviveHealthPart);
        Hunger.Restore(Hunger.Value - hungerLoss);

        int gold = Inventory.Get("золото");
        // T-353 (HB17): потеря лута в ядре — LootRisk по режиму зоны + страховка (ItemInsurance)
        var lootLoss = LootRisk.CalculateLootLoss(transform.position, ItemInsurance.HasInsurance);
        int stolen = Mathf.FloorToInt(lootLoss.goldLoss);
        if (stolen <= 0) stolen = Mathf.FloorToInt(gold * goldLossPart); // fallback: базовые 25% если зона не определена
        if (stolen > 0) Inventory.Remove("золото", stolen);

        // T-353: списание предметов по доле риска (безопасная зона — 0); список потерь в логе
        var lostItems = LootRisk.ApplyItemLoss(lootLoss.itemsLossFraction);
        // T-354: страховая выплата после поражения (если есть активные полисы)
        int insurancePayout = ItemInsurance.OnDefeat();
        // T-360 (HB18): статистика риска — нокауты и потерянное золото
        AdventureStats.RegisterKnockout(stolen);
        if (insurancePayout > 0) AdventureStats.RegisterInsurancePayout(insurancePayout);
        if (stolen > 0 || lostItems.Count > 0 || insurancePayout > 0)
        {
            string lossLog = $"потери: золото -{stolen}" +
                (lostItems.Count > 0 ? ", предметы: " + string.Join(", ", lostItems) : "") +
                (insurancePayout > 0 ? ", страховая выплата +" + insurancePayout : "");
            Debug.Log($"[Knockout] T-353: {lossLog}");
        }

        ThirdPersonCamera.Shake(0.12f);
        ControlsHint.Notice(stolen > 0
            ? $"Очнулся: мародёры забрали {stolen} золота"
            : "Очнулся: жив, но голова гудит");
        Debug.Log($"[Knockout] герой очнулся, hp={(_combat != null ? _combat.Health : 0f):0}/" +
                  $"{(_combat != null ? _combat.MaxHealth : 0f):0}, украдено {stolen} золота, сытость={Hunger.Value:0}");
    }
}
