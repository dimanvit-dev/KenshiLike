using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-12: Статический список наёмников-спутников игрока.
/// Спутник — нейтральный Bandit с флагом IsCompanion, который следует за игроком и бьёт его врагов.
/// </summary>
public static class Companion
{
    private static readonly List<Bandit> _companions = new List<Bandit>();

    // T-004: жалованье и мораль спутников
    private static readonly Dictionary<Bandit, int> _morale = new Dictionary<Bandit, int>();
    private const int WageGold = 15;            // жалованье: 15 золота
    private const string WageFood = "сушёное мясо"; // и 1 сушёное мясо
    private static CompanionPayMonitor _payMonitor;

    /// <summary>T-004: мораль спутника (0–100; 100 — по умолчанию).</summary>
    public static int GetMorale(Bandit c)
    {
        int m;
        return _morale.TryGetValue(c, out m) ? m : 100;
    }

    /// <summary>T-004: монитор жалованья (создаётся при первом спутнике).</summary>
    private static void EnsurePayMonitor()
    {
        if (_payMonitor != null) return;
        var go = new GameObject("CompanionPayMonitor");
        _payMonitor = go.AddComponent<CompanionPayMonitor>();
    }

    /// <summary>
    /// T-004: обработка жалованья — вызывается при смене игровых суток.
    /// Каждый спутник требует 15 золота + 1 сушёное мясо:
    /// оплачено → мораль +10 (до 100); только золото → −10; ничего → −25.
    /// Мораль &lt; 50 — спутник подавлен (боевые качества ×0.8);
    /// мораль ≤ 0 — спутник уходит (увольнение при долгой задержке).
    /// </summary>
    public static void ProcessWages()
    {
        if (_companions.Count == 0) return;

        var leaving = new List<Bandit>();
        foreach (var c in _companions)
        {
            if (c == null || c.IsDead) continue;

            int morale = GetMorale(c);
            // T-015: жадина-спутник требует жалованье ×2 (жадность — хочет больше золота)
            int wage = c.Trait == Bandit.NamedTrait.Greedy ? WageGold * 2 : WageGold;
            bool paidGold = Inventory.Get("золото") >= wage;
            bool paidFood = Inventory.Get(WageFood) > 0;

            if (paidGold && paidFood)
            {
                Inventory.Remove("золото", wage);
                Inventory.Remove(WageFood, 1);
                morale = Mathf.Min(100, morale + 10);
                ControlsHint.Notice($"Спутник получил жалованье: −{wage} золота, −1 сушёное мясо");
            }
            else if (paidGold)
            {
                Inventory.Remove("золото", wage);
                morale -= 10;
                ControlsHint.Notice("Спутник без еды: жалованье частично (мораль −10)");
            }
            else
            {
                morale -= 25;
                ControlsHint.Notice("Спутник не получил жалованье: мораль падает");
            }

            _morale[c] = morale;

            // Подавленность: мораль < 50 — боевые качества ×0.8 (DemoralizedMul)
            bool wasDemoralized = c.Demoralized;
            c.SetDemoralized(morale < 50);
            if (c.Demoralized && !wasDemoralized)
                ControlsHint.Notice($"Спутник подавлен: мораль {morale} — боевые качества снижены");

            Debug.Log($"[T-004] жалованье: мораль спутника {morale}, подавлен={c.Demoralized}");

            if (morale <= 0) leaving.Add(c);
        }

        // Увольнение: мораль ≤ 0 — спутник уходит
        foreach (var c in leaving)
        {
            if (c == null || c.IsDead) continue;
            ControlsHint.Notice("Спутник уволился: долгая задержка жалованья");
            Debug.Log("[T-004] спутник уволился (мораль ≤ 0)");
            c.SetCompanion(false); // внутри: Companion.Remove + разрыв привязки
        }
    }

    /// <summary>Список спутников (публичное свойство для DIAG и сохранения).</summary>
    public static IReadOnlyList<Bandit> Companions => _companions;

    /// <summary>Добавить спутника (максимум 2).</summary>
    public static void Add(Bandit companion)
    {
        if (_companions.Count >= 2) return;
        if (companion == null || companion.IsDead) return;
        companion.AssignRandomTrait(); // T-062: черта характера у каждого спутника
        _companions.Add(companion);
        _morale[companion] = 100; // T-004: мораль нового спутника
        EnsurePayMonitor();        // T-004: монитор жалованья
    }

    /// <summary>Убрать спутника (при смерти или увольнении).</summary>
    public static void Remove(Bandit companion)
    {
        _companions.Remove(companion);
        _morale.Remove(companion); // T-004
    }

    /// <summary>Очистить список (при загрузке сохранения, если Agent A будет сохранять спутников).</summary>
    public static void ClearCompanions()
    {
        _companions.Clear();
    }

    /// <summary>Количество живых спутников.</summary>
    public static int AliveCount
    {
        get
        {
            int count = 0;
            foreach (var c in _companions)
                if (c != null && !c.IsDead) count++;
            return count;
        }
    }

    // B-85: кулдаун спутника-лекаря (общий на всех спутников — не тратить два бинта подряд)
    private static float _nextAidT = 0f;

    /// <summary>
    /// B-85: спутник-лекарь — если герой тяжело ранен вне боя (HP &lt; 40% максимума),
    /// ближайший живой спутник в 8 м перевязывает его: 1 бинт → +40 HP, раны сняты.
    /// Условия: герой не без сознания (Knockout.IsDowned), нет враждебных врагов в 15 м,
    /// у героя есть бинты; кулдаун 8 с (общий на всех спутников). Вызывается из
    /// Bandit.UpdateCompanion — работает только при наличии спутника.
    /// </summary>
    public static void TryAidHero()
    {
        if (Time.time < _nextAidT) return;
        var player = GameObject.Find("Player");
        if (player == null) return;
        var combat = player.GetComponent<SwordCombat>();
        if (combat == null) return;
        if (Knockout.IsDowned) return;                        // герой без сознания
        if (combat.Health >= 0.4f * combat.MaxHealth) return;   // не тяжело ранен
        if (Caravan.HostileEnemyNear(player.transform.position, 15f)) return; // враги рядом
        int bandages = Inventory.Get(Healing.BandageItem);
        if (bandages <= 0) return;

        // Ближайший живой спутник в 8 м от героя
        Bandit nearest = null;
        float best = 8f;
        foreach (var c in _companions)
        {
            if (c == null || c.IsDead || !c.IsCompanion) continue;
            float d = Vector3.Distance(player.transform.position, c.transform.position);
            if (d <= best) { best = d; nearest = c; }
        }
        if (nearest == null) return;

        // Перевязка: 1 бинт → +40 HP, раны сняты
        _nextAidT = Time.time + 8f;
        Inventory.Remove(Healing.BandageItem, 1);
        float hpA = combat.Health;
        combat.Heal(40f);
        Wounds.CureAll();
        ControlsHint.Notice("Спутник перевязал вас: +40 HP (бинт −1)");
        Debug.Log($"[Companion] перевязка героя: hp {hpA:0}->{combat.Health:0}, бинтов {bandages}->{Inventory.Get(Healing.BandageItem)}");
    }
}

/// <summary>
/// T-004: монитор жалованья — при смене игровых суток требует плату спутникам.
/// </summary>
public class CompanionPayMonitor : MonoBehaviour
{
    private int _lastDay;

    private void Awake()
    {
        _lastDay = DayNightCycle.DayCount;
    }

    private void Update()
    {
        if (DayNightCycle.DayCount != _lastDay)
        {
            _lastDay = DayNightCycle.DayCount;
            Companion.ProcessWages();
        }
    }
}