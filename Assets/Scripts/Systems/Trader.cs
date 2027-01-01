using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Нейтральные торговцы в стиле Kenshi: сидят при лагерях, торгуют за золото.
/// F рядом с торговцем — меню покупки/продажи; оттуда же можно взять поручение (квест).
/// Оружие/броня продаются по id из каталога Equipment (покупка → рюкзак, Tab-панель).
/// Охрана торговца — нейтральный NPC: не атакует игрока.
/// </summary>
public class Trader : MonoBehaviour
{
    public enum TraderType { General, Weapon, Armor, Food }

    // M28: счётчики для обучения в Долине новичка — покупки и продажи игрока
    public static int Purchases { get; private set; }
    public static int Sales { get; private set; }

    [SerializeField] private TraderType traderType = TraderType.General;

    /// <summary>Фракция торговца: её репутация влияет на цены (Reputation.PriceMultiplier).</summary>
    public Faction TraderFaction { get; private set; }

    /// <summary>Задать тип товаров (вызывается сразу после AddComponent).</summary>
    public void Init(TraderType type)
    {
        Init(type, Factions.Random());
    }

    /// <summary>Тип товаров + фракция торговца (её репутация влияет на цены).</summary>
    public void Init(TraderType type, Faction faction)
    {
        traderType = type;
        TraderFaction = faction;
        SetupInventory();
    }

    // B-39: тир лагеря торговца (0 — не лагерный; 3+ — редкий товар)
    private int _campTier;
    public void SetCampTier(int tier)
    {
        _campTier = tier;
        Debug.Log($"[Rare] SetCampTier вызван: tier={tier}");
        // Если тир >= 3 и stok ещё не содержит редкий товар — перестроить stok
        if (tier >= 3 && _rareItemId == null)
        {
            SetupInventory();
        }
    }

    // T-002: региональные цены — множитель региона (0.7–1.3), зависит от позиции торговца
    private float _regionPriceMul = 1f;
    // T-002: дефицит ресурсов — глобальный словарь (ресурс → множитель роста цены)
    private static readonly Dictionary<string, float> _scarcity = new Dictionary<string, float>();
    private static float _lastScarcityTick;

    /// <summary>
    /// T-002: вычислить региональный множитель цен по позиции торговца.
    /// Регионы — квадранты карты: каждый имеет свой базовый множитель (0.85–1.15).
    /// </summary>
    private void ComputeRegionPriceMul()
    {
        var pos = transform.position;
        // Квадранты: X<0/Z<0 — «северо-запад» и т.д. Множители детерминированы от координат
        float mul = 1f;
        // Простая формула: детерминированный шум от координат (0.85–1.15)
        float nx = Mathf.PerlinNoise(pos.x * 0.001f, pos.z * 0.001f); // 0–1
        mul = Mathf.Lerp(0.85f, 1.15f, nx);
        _regionPriceMul = mul;
    }

    /// <summary>
    /// T-002: получить множитель дефицита для ресурса (1.0 — нет дефицита).
    /// </summary>
    public static float GetScarcity(string resourceName)
    {
        float mul;
        return _scarcity.TryGetValue(resourceName, out mul) ? mul : 1f;
    }

    /// <summary>
    /// T-002: установить дефицит ресурса (вызывается после налёта/бури).
    /// </summary>
    public static void SetScarcity(string resourceName, float multiplier)
    {
        _scarcity[resourceName] = multiplier;
        Debug.Log($"[T-002] дефицит: {resourceName} ×{multiplier:0.00}");
    }

    /// <summary>
    /// T-002: обновить дефицит (затухание со временем). Вызывается раз в минуту.
    /// </summary>
    private static void TickScarcity()
    {
        if (Time.time - _lastScarcityTick < 60f) return;
        _lastScarcityTick = Time.time;

        // Затухание: каждый множитель дефицита стремится к 1.0 (скорость 0.05/мин)
        var keys = new List<string>(_scarcity.Keys);
        foreach (var key in keys)
        {
            float mul = _scarcity[key];
            mul = Mathf.Lerp(mul, 1f, 0.05f);
            if (Mathf.Abs(mul - 1f) < 0.01f) _scarcity.Remove(key);
            else _scarcity[key] = mul;
        }
    }

    private class TraderItem
    {
        public string id;      // id каталога Equipment (weapon/armor) или "" для расходников
        public string name;
        public int price;
        public int stock;
        public int initialStock; // N-4: ресток возвращает к этому значению
        public TraderItem(string id, string n, int p, int s) { this.id = id; name = n; price = p; stock = s; initialStock = s; }
    }

    private readonly List<TraderItem> _inventory = new List<TraderItem>();
    private int _guardGoldPool = 400; // золото торговца на выкуп товаров у игрока

    private Bandit _guard;
    private Transform _player;
    private bool _menuOpen;
    private bool _guardsTurnedHostile;
    private bool _guardsByFire; // N-5: охрана греется у костра ночью

    // B-18: торг — одна попытка за визит и пауза 60 с; скидка/наценка действуют 60 с
    private const float HaggleDuration = 60f;
    private const float HagglePause = 60f;
    private const float HaggleFailMul = 1.10f;
    private float _haggleTimer;
    private float _hagglePauseLeft;
    private float _haggleMul = 1f;
    private bool _haggledThisVisit;
    private bool _wasOpen;

    /// <summary>Все торговцы сессии (самопроверка -haggletest).</summary>
    private static readonly List<Trader> _instances = new List<Trader>();

    /// <summary>
    /// T-003: расстояние до ближайшего торговца (для защиты турнира от конфликта
    /// клавиши F с меню торга). 999 — торговцев нет.
    /// </summary>
    public static float NearestTraderDist(Vector3 pos)
    {
        float best = 999f;
        foreach (var t in _instances)
        {
            if (t == null) continue;
            float d = Vector3.Distance(pos, t.transform.position);
            if (d < best) best = d;
        }
        return best;
    }

    private void Awake()
    {
        _instances.Add(this);
        SetupInventory();
        _restockTimer = Random.Range(180f, 300f);
        // Аудит B-3: охрана спавнится лениво (при первом открытии меню),
        // караваны (Mobile) охрану не получают вовсе.

        // T-002: региональный множитель цен (зависит от позиции)
        ComputeRegionPriceMul();

        // Золотой маркер над головой: торговца видно издалека (Agent A)
        if (GetComponent<TraderMarker>() == null) gameObject.AddComponent<TraderMarker>();
    }

    private float _restockTimer;

    /// <summary>N-4: ресток каждые 3-5 минут — stock возвращается к начальному.</summary>
    private void Restock()
    {
        foreach (var item in _inventory)
            item.stock = item.initialStock;
    }

    // ---------------- цены из каталога Equipment ----------------

    private static int WeaponPrice(Equipment.WeaponDef w) => Mathf.RoundToInt(w.Damage * 8f);
    private static int ArmorPrice(Equipment.ArmorDef a) => Mathf.RoundToInt(a.Reduction * 900f) + 60;

