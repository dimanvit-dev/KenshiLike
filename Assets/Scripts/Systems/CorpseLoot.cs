using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// B-17: труп с лутом. Компонент вешается на объект бандита/волка в момент смерти:
/// тело лежит Lifetime секунд (затем тонет в земле, как раньше), к нему можно подойти
/// на 2 м и нажать F — золото зависит от уровня бандита (B-86), с шансом бинт или железо;
/// с волка — сушёное мясо. Лутается один раз, повторное F отвечает «пусто».
/// Одновременно не более MaxCorpses трупов — старые исчезают первыми. Второй меш не строится.
/// B-86: золото `Random.Range(5, 9 + 2 * level)` (lvl 1: 5–10, lvl 10: 5–28), шанс бинта/железа
/// `Mathf.Clamp(0.25f + 0.02f * level, 0.25f, 0.5f)`; главарь/вожак — как минимум 10.
/// </summary>
public class CorpseLoot : MonoBehaviour
{
    public enum Kind { Bandit, Wolf, Chieftain }

    public const float Lifetime = 60f;
    public const int MaxCorpses = 20;
    public const float LootRadius = 2f;
    private const float HintRadius = 3.5f;   // здесь всплывает подсказка «F — обыскать»
    private const float HintDelay = 1.6f;    // даём показаться уведомлениям об убийстве

    private static readonly List<CorpseLoot> _all = new List<CorpseLoot>();
    private static Transform _player;

    private readonly List<string> _items = new List<string>(3);
    private readonly List<int> _counts = new List<int>(3);
    private readonly List<string> _weaponIds = new List<string>(1);   // B-20: редкое снаряжение главаря
    private readonly List<string> _armorIds = new List<string>(1);
    private int _gold;
    private int _level; // B-86: уровень бандита (1..10; главарь/вожак — как минимум 10)
    private float _age;
    private bool _looted;
    private bool _hintShown;
    private Kind _kind;

    /// <summary>Сколько трупов сейчас в мире (диагностика).</summary>
    public static int Count
    {
        get
        {
            _all.RemoveAll(c => c == null);
            return _all.Count;
        }
    }

    /// <summary>Труп отлежал своё — тонет в землю, лута больше нет.</summary>
    public bool Expired => _age >= Lifetime;
    public bool Lootable => !_looted && !Expired;
    public bool Looted => _looted;

    /// <summary>Есть ли обыскиваемый труп в радиусе от точки (торговец и пленные уступают клавишу F).</summary>
    public static bool LootableWithin(Vector3 pos, float radius)
    {
        foreach (var c in _all)
        {
            if (c == null || !c.Lootable) continue;
            if (Flat(c.transform.position, pos) <= radius) return true;
        }
        return false;
    }

    /// <summary>Превратить погибшего бандита/волка в труп с лутом; для главаря — с редким снаряжением.
    /// B-86: level — уровень бандита (1..10; главарь/вожак — как минимум 10).</summary>
    public static CorpseLoot Attach(GameObject body, Kind kind, string weaponId = null, string armorId = null, int level = 1)
    {
        // Кап: старые трупы уходят первыми
        _all.RemoveAll(c => c == null);
        while (_all.Count >= MaxCorpses)
        {
            CorpseLoot oldest = _all[0];
            _all.RemoveAt(0);
            if (oldest != null) Destroy(oldest.gameObject);
        }

        var corpse = body.AddComponent<CorpseLoot>();
        corpse._kind = kind;
        corpse._level = Mathf.Max(1, level); // B-86: уровень бандита (главарь/вожак — как минимум 10)
        corpse.RollLoot(kind);
        if (!string.IsNullOrEmpty(weaponId)) corpse._weaponIds.Add(weaponId);
        if (!string.IsNullOrEmpty(armorId)) corpse._armorIds.Add(armorId);

        // Светящийся уровень и полоска здоровья лежащему телу не нужны
        Transform label = body.transform.Find("LevelLabel");
        if (label != null) label.gameObject.SetActive(false);
        Transform bar = body.transform.Find("HealthBar");
        if (bar != null) bar.gameObject.SetActive(false);

        _all.Add(corpse);

        // T-383 (HB23): столб света над редким снаряжением главаря — исчезнет при обыске
        if (!string.IsNullOrEmpty(weaponId) || !string.IsNullOrEmpty(armorId))
            LootBeam.SpawnBeam(body.transform.position + Vector3.up * 0.5f, ItemQuality.Max);

        return corpse;
    }