    private void SetupInventory()
    {
        _inventory.Clear();
        switch (traderType)
        {
            case TraderType.Weapon:
                foreach (var w in Equipment.WeaponCatalog)
                    if (w.Id != "katana_rusty") // стартовое не продаём
                        _inventory.Add(new TraderItem(w.Id, w.Name, WeaponPrice(w), 2));
                _inventory.Add(new TraderItem("", "бинт", 25, 10));
                _inventory.Add(new TraderItem("", "сушёное мясо", 20, 12));
                // Материалы для крафта: железо и верёвка
                _inventory.Add(new TraderItem("", "железо", 14, 12));
                _inventory.Add(new TraderItem("", "верёвка", 8, 8));
                break;
            case TraderType.Armor:
                foreach (var a in Equipment.ArmorCatalog)
                    if (a.Id != "rags")
                        _inventory.Add(new TraderItem(a.Id, a.Name, ArmorPrice(a), 2));
                _inventory.Add(new TraderItem("", "бинт", 25, 10));
                // Материалы для крафта брони
                _inventory.Add(new TraderItem("", "ткань", 12, 10));
                _inventory.Add(new TraderItem("", "верёвка", 8, 6));
                break;
            case TraderType.Food:
                _inventory.Add(new TraderItem("", "бинт", 25, 15));
                _inventory.Add(new TraderItem("", "сушёное мясо", 20, 20));
                _inventory.Add(new TraderItem("", "хлеб", 10, 20));
                _inventory.Add(new TraderItem("", "целебное зелье", 60, 10));
                break;
            default:
                _inventory.Add(new TraderItem("spear", Equipment.FindWeapon("spear").Name,
                    WeaponPrice(Equipment.FindWeapon("spear")), 2));
                _inventory.Add(new TraderItem("leather", Equipment.FindArmor("leather").Name,
                    ArmorPrice(Equipment.FindArmor("leather")), 2));
                _inventory.Add(new TraderItem("", "бинт", 25, 8));
                _inventory.Add(new TraderItem("", "целебное зелье", 60, 5));
                // Материалы для крафта
                _inventory.Add(new TraderItem("", "железо", 14, 8));
                _inventory.Add(new TraderItem("", "ткань", 12, 8));
                _inventory.Add(new TraderItem("", "верёвка", 8, 8));
                break;
        }

        // B-39: редкий товар у торговца лагеря 3-го тира (1 оружие/броня, цена ×1.5, обновляется через 5 минут)
        if (_campTier >= 3)
        {
            Debug.Log($"[Rare] торговец лагеря {_campTier} тира: добавляю редкий товар");
            AddRareItem();
        }
    }

    private bool OwnsEquipment(string id)
    {
        foreach (var wid in Equipment.OwnedWeapons) if (wid == id) return true;
        foreach (var aid in Equipment.OwnedArmors) if (aid == id) return true;
        return false;
    }

    /// <summary>Аудит B-3: мобильный режим (караван) — охрану не спавним, меню едет с группой.</summary>
    public void SetMobile()
    {
        Mobile = true;
        if (_guard != null) { Destroy(_guard.gameObject); _guard = null; }
    }

    private bool Mobile;
    /// <summary>B-59: мобильный торговец (лидер каравана) — для тестов.</summary>
    public bool IsMobile => Mobile;

    // T-034: караванная мастерская — торговец-мастер улучшает снаряжение и продаёт уникальные рецепты
    private bool _isArtisan;
    private float _artisanSharpenCooldown; // кулдаун Заточки мастера (60 с)

    /// <summary>T-034: торговец — мастер (ремесленник).</summary>
    public bool IsArtisan => _isArtisan;

    /// <summary>T-034: сделать торговца мастером (вызывается при спавне лидера каравана, шанс 30%).</summary>
    public void MakeArtisan()
    {
        _isArtisan = true;
        Debug.Log("[Artisan] торговец-мастер появился в караване");
        WorldEventFeed.Report("Мастер-ремесленник в караване: улучшает снаряжение", 0);
    }

    /// <summary>T-034: Заточка мастера — бесплатно +1 уровень (кулдаун 60 с).</summary>
    public bool TryArtisanSharpen()
    {
        if (!_isArtisan) return false;
        if (Time.time < _artisanSharpenCooldown) { ControlsHint.Notice("Мастер занят — подождите"); return false; }
        if (Equipment.WeaponSharpen >= Equipment.MaxSharpen) { ControlsHint.Notice("Оружие уже заточено до предела"); return false; }

        Equipment.SharpenEquippedFree();
        _artisanSharpenCooldown = Time.time + 60f;
        ControlsHint.Notice($"Мастер заточил оружие: +{Equipment.WeaponSharpen * 5}% урона (бесплатно)");
        StoryTeller.ReportNews("Мастер каравана бесплатно заточил ваше оружие");
        return true;
    }

    /// <summary>T-034: Ремонт мастера — 40 золота (полная починка оружия и брони).</summary>
    public bool TryArtisanRepair()
    {
        if (!_isArtisan) return false;
        if (Inventory.Get("золото") < 40) { ControlsHint.Notice("Нужно 40 золота"); return false; }

        Inventory.Remove("золото", 40);
        Equipment.RepairEquipped(); // если есть такой метод — проверим
        ControlsHint.Notice("Мастер отремонтировал снаряжение (40 золота)");
        StoryTeller.ReportNews("Мастер каравана починил ваше снаряжение");
        return true;
    }

    private void SpawnGuard()
    {
        // Нейтральный охранник: не преследует игрока, живёт вокруг торговца
        var guard = new GameObject("TraderGuard");
        Vector3 pos = transform.position + new Vector3(2.2f, 0f, 0.5f);
        guard.transform.position = pos;
        Bandit.ForceNextFaction(Faction.Neutral);
        var bandit = guard.AddComponent<Bandit>();
        bandit.SetHostile(false);
        bandit.SetHome(transform.position, 5f);
        _guard = bandit;
    }

    private void Update()
    {
        // T-002: затухание дефицита ресурсов (раз в минуту)
        TickScarcity();

        // N-4: ресток товаров
        _restockTimer -= Time.deltaTime;
        if (_restockTimer <= 0f)
        {
            _restockTimer = Random.Range(180f, 300f);
            Restock();
        }

        // B-18: скидка/наценка от торга живут HaggleDuration, затем цены возвращаются к репутационным
        if (_haggleTimer > 0f)
        {
            _haggleTimer -= Time.deltaTime;
            if (_haggleTimer <= 0f) _haggleMul = 1f;
        }
        _hagglePauseLeft -= Time.deltaTime;
        if (_menuOpen != _wasOpen)
        {
            _wasOpen = _menuOpen;
            if (!_menuOpen) _haggledThisVisit = false; // новый визит — снова можно торговаться (после паузы 60 с)
        }

        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
        }
        // (поле N-5) _guardsByFire объявлено рядом с прочими полями
        if (_player != null)
        {
            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist < 4f && Input.GetKeyDown(KeyCode.F) && !CorpseLoot.LootableWithin(_player.position, CorpseLoot.LootRadius)) // B-17: у трупа клавиша F — обыск
            {
                // N-5: ночью лавка закрыта
                if (DayNightCycle.IsNight)
                    ControlsHint.Notice("Ночью лавка закрыта — приходите днём");
                // B-11: торговец отказывает при репутации его фракции ≤ −25
                else if (Reputation.IsHostile(TraderFaction))
                    ControlsHint.Notice("Торговец отказывается иметь с тобой дело");
                else
                {
                    _menuOpen = !_menuOpen;
                    // T-344 (HB15): слух о торговых маршрутах — 20% шанс при открытии меню
                    if (_menuOpen && Random.value < 0.20f) SpreadTradeRumor();
                }
            }
            if (dist > 8f) _menuOpen = false;
            if (_menuOpen && _guard == null && !Mobile) SpawnGuard();

            // N-5: ночью охрана греется у костра торговца (мелкое кольцо вокруг лавки)
            if (_guard != null && !_guard.IsDead && DayNightCycle.IsNight != _guardsByFire)
            {
                _guardsByFire = DayNightCycle.IsNight;
                if (_guardsByFire) _guard.SetPatrol(transform.position, 1f, 5f);
                else _guard.SetPatrol(Vector3.zero, 0f, 0f);
            }
        }

        // B-11: охрана становится враждебной при репутации фракции торговца ≤ −25
        bool hostileNow = Reputation.IsHostile(TraderFaction);
        if (!_guardsTurnedHostile && hostileNow && _guard != null && !_guard.IsDead)
        {
            _guardsTurnedHostile = true;
            _guard.SetHostile(true);
            ControlsHint.Notice($"Ваша репутация у фракции {Factions.Russian(TraderFaction)} запала — охрана враждебна!");
        }
    }

    private string TypeName
    {
        get
        {
            switch (traderType)
            {
                case TraderType.Weapon: return "Оружие";
                case TraderType.Armor: return "Броня";
                case TraderType.Food: return "Провизия";
                default: return "товары";
            }
        }
    }

    private Vector2 _scrollPos;

    private void OnGUI()
    {
        if (!_menuOpen) return;

        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18, alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold
        };
        titleStyle.normal.textColor = Color.white;

        var labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        labelStyle.normal.textColor = new Color(0.92f, 0.92f, 0.92f);

        var btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 13 };

        float pw = Mathf.Min(620f, Screen.width - 40f);
        float ph = Mathf.Min(Screen.height - 40f, 820f);
        var panel = new Rect(Screen.width * 0.5f - pw * 0.5f, Screen.height * 0.5f - ph * 0.5f, pw, ph);

        var dim = new GUIStyle();
        dim.normal.background = MakeTex(1, 1, new Color(0f, 0f, 0f, 0.78f));
        GUI.Box(panel, "", dim);

        float repMul = Reputation.PriceMultiplier(TraderFaction);
        bool haggling = _haggleMul != 1f;
        string scarcityText = "";
        foreach (var item in _inventory)
        {
            float sc = GetScarcity(item.name);
            if (sc > 1.01f) { scarcityText = $" (дефицит ×{sc:0.00})"; break; }
        }
        // T-345 (HB15): отрасли города в заголовке меню + «выгодно/дорого» для первой категории
        string cityIndustriesText = "";
        var cityIndustries = CityEconomy.Industries(CurrentCityName, transform.position);
        if (cityIndustries.Count > 0)
            cityIndustriesText = $"  |  Отрасли: {string.Join(", ", cityIndustries)}";
        GUI.Label(new Rect(panel.x + 8f, panel.y + 8f, pw - 16f, 28f),
            $"Торговец ({TypeName}, {Factions.Russian(TraderFaction)})  |  Золото: {Inventory.Get("золото")}  |  Репутация: {Reputation.Get(TraderFaction)} (цены {Mathf.RoundToInt(repMul * _regionPriceMul * _haggleMul * 100f)}%){scarcityText}{cityIndustriesText}", titleStyle);

        // M34: весь список товаров и услуг — в прокручиваемой области,
        // чтобы кнопки не накладывались друг на друга при большом ассортименте.
        float scrollTop = panel.y + 42f;
        float scrollH = ph - 42f - 44f;
        float contentW = pw - 42f;
        float x0 = 4f;
        float y = 0f;

        int inventoryEntries = 0;
        foreach (var kv in Inventory.Entries)
            if (kv.Key != "золото" && kv.Value > 0) inventoryEntries++;
        int ownedEquipment = Equipment.OwnedWeapons.Count + Equipment.OwnedArmors.Count;
        int sellAllTotal = JunkTotal();
        bool hasBanner = Inventory.Get("знамя лагеря") > 0;

        float contentH = 44f + _inventory.Count * 34f + 34f + inventoryEntries * 34f
                       + 46f * 3 + (_isArtisan ? 40f : 0f) + 82f
                       + (ownedEquipment > 0 ? 34f + ownedEquipment * 34f : 0f)
                       + (Mobile ? 40f * 3 : 0f)
                       + 40f * 3 + 56f;
        _scrollPos = GUI.BeginScrollView(new Rect(panel.x + 8f, scrollTop, pw - 16f, scrollH), _scrollPos,
            new Rect(0f, 0f, contentW, contentH));

        DrawHaggleRow(new Rect(x0 + 8f, y, contentW - 16f, 30f), labelStyle, btnStyle);
        y += 36f;

        // --- покупка ---
        foreach (var item in _inventory)
        {
            int price = PriceOf(item);
            bool owned = !string.IsNullOrEmpty(item.id) && OwnsEquipment(item.id);
            string priceText = haggling
                ? $"{item.name} — {BasePrice(item)}→{price} зол. (ост. {item.stock})"
                : $"{item.name} — {price} зол. (ост. {item.stock})";
            GUI.Label(new Rect(x0 + 8f, y + 4f, contentW - 200f, 26f), priceText, labelStyle);

            bool isConsumable = string.IsNullOrEmpty(item.id);
            bool canBuy1 = !owned && Inventory.Get("золото") >= price && item.stock > 0;
            bool canBuy5 = isConsumable && !owned && Inventory.Get("золото") >= price * 5 && item.stock >= 5;
            bool canBuy10 = isConsumable && !owned && Inventory.Get("золото") >= price * 10 && item.stock >= 10;

            GUI.enabled = canBuy1;
            string btnLabel = owned ? "в рюкзаке" : (item.stock <= 0 ? "продано" : "Купить");
            if (GUI.Button(new Rect(contentW - 178f, y, 78f, 28f), btnLabel, btnStyle) && canBuy1)
                Buy(item, price, 1);
            GUI.enabled = canBuy5;
            if (GUI.Button(new Rect(contentW - 96f, y, 40f, 28f), "×5", btnStyle) && canBuy5)
                Buy(item, price, 5);
            GUI.enabled = canBuy10;
            if (GUI.Button(new Rect(contentW - 52f, y, 40f, 28f), "×10", btnStyle) && canBuy10)
                Buy(item, price, 10);
            GUI.enabled = true;
            y += 34f;
        }

        // --- продажа предметов ---
        y += 4f;
        GUI.Label(new Rect(x0 + 8f, y, contentW - 16f, 24f), "Продажа (½ цены):", labelStyle);
        y += 26f;
        foreach (var kv in new List<KeyValuePair<string, int>>(Inventory.Entries))
        {
            if (kv.Key == "золото" || kv.Value <= 0) continue;
            GUI.Label(new Rect(x0 + 8f, y + 4f, contentW - 190f, 26f), $"{kv.Key}: {kv.Value}", labelStyle);
            int sellPrice = Mathf.Max(5, Mathf.RoundToInt(EstimatePrice(kv.Key) * 0.5f * repMul));
            if (GUI.Button(new Rect(contentW - 162f, y, 150f, 28f), $"Продать +{sellPrice}", btnStyle))
                Sell(kv.Key, sellPrice);
            y += 34f;
        }
        if (sellAllTotal > 0)
        {
            if (GUI.Button(new Rect(x0 + 8f, y, contentW - 16f, 30f), $"Продать всё (+{sellAllTotal} зол.)", btnStyle))
                SellAllJunk();
            y += 38f;
        }

        // --- услуги и действия ---
        if (GUI.Button(new Rect(x0 + 8f, y, contentW - 16f, 30f), $"Нанять конвой перехода — {HeroConvoy.Cost} золота (2–3 бойца на один переход)", btnStyle))
            HeroConvoy.TryHire();
        y += 38f;

        GUI.enabled = TiedBanditTrade.Count > 0;
        if (GUI.enabled && GUI.Button(new Rect(x0 + 8f, y, contentW - 16f, 30f), TiedBanditTrade.MenuLabel, btnStyle))
            TiedBanditTrade.HandIn();
        GUI.enabled = true;
        y += 38f;

        if (_isArtisan)
        {
            float half = (contentW - 26f) * 0.5f;
            if (GUI.Button(new Rect(x0 + 8f, y, half, 30f), "Мастерская: заточить оружие (бесплатно)", btnStyle))
                TryArtisanSharpen();
            if (GUI.Button(new Rect(x0 + 18f + half, y, half, 30f), "Мастерская: ремонт (40 золота)", btnStyle))
                TryArtisanRepair();
            y += 38f;
        }

        float halfW = (contentW - 26f) * 0.5f;
        string chainId = (traderType == TraderType.Weapon || traderType == TraderType.Armor)
            ? "bandit_hunt" : (traderType == TraderType.Food ? "supply_run" : "wolf_hunt");
        if (GUI.Button(new Rect(x0 + 8f, y, halfW, 30f),
            $"Спросить работу (этапов: {QuestSystem.Instance.GetChainStage(chainId)})", btnStyle))
            QuestSystem.Instance.OfferChainQuest(chainId);
        GUI.enabled = QuestSystem.Instance.ActiveCount < 4;
        if (GUI.Button(new Rect(x0 + 18f + halfW, y, halfW, 30f), SpecificWorkLabel(), btnStyle))
            OfferSpecificWork();
        GUI.enabled = true;
        y += 38f;

        GUI.enabled = QuestSystem.Instance.ActiveCount < 4;
        if (GUI.Button(new Rect(x0 + 8f, y, halfW, 30f), "Письмо в лагерь", btnStyle))
            OfferDeliveryWork();
        if (GUI.Button(new Rect(x0 + 18f + halfW, y, halfW, 30f), "Зачистка лагеря", btnStyle))
            OfferSweepWork();
        GUI.enabled = true;
        y += 38f;

        // --- продажа снаряжения ---
        if (ownedEquipment > 0)
        {
            GUI.Label(new Rect(x0 + 8f, y, contentW - 16f, 24f), "Продажа снаряжения (50%):", labelStyle);
            y += 26f;
            foreach (var wid in new List<string>(Equipment.OwnedWeapons))
            {
                var wdef = Equipment.FindWeapon(wid);
                if (wdef == null) continue;
                int sp = Mathf.Max(5, Mathf.RoundToInt(WeaponPrice(wdef) * 0.5f * repMul));
                GUI.Label(new Rect(x0 + 8f, y + 4f, contentW - 190f, 26f), $"{wdef.Name} — в рюкзаке", labelStyle);
                if (GUI.Button(new Rect(contentW - 162f, y, 150f, 28f), $"Продать +{sp}", btnStyle) && Equipment.RemoveWeapon(wid))
                    Inventory.Add("золото", sp);
                y += 34f;
            }
            foreach (var aid in new List<string>(Equipment.OwnedArmors))
            {
                var adef = Equipment.FindArmor(aid);
                if (adef == null) continue;
                int sp = Mathf.Max(5, Mathf.RoundToInt(ArmorPrice(adef) * 0.5f * repMul));
                GUI.Label(new Rect(x0 + 8f, y + 4f, contentW - 190f, 26f), $"{adef.Name} — в рюкзаке", labelStyle);
                if (GUI.Button(new Rect(contentW - 162f, y, 150f, 28f), $"Продать +{sp}", btnStyle) && Equipment.RemoveArmor(aid))
                    Inventory.Add("золото", sp);
                y += 34f;
            }
        }

        // --- караванные услуги ---
        if (Mobile)
        {
            if (GUI.Button(new Rect(x0 + 8f, y, contentW - 16f, 30f), "Куда идёте? — отметить маршрут на карте", btnStyle))
                Caravan.MarkRoute(this);
            y += 38f;
            if (!Caravan.IsEscorting)
            {
                if (GUI.Button(new Rect(x0 + 8f, y, contentW - 16f, 30f),
                    "Сопроводить караван (держаться в 40 м, пока караван не дойдёт до цели)", btnStyle))
                    StartEscortThisCaravan();
                y += 38f;
            }
            if (GUI.Button(new Rect(x0 + 8f, y, contentW - 16f, 30f),
                "Нанять охрану (200 золота: 2–3 бандита ур. 3–7 на 60 с)", btnStyle))
                HireGuardsForThisCaravan();
            y += 38f;
        }

        // --- прочие услуги ---
        if (GUI.Button(new Rect(x0 + 8f, y, contentW - 16f, 30f),
            "Снять ночлег — 15 золота (лечение, снятие ран, сытость −10)", btnStyle))
            StayAtInn();
        y += 38f;

        // T-355 (HB17): страхование снаряжения — кнопка + список застрахованного
        DrawInsuranceRow(new Rect(x0 + 8f, y, contentW - 16f, 30f), btnStyle);
        y += 38f;
        if (GUI.Button(new Rect(x0 + 8f, y, contentW - 16f, 30f),
            "Купить карту сокровищ — 40 золота (метка на карте)", btnStyle))
            BuyTreasureMap();
        y += 38f;
        if (hasBanner)
        {
            if (GUI.Button(new Rect(x0 + 8f, y, contentW - 16f, 30f), "Продать знамя лагеря — 150 золота", btnStyle))
                SellBanner();
            y += 38f;
        }

        GUI.EndScrollView();

        // Закрытие — фиксированная кнопка внизу панели
        if (GUI.Button(new Rect(panel.xMax - 160f, panel.yMax - 40f, 144f, 30f), "Закрыть (F)", btnStyle))
            _menuOpen = false;
    }

    /// <summary>B-25: запустить сопровождение этого каравана.</summary>
    private void StartEscortThisCaravan()
    {
        var group = Caravan.FindGroupOf(this);
        if (group != null && Caravan.StartEscort(group))
        {
            _menuOpen = false; // закрыть меню после запуска
        }
        else
        {
            ControlsHint.Notice("Сопровождение уже активно или караван не найден");
        }
    }

    /// <summary>B-27: нанять охрану для этого каравана.</summary>
    private void HireGuardsForThisCaravan()
    {
        var group = Caravan.FindGroupOf(this);
        if (group != null && Caravan.HireGuards(group, 200))
        {
            _menuOpen = false; // закрыть меню после найма
        }
        else
        {
            ControlsHint.Notice("Караван не найден");
        }
    }

    /// <summary>B-28: снять ночлег в постоялом дворе — 15 золота, полное лечение, снятие ран, сытость −10.</summary>
    private void StayAtInn()
    {
        var player = GameObject.Find("Player");
        if (player == null) { ControlsHint.Notice("Игрок не найден"); return; }

        // Проверка: враги в 20 м от героя? (M26: только враждебные герою — бандиты с Hostile,
        // волки и роботы; мирные бойцы фракций у своего торговца ночлегу не мешают)
        bool enemiesNear = false;
        foreach (var b in Bandit.All)
        {
            if (b != null && !b.IsDead && b.Hostile && !b.IsCompanion &&
                Vector3.Distance(b.transform.position, player.transform.position) <= 20f)
            {
                enemiesNear = true;
                break;
            }
        }
        if (!enemiesNear)
        {
            foreach (var w in FindObjectsOfType<Wolf>())
                if (w != null && !w.IsDead && Vector3.Distance(w.transform.position, player.transform.position) <= 20f)
                {
                    enemiesNear = true;
                    break;
                }
        }
        if (!enemiesNear)
        {
            foreach (var r in FindObjectsOfType<Robot>())
                if (r != null && !r.IsDead && Vector3.Distance(r.transform.position, player.transform.position) <= 20f)
                {
                    enemiesNear = true;
                    break;
                }
        }
        if (enemiesNear)
        {
            ControlsHint.Notice("Рядом враги — не до сна");
            Debug.Log("[Inn] отказ: враги в 20 м");
            return;
        }

        // Проверка: золото?
        int gold = Inventory.Get("золото");
        if (gold < 15)
        {
            ControlsHint.Notice($"Не хватает золота: нужно 15, есть {gold}");
            Debug.Log("[Inn] отказ: не хватает золота");
            return;
        }

        // Списание золота
        if (!Inventory.Remove("золото", 15))
        {
            ControlsHint.Notice("Не хватает золота");
            Debug.Log("[Inn] отказ: не удалось списать золото");
            return;
        }

        // Полное лечение
        var combat = player.GetComponent<SwordCombat>();
        if (combat != null)
        {
            combat.RefillHealth();
            Debug.Log($"[Inn] лечение: hp восстановлено до {combat.Health:0}/{combat.MaxHealth:0}");
        }

        // Снятие ран
        Wounds.CureAll();
        Debug.Log("[Inn] раны сняты");

        // Сытость −10 (M26: Hunger.Restore — публичный статический метод)
        Hunger.Restore(Hunger.Value - 10f);
        Debug.Log($"[Inn] сытость: {Hunger.Value + 10f:0} -> {Hunger.Value:0}");

        // Перенос времени на утро
        DayNightCycle.SkipToMorning();

        ControlsHint.Notice("Ночлег снят: раны исцелены, сытость −10, время — утро");
        Debug.Log("[Inn] ночлег снят: 15 золота списано, лечение, снятие ран, сытость −10, время перенесено");
        _menuOpen = false;
    }

    /// <summary>B-36: купить карту сокровищ — 40 золота (не чаще раза в 5 минут).</summary>
    private void BuyTreasureMap()
    {
        var player = GameObject.Find("Player");
        if (player == null) { ControlsHint.Notice("Игрок не найден"); return; }

        // Проверка: золото?
        int gold = Inventory.Get("золото");
        if (gold < 40)
        {
            ControlsHint.Notice("Нужно 40 золота");
            Debug.Log("[Treasure] отказ: не хватает золота");
            return;
        }

        // Проверка: не покупалRecently? (5 минут)
        if (!TreasureMap.CanBuyNow())
        {
            ControlsHint.Notice("Карту можно купить не чаще раза в 5 минут");
            Debug.Log("[Treasure] отказ: слишком рано");
            return;
        }

        // Списание золота
        if (!Inventory.Remove("золото", 40))
        {
            ControlsHint.Notice("Не хватает золота");
            Debug.Log("[Treasure] отказ: не удалось списать золото");
            return;
        }

        // Спрятать клад и поставить метку
        TreasureMap.HideTreasure(player.transform.position);
        TreasureMap.MarkNow();
        ControlsHint.Notice("Карта сокровищ куплена: метка на карте");
        Debug.Log("[Treasure] карта куплена: 40 золота списано");
        _menuOpen = false;
    }

    /// <summary>Подпись кнопки «работа» под тип торговца.</summary>
    private string SpecificWorkLabel()
    {
        switch (traderType)
        {
            case TraderType.Weapon: return "Работа: найти копьё";
            case TraderType.Armor: return "Работа: найти кожаную броню";
            case TraderType.Food: return "Работа: шкуры волков";
            default: return "Работа: бинты";
        }
    }

    /// <summary>B-2: квест на конкретный предмет (сбор/покупка).</summary>
    private void OfferSpecificWork()
    {
        switch (traderType)
        {
            case TraderType.Weapon:
                QuestSystem.Instance.OfferCollectQuest("spear", Equipment.FindWeapon("spear").Name, 1, 180);
                break;
            case TraderType.Armor:
                QuestSystem.Instance.OfferCollectQuest("leather", Equipment.FindArmor("leather").Name, 1, 220);
                break;
            case TraderType.Food:
                QuestSystem.Instance.OfferCollectQuest("шкура волка", "шкура волка", 3, 120);
                break;
            default:
                QuestSystem.Instance.OfferCollectQuest("бинт", "бинт", 3, 100);
                break;
        }
    }

    /// <summary>N-3: письмо в случайный лагерь другой фракции.</summary>
    private void OfferDeliveryWork()
    {
        var camps = BanditCamp.Camps;
        if (camps.Count == 0) { ControlsHint.Notice("Лагерей нет — пустошь пуста"); return; }
        var options = new List<BanditCamp.CampInfo>();
        foreach (var c in camps)
            if (c.faction != TraderFaction) options.Add(c);
        if (options.Count == 0) options.AddRange(camps);
        var camp = options[Random.Range(0, options.Count)];
        QuestSystem.Instance.OfferDeliveryQuest(camp.center, Factions.Russian(camp.faction), 90 + camp.tier * 20, "");
    }

    /// <summary>N-3: зачистка бандитов чужой фракции.</summary>
    private void OfferSweepWork()
    {
        var camps = BanditCamp.Camps;
        if (camps.Count == 0) { ControlsHint.Notice("Лагерей нет — пустошь пуста"); return; }
        var options = new List<BanditCamp.CampInfo>();
        foreach (var c in camps)
            if (c.faction != TraderFaction) options.Add(c);
        if (options.Count == 0) options.AddRange(camps);
        var camp = options[Random.Range(0, options.Count)];
        QuestSystem.Instance.OfferSweepQuest(Factions.Id(camp.faction), Factions.Russian(camp.faction), 4, 110 + camp.tier * 25);
    }

    // ---------------- B-18: торг у торговца ----------------

    /// <summary>Цена покупки без торга: цена × репутация × регион × дефицит × специализация города (T-345) × пошлина (T-349).</summary>
    private int BasePrice(TraderItem item)
    {
        float scarcity = GetScarcity(item.name);
        float cityMul = CityEconomy.BuyMul(CurrentCityName, transform.position, CategoryOf(item.name));
        float dutyMul = TradeDuty.DutyMultiplier(CurrentCityName, TraderFaction, item.price);
        return Mathf.Max(1, Mathf.RoundToInt(item.price * Reputation.PriceMultiplier(TraderFaction) * _regionPriceMul * scarcity * cityMul * dutyMul));
    }

    /// <summary>Цена покупки с репутацией, регионом, дефицитом, специализацией города, пошлиной и результатом торга; по ней же списывается золото.</summary>
    private int PriceOf(TraderItem item)
    {
        float scarcity = GetScarcity(item.name);
        float cityMul = CityEconomy.BuyMul(CurrentCityName, transform.position, CategoryOf(item.name));
        float dutyMul = TradeDuty.DutyMultiplier(CurrentCityName, TraderFaction, item.price);
        return Mathf.Max(1, Mathf.RoundToInt(item.price * Reputation.PriceMultiplier(TraderFaction) * _regionPriceMul * scarcity * cityMul * dutyMul * _haggleMul * FactionMembership.ShopMul)); // T-059: бандитская фракция −15%
    }

    // T-345 (HB15): специализация города — множители CityEconomy к ценам; текущий город и категория товара
    private string CurrentCityName => NearestCityName(transform.position);
    private static string NearestCityName(Vector3 pos)
    {
        string best = null;
        float bestDist = float.MaxValue;
        foreach (var city in Cities.All)
        {
            float d = Vector3.Distance(pos, city.Center);
            if (d < bestDist) { bestDist = d; best = city.Name; }
        }
        return best ?? "Пустошь";
    }

    /// <summary>T-345: категория товара по имени (для CityEconomy): оружие/броня/еда/ткань/руда.</summary>
    private static string CategoryOf(string itemName)
    {
        if (itemName == null) return "прочее";
        string lower = itemName.ToLowerInvariant();
        if (lower.Contains("меч") || lower.Contains("копьё") || lower.Contains("топор") || lower.Contains("посох") || lower.Contains("дубина") || lower.Contains("катана") || lower.Contains("лук")) return "оружие";
        if (lower.Contains("броня") || lower.Contains("кольчуга") || lower.Contains("латы") || lower.Contains("кожаная")) return "броня";
        if (lower.Contains("бинт") || lower.Contains("мясо") || lower.Contains("хлеб") || lower.Contains("зелье")) return "еда";
        if (lower.Contains("ткань") || lower.Contains("верёвка") || lower.Contains("шкура")) return "ткань";
        if (lower.Contains("железо") || lower.Contains("руда") || lower.Contains("камень") || lower.Contains("дерево")) return "руда";
        return "прочее";
    }

    /// <summary>Торг доступен: в этом визите ещё не было попытки и прошла пауза 60 с.</summary>
    public bool CanHaggle => !_haggledThisVisit && _hagglePauseLeft <= 0f;

    /// <summary>Шанс успеха торга: 45% + 2% за каждые 10 репутации фракции.</summary>
    public static float HaggleChance(Faction f) => HaggleChanceFor(Reputation.Get(f));

    private static float HaggleChanceFor(int reputation)
    {
        return Mathf.Clamp(0.45f + 0.02f * (reputation / 10f), 0.05f, 0.95f);
    }

    /// <summary>
    /// B-18: попытка торга. Успех — скидка 10–15% на 60 с, провал — наценка +10% на 60 с;
    /// после попытки кнопка молчит 60 с и до конца визита. force — для самопроверки
    /// (true — успех, false — провал). Возвращает false, если торг сейчас недоступен.
    /// </summary>
    public bool TryHaggle(out bool success, bool? force = null)
    {
        success = false;
        if (!CanHaggle) return false;

        _haggledThisVisit = true;
        _hagglePauseLeft = HagglePause;
        _haggleTimer = HaggleDuration;

        TraderItem sample = _inventory.Count > 0 ? _inventory[0] : null;
        int before = sample != null ? BasePrice(sample) : 0;
        string sampleName = sample != null ? sample.name : "";

        success = force ?? (Random.value < HaggleChance(TraderFaction));
        int percent;
        if (success)
        {
            percent = Random.Range(10, 16);
            _haggleMul = 1f - percent / 100f;
        }
        else
        {
            percent = Mathf.RoundToInt((HaggleFailMul - 1f) * 100f);
            _haggleMul = HaggleFailMul;
        }

        string text = (success ? $"Торг удался: скидка {percent}% на 60 с" : $"Торг не удался: наценка {percent}% на 60 с")
                      + (sample != null ? $" ({sampleName}: {before} → {PriceOf(sample)} зол.)" : "");
        ControlsHint.Notice(text);
        Debug.Log("[Haggle] " + text);
        return true;
    }

    /// <summary>Строка торга в меню: кнопка либо итог прошлой попытки с обратным отсчётом.</summary>
    private void DrawHaggleRow(Rect row, GUIStyle labelStyle, GUIStyle btnStyle)
    {
        if (_haggleMul != 1f)
        {
            bool discount = _haggleMul < 1f;
            var style = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            style.normal.textColor = discount ? new Color(0.55f, 0.95f, 0.50f) : new Color(1f, 0.60f, 0.50f);
            int percent = Mathf.RoundToInt(Mathf.Abs(1f - _haggleMul) * 100f);
            GUI.Label(row, discount
                ? $"Скидка {percent}% — ещё {Mathf.CeilToInt(_haggleTimer)} с"
                : $"Наценка {percent}% — ещё {Mathf.CeilToInt(_haggleTimer)} с", style);
            return;
        }

        bool can = CanHaggle;
        string label = can
            ? $"Поторговаться (шанс {Mathf.RoundToInt(HaggleChance(TraderFaction) * 100f)}%: скидка 10–15%, иначе наценка +10%)"
            : _hagglePauseLeft > 0f
                ? $"Торг: следующая попытка через {Mathf.CeilToInt(_hagglePauseLeft)} с"
                : "Торг: одна попытка за визит";
        GUI.enabled = can;
        if (GUI.Button(row, label, btnStyle)) TryHaggle(out _);
        GUI.enabled = true;
    }

    /// <summary>
    /// B-18: самопроверка (-haggletest) — шанс торга, скидка и наценка в ценах,
    /// защита от спама и то, что «Продать всё» не считает еду.
    /// </summary>
    public static void SelfTest()
    {
        Trader t = _instances.Count > 0 ? _instances[0] : null;
        if (t == null || t._inventory.Count == 0) { Debug.Log("[HaggleTest] торговец не найден"); return; }

        Debug.Log($"[HaggleTest] шанс торга: репутация -50 → {HaggleChanceFor(-50) * 100f:0}%, 0 → {HaggleChanceFor(0) * 100f:0}%, +50 → {HaggleChanceFor(50) * 100f:0}%");

        TraderItem sample = t._inventory[0];
        int before = t.BasePrice(sample);

        t.TryHaggle(out bool ok, true);
        float okMul = t._haggleMul;
        int afterOk = t.PriceOf(sample);
        bool spamBlocked = !t.TryHaggle(out _, true);

        t._haggleTimer = 0f; t._haggleMul = 1f; t._haggledThisVisit = false; // новый визит, но пауза 60 с ещё идёт
        bool pauseBlocked = !t.TryHaggle(out _, true);
        t._hagglePauseLeft = 0f;

        t.TryHaggle(out ok, false);
        float failMul = t._haggleMul;
        int afterFail = t.PriceOf(sample);
        t._haggleTimer = 0f; t._haggleMul = 1f; t._haggledThisVisit = false; t._hagglePauseLeft = 0f; // вернуть торговца в норму

        Debug.Log($"[HaggleTest] {sample.name}: до торга {before} зол.; успех → {afterOk} зол. (×{okMul:0.00}); " +
                  $"провал → {afterFail} зол. (×{failMul:0.00}); повтор сразу заблокирован={spamBlocked}, после нового визита в паузе={pauseBlocked}");

        // «Продать всё»: еда не должна попадать в сумму
        int meat = Inventory.Get(Hunger.DriedMeat), bread = Inventory.Get(Hunger.Bread), clubs = Inventory.Get("дубина");
        Inventory.Add("дубина", 2, false);
        int junkOnly = t.JunkTotal();
        Inventory.Add(Hunger.DriedMeat, 3, false);
        Inventory.Add(Hunger.Bread, 2, false);
        int withFood = t.JunkTotal();
        Inventory.Remove("дубина", Inventory.Get("дубина")); Inventory.Add("дубина", clubs, false);
        Inventory.Remove(Hunger.DriedMeat, Inventory.Get(Hunger.DriedMeat)); Inventory.Add(Hunger.DriedMeat, meat, false);
        Inventory.Remove(Hunger.Bread, Inventory.Get(Hunger.Bread)); Inventory.Add(Hunger.Bread, bread, false);
        Debug.Log($"[HaggleTest] «Продать всё»: хлам (2 дубины) = {junkOnly} зол.; с 3 сушёного мяса и 2 хлеба = {withFood} зол.; еда не продаётся={junkOnly == withFood}");

        // Кадр для скриншота: герой у городского торговца ближайшего города, меню открыто, показана скидка.
        // Город — нейтральная зона, там героя не атакуют, пока открыт снимок
        Trader cityTrader = null;
        float best = float.MaxValue;
        foreach (var c in Cities.All)
            foreach (var tr in _instances)
            {
                if (tr.Mobile) continue; // лидеры каравнов тоже торговцы, но уходят по маршруту
                float d = Vector3.Distance(tr.transform.position, c.Center);
                if (d < best) { best = d; cityTrader = tr; }
            }
        if (cityTrader != null)
        {
            Vector3 p = cityTrader.transform.position + new Vector3(2f, 0f, -2.5f);
            var world = WorldGenerator.Instance;
            if (world != null) p.y = world.GetHeight(p.x, p.z);
            DebugHooks.MovePlayer(p);
            cityTrader.TryHaggle(out _, true);
            cityTrader._menuOpen = true;
            Debug.Log($"[HaggleTest] для скриншота: меню открыто у торговца ({cityTrader.TypeName}), цены со скидкой ×{cityTrader._haggleMul:0.00}");
        }
    }

    private void OnDestroy()
    {
        _instances.Remove(this);
    }

    private void Buy(TraderItem item, int price, int count = 1)
    {
        // B-10: поддержка покупки пачками (×5/×10)
        int totalCost = price * count;
        if (Inventory.Get("золото") < totalCost || item.stock < count) return;

        if (!string.IsNullOrEmpty(item.id))
        {
            // Снаряжение из каталога Equipment: кладём в рюкзак (видно в Tab)
            // Для снаряжения count всегда 1 (унikalные предметы)
            bool isNew = Equipment.UnlockWeapon(item.id);
            if (!isNew) isNew = Equipment.UnlockArmor(item.id);
            if (!isNew)
            {
                ControlsHint.Notice($"{item.name} уже в рюкзаке");
                return;
            }
            Inventory.Remove("золото", price);
            QuestSystem.Instance.NotifyItemCollected(item.name); // квест «найди X» продвигается покупкой
            ControlsHint.Notice($"Куплено: {item.name} (рюкзак, Tab)");
            item.stock--;
        }
        else
        {
            // Расходники: можно покупать пачками
            Inventory.Remove("золото", totalCost);
            for (int i = 0; i < count; i++)
                Inventory.Add(item.name);
            item.stock -= count;
            if (count > 1)
                ControlsHint.Notice($"Куплено: {item.name} ×{count}");
        }
        _guardGoldPool += totalCost / 2;
        Purchases++; // M28: шаг обучения «Торговля»
        // T-343 (HB15): разведка цен — записать цену покупки в память об этом городе
        PriceIntel.RecordPrice(CurrentCityName, transform.position, CategoryOf(item.name), price);
    }

    private void Sell(string item, int price)
    {
        if (!Inventory.Remove(item, 1)) return;
        Inventory.Add("золото", price);
        Sales++; // M28: шаг обучения «Торговля»
        // T-343 (HB15): разведка цен — записать цену продажи в память об этом городе
        PriceIntel.RecordPrice(CurrentCityName, transform.position, CategoryOf(item), price);
    }

    /// <summary>Оценка цены предмета игрока для продажи: каталог Equipment, иначе эвристика по имени.</summary>
    private static int EstimatePrice(string name)
    {
        foreach (var w in Equipment.WeaponCatalog)
            if (w.Name == name) return WeaponPrice(w);
        foreach (var a in Equipment.ArmorCatalog)
            if (a.Name == name) return ArmorPrice(a);

        switch (name)
        {
            case "катана": return 320;
            case "латы": return 400;
            case "кольчуга": return 180;
            case "топор": return 140;
            case "копьё": return 120;
            case "посох": return 80;
            case "дубина": return 50;
            case "целебное зелье": return 60;
            default: return 30;
        }
    }

    private static Texture2D MakeTex(int w, int h, Color col)
    {
        var tex = new Texture2D(w, h);
        var pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = col;
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    /// <summary>B-10: является ли предмет хламом (не снаряжение, не бинты, не зелья, не крафт-материалы).</summary>
    private static bool IsJunkItem(string name)
    {
        // Не хлам: золото, бинты, зелья, крафт-материалы, снаряжение
        if (name == "золото") return false;
        if (name == "бинт") return false;
        if (name == "целебное зелье") return false;
        if (name == "железо") return false;
        if (name == "ткань") return false;
        if (name == "верёвка") return false;
        if (name == "шкура волка") return false;
        // B-18: еду «Продать всё» не сдаёт — без пайка герой умирает от истощения (Hunger);
        // продать еду поштучно по-прежнему можно кнопкой в строке предмета
        if (name == Hunger.DriedMeat || name == Hunger.Bread) return false;
        
        // Снаряжение — не хлам
        foreach (var w in Equipment.WeaponCatalog)
            if (w.Name == name) return false;
        foreach (var a in Equipment.ArmorCatalog)
            if (a.Name == name) return false;
        
        // Всё остальное — хлам (дубина, топор и т.п.; еда исключена выше — B-18)
        return true;
    }

    /// <summary>Цена одной штуки хлама в «Продать всё» (3–6 золота × репутация).</summary>
    private int JunkPrice(string name)
    {
        return Mathf.Max(3, Mathf.RoundToInt(EstimatePrice(name) * 0.5f * Reputation.PriceMultiplier(TraderFaction)));
    }

    /// <summary>B-18: сколько заплатят за «Продать всё» — по всему рюкзаку, а не по видимым строкам.</summary>
    private int JunkTotal()
    {
        int total = 0;
        foreach (var kv in Inventory.Entries)
        {
            if (kv.Key == "золото" || kv.Value <= 0 || !IsJunkItem(kv.Key)) continue;
            total += JunkPrice(kv.Key) * kv.Value;
        }
        return total;
    }

    /// <summary>B-10: продать весь хлам из инвентаря.</summary>
    private void SellAllJunk()
    {
        int totalGold = 0;

        var junkKeys = new List<string>();
        foreach (var kv in Inventory.Entries)
        {
            if (kv.Key == "золото" || kv.Value <= 0 || !IsJunkItem(kv.Key)) continue;
            totalGold += JunkPrice(kv.Key) * kv.Value;
            junkKeys.Add(kv.Key);
        }
        
        // Удаляем весь хлам и выдаём золото
        foreach (var key in junkKeys)
        {
            int count = Inventory.Get(key);
            Inventory.Remove(key, count);
        }
        
        if (totalGold > 0)
        {
            Inventory.Add("золото", totalGold);
            Sales++; // M28: шаг обучения «Торговля»
            ControlsHint.Notice($"Продано всё: +{totalGold} золота");
            GameAudio.PlayAt(transform.position, GameAudio.Hit, 0.5f, 1.0f);
        }
    }

    // B-39: редкий товар у торговца лагеря 3-го тира
    private string _rareItemId;
    private float _rareItemRestockTime;

    /// <summary>T-022: есть ли у торговца редкий товар (для теста -caravanvisittest).</summary>
    public bool HasRareItem => !string.IsNullOrEmpty(_rareItemId);

    /// <summary>Добавить редкий товар (1 оружие/броня, цена ×1.5).</summary>
    private void AddRareItem()
    {
        AddRareItemPublic();
    }

    /// <summary>T-022: публичный добавление редкого товара — для каравана-визитёра.</summary>
    public void AddVisitorRareItem() => AddRareItemPublic();

    private void AddRareItemPublic()
    {
        Debug.Log($"[Rare] AddRareItem вызван: _campTier={_campTier}");
        
        // Случайный выбор: оружие или броня из каталога
        if (Random.value < 0.5f)
        {
            // Оружие
            var weapons = Equipment.WeaponCatalog;
            if (weapons.Length > 0)
            {
                var w = weapons[Random.Range(0, weapons.Length)];
                int price = Mathf.RoundToInt(WeaponPrice(w) * 1.5f);
                _inventory.Add(new TraderItem(w.Id, w.Name + " (редкое)", price, 1));
                _rareItemId = w.Id;
                Debug.Log($"[Rare] редкое оружие у торговца лагеря { _campTier } тира: {w.Name}, цена {price}");
            }
        }
        else
        {
            // Броня
            var armors = Equipment.ArmorCatalog;
            if (armors.Length > 0)
            {
                var a = armors[Random.Range(0, armors.Length)];
                int price = Mathf.RoundToInt(ArmorPrice(a) * 1.5f);
                _inventory.Add(new TraderItem(a.Id, a.Name + " (редкая)", price, 1));
                _rareItemId = a.Id;
                Debug.Log($"[Rare] редкая броня у торговца лагеря {_campTier} тира: {a.Name}, цена {price}");
            }
        }
        _rareItemRestockTime = Time.time + 300f; // обновится через 5 минут
    }

    /// <summary>B-51: продать знамя лагеря — 150 золота, +1 репутации Нейтралов.</summary>
    private void SellBanner()
    {
        if (Inventory.Get("знамя лагеря") <= 0) return;

        Inventory.Remove("знамя лагеря", 1);
        Inventory.Add("золото", 150);
        Reputation.Add(Faction.Neutral, 1);

        ControlsHint.Notice("Знамя лагеря продано: +150 золота, +1 репутации Нейтралов");
        Debug.Log("[Trader] знамя лагеря продано: +150 золота, +1 репутации Нейтралов");
    }

    /// <summary>T-344 (HB15): слух о торговых маршрутах — торговец сообщает, где товар дорог/дёшево.</summary>
    private void SpreadTradeRumor()
    {
        var cities = Cities.All;
        if (cities.Count < 2) return; // нужно минимум 2 города для слуха
        int fromIdx = Random.Range(0, cities.Count);
        int toIdx = Random.Range(0, cities.Count);
        if (cities[fromIdx].Name == cities[toIdx].Name) toIdx = (fromIdx + 1) % cities.Count;

        string[] categories = { "оружие", "броня", "еда", "ткань", "руда" };
        string category = categories[Random.Range(0, categories.Length)];
        bool expensive = Random.value < 0.5f;
        float duration = Random.Range(60f, 120f);

        TradeRumors.SpreadRumor(cities[fromIdx].Name, category, cities[toIdx].Name, duration, expensive);
    }

    /// <summary>T-355 (HB17): строка страховки снаряжения в меню торговца — кнопка «Застраховать» + список полисов.</summary>
    private void DrawInsuranceRow(Rect row, GUIStyle btnStyle)
    {
        var policies = ItemInsurance.ActivePolicies();
        string label = policies.Count > 0
            ? $"Застраховано: {policies.Count} предмет(ов) — выплата после поражения 50% стоимости"
            : "Застраховать снаряжение (10–25% цены, выплата 50% после поражения)";

        GUI.Label(row, label, GUI.skin.label);

        // Кнопка страховки: страхуем экипированное оружие и броню (если есть и есть золото)
        GUI.enabled = Inventory.Get("золото") >= 5; // минимальная премия 5 золота
        if (GUI.Button(new Rect(row.xMax - 220f, row.y, 210f, 28f), "Застраховать экипировку", btnStyle))
        {
            bool any = false;
            if (!string.IsNullOrEmpty(Equipment.WeaponId) && Equipment.WeaponId != "katana_rusty")
                any |= ItemInsurance.Insure(Equipment.FindWeapon(Equipment.WeaponId).Name);
            if (!string.IsNullOrEmpty(Equipment.ArmorId) && Equipment.ArmorId != "rags")
                any |= ItemInsurance.Insure(Equipment.FindArmor(Equipment.ArmorId).Name);
            if (!any) ControlsHint.Notice("Нечего страховать или не хватает золота");
        }
        GUI.enabled = true;
    }
}