    private void RollLoot(Kind kind)
    {
        // B-20: в трупе главаря лагеря — 100–200 золота (редкое снаряжение передаётся отдельно)
        if (kind == Kind.Chieftain)
        {
            _gold = Random.Range(100, 201);
            return;
        }

        // B-86: золото зависит от уровня бандита: Random.Range(5, 9 + 2 * level)
        // lvl 1: 5–10, lvl 5: 5–18, lvl 10+: 5–28
        _gold = Random.Range(5, 9 + 2 * _level);
        // B-86: шанс бинта/железа зависит от уровня: Clamp(0.25 + 0.02 * level, 0.25, 0.5)
        float itemChance = Mathf.Clamp(0.25f + 0.02f * _level, 0.25f, 0.5f);
        if (Random.value < itemChance) Add(Healing.BandageItem, 1);
        if (Random.value < itemChance) Add("железо", 1);

        // Связка с голодом: волк — источник еды, без пайка герой умирает от истощения
        if (kind == Kind.Wolf && Random.value < 0.5f) Add(Hunger.DriedMeat, 1);
    }

    private void Add(string item, int count)
    {
        _items.Add(item);
        _counts.Add(count);
    }

    private void Update()
    {
        _age += Time.deltaTime;
        if (_looted || Expired) return;
        if (Knockout.IsDowned) return;

        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p == null) return;
            _player = p.transform;
        }

        float dist = Flat(transform.position, _player.position);
        if (dist > HintRadius)
        {
            _hintShown = false; // ушёл — при новом подходе подскажем ещё раз
            return;
        }

        if (!_hintShown && _age >= HintDelay)
        {
            _hintShown = true;
            ControlsHint.Notice("F — обыскать тело");
        }

        // F обслуживает только ближайший труп в радиусе 2 м
        if (dist > LootRadius || !IsNearest(_player.position)) return;
        if (Input.GetKeyDown(KeyCode.F)) TryLoot();
    }

    private bool IsNearest(Vector3 from)
    {
        float best = Flat(transform.position, from);
        foreach (var c in _all)
        {
            if (c == null || c == this || !c.Lootable) continue;
            if (Flat(c.transform.position, from) < best) return false;
        }
        return true;
    }

    /// <summary>Обыскать тело: true — лут забран. Повторный вызов отвечает «пусто».</summary>
    public bool TryLoot()
    {
        if (!Lootable)
        {
            if (_looted) ControlsHint.Notice("Пусто — тело уже обыскано");
            return false;
        }
        _looted = true;

        var sb = new StringBuilder(64);
        sb.Append("Обыскано: +").Append(_gold).Append(" золота");
        if (_gold > 0) Inventory.Add("золото", _gold, false);
        for (int i = 0; i < _items.Count; i++)
        {
            Inventory.Add(_items[i], _counts[i], false);
            sb.Append(", +").Append(_counts[i]).Append(' ').Append(_items[i]);
        }

        // B-20: редкое оружие и броня главаря — в рюкзак по id каталога Equipment (как в B-1)
        foreach (var id in _weaponIds)
            if (Equipment.UnlockWeapon(id)) sb.Append(", ").Append(Equipment.WeaponName(id));
        foreach (var id in _armorIds)
            if (Equipment.UnlockArmor(id)) sb.Append(", ").Append(Equipment.ArmorName(id));

        // T-383 (HB23): столб света над трупом исчезает при обыске
        LootBeam.RemoveBeam(transform.position + Vector3.up * 0.5f);

        ControlsHint.Notice(sb.ToString());
        GameAudio.PlayAt(transform.position, GameAudio.Hit, 0.4f, 1.3f);
        string who = _kind == Kind.Wolf ? "волк" : _kind == Kind.Chieftain ? "главарь лагеря" : "бандит";
        Debug.Log("[Loot] " + who + ": " + sb);
        return true;
    }

    /// <summary>
    /// Самопроверка (-loottest): трупы у героя, обыск, повторный обыск и лимит трупов.
    /// Вызывается DebugHooks по шагам; step 0 — подготовка, 1 — обыск, 2 — лимит.
    /// </summary>
    public static string SelfTest(int step)
    {
        var player = GameObject.Find("Player");
        var world = WorldGenerator.Instance;
        if (player == null || world == null) return "нет игрока или мира";

        Vector3 o = player.transform.position;
        if (step == 0)
        {
            SpawnCorpse(o + new Vector3(1.6f, 0f, 0.6f), true);
            SpawnCorpse(o + new Vector3(-1.2f, 0f, 1.4f), false);
            return $"трупов рядом с героем: {Count}";
        }

        if (step == 1)
        {
            var report = new StringBuilder();
            foreach (var c in _all)
            {
                if (c == null || !c.Lootable) continue;
                bool first = c.TryLoot();
                bool again = c.TryLoot();
                report.Append(c._kind == Kind.Wolf ? "волк" : "бандит").Append(": первый обыск=").Append(first)
                      .Append(", повторный=").Append(again).Append("; ");
            }
            int gold = Inventory.Get("золото");
            return report.ToString() + $"золото у героя={gold}";
        }

        // Лимит: 25 новых трупов — в мире должно остаться не больше MaxCorpses
        for (int i = 0; i < 25; i++)
            SpawnCorpse(o + new Vector3(5f + i * 0.7f, 0f, -4f), false);
        return $"создано 25 трупов, в мире {Count} (лимит {MaxCorpses})";
    }

    private static void SpawnCorpse(Vector3 pos, bool wolf)
    {
        pos.y = WorldGenerator.Instance.GetHeight(pos.x, pos.z);
        if (wolf)
        {
            var wgo = new GameObject("LootTestWolf");
            wgo.transform.position = pos;
            wgo.AddComponent<Wolf>().TakeDamage(99999f);
            return;
        }

        var go = new GameObject("LootTestBandit");
        go.transform.position = pos;
        Bandit.ForceNextFaction(Faction.Shek);
        Bandit.ForceNextLevel(3);
        go.AddComponent<Bandit>().TakeDamage(99999f, default, false);
    }

    /// <summary>B-86:spawn a corpse of a bandit of the given level (for self-check -lootleveltest).</summary>
    public static CorpseLoot DebugSpawnCorpse(int level, Vector3 pos)
    {
        pos.y = WorldGenerator.Instance != null ? WorldGenerator.Instance.GetHeight(pos.x, pos.z) : pos.y;
        var go = new GameObject($"LootLevelTestCorpse_{level}");
        go.transform.position = pos;
        Bandit.ForceNextFaction(Faction.Shek);
        Bandit.ForceNextLevel(level);
        var bandit = go.AddComponent<Bandit>();
        bandit.TakeDamage(99999f, default, false);
        // CorpseLoot.Attach is called from Bandit.TakeDamage on death; we need to get the component
        return go.GetComponent<CorpseLoot>();
    }

    /// <summary>B-86: loot boundaries for a bandit of the given level (for self-check -lootleveltest).</summary>
    public static void DebugLootBounds(int level, out int minGold, out int maxGold, out float itemChance)
    {
        minGold = 5;
        maxGold = 9 + 2 * level;
        itemChance = Mathf.Clamp(0.25f + 0.02f * level, 0.25f, 0.5f);
    }

    private static float Flat(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
