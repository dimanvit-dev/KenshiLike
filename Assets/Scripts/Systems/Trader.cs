using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Нейтральные торговцы в стиле Kenshi: сидят при лагерях, торгуют за золото.
/// F рядом с торговцем — меню покупки/продажи; оттуда же можно взять поручение (квест).
/// Охрана торговца — нейтральный NPC: не атакует игрока.
/// </summary>
public class Trader : MonoBehaviour
{
    public enum TraderType { General, Weapon, Armor, Food }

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

    private class TraderItem
    {
        public string name;
        public int price;
        public int stock;
        public TraderItem(string n, int p, int s) { name = n; price = p; stock = s; }
    }

    private readonly List<TraderItem> _inventory = new List<TraderItem>();
    private int _guardGoldPool = 400; // золото торговца на выкуп товаров у игрока

    private Bandit _guard;
    private Transform _player;
    private bool _menuOpen;
    private bool _guardsTurnedHostile;

    private void Awake()
    {
        SetupInventory();
        SpawnGuard();
    }

    private void SetupInventory()
    {
        _inventory.Clear();
        switch (traderType)
        {
            case TraderType.Weapon:
                _inventory.Add(new TraderItem("дубина", 50, 5));
                _inventory.Add(new TraderItem("посох", 80, 3));
                _inventory.Add(new TraderItem("топор", 140, 3));
                _inventory.Add(new TraderItem("копьё", 120, 3));
                _inventory.Add(new TraderItem("катана", 320, 1));
                break;
            case TraderType.Armor:
                _inventory.Add(new TraderItem("кожаная броня", 100, 5));
                _inventory.Add(new TraderItem("кольчуга", 180, 3));
                _inventory.Add(new TraderItem("латы", 400, 1));
                _inventory.Add(new TraderItem("шлем", 90, 4));
                break;
            case TraderType.Food:
                _inventory.Add(new TraderItem("сушёное мясо", 20, 20));
                _inventory.Add(new TraderItem("хлеб", 10, 30));
                _inventory.Add(new TraderItem("целебное зелье", 60, 10));
                break;
            default:
                _inventory.Add(new TraderItem("верёвка", 30, 10));
                _inventory.Add(new TraderItem("факел", 15, 15));
                _inventory.Add(new TraderItem("аптечка", 45, 8));
                _inventory.Add(new TraderItem("целебное зелье", 60, 5));
                break;
        }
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
        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
        }
        if (_player != null)
        {
            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist < 4f && Input.GetKeyDown(KeyCode.F))
                _menuOpen = !_menuOpen;
            if (dist > 8f) _menuOpen = false;
        }

        // Репутация Нейтралов запала — охрана становится враждебной (как в Kenshi)
        if (!_guardsTurnedHostile && Reputation.GuardsHostile && _guard != null && !_guard.IsDead)
        {
            _guardsTurnedHostile = true;
            _guard.SetHostile(true);
            ControlsHint.Notice("Ваша репутация запала — охрана торговцев враждебна!");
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

    private void OnGUI()
    {
        if (!_menuOpen) return;

        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20, alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold
        };
        titleStyle.normal.textColor = Color.white;

        var labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        labelStyle.normal.textColor = new Color(0.92f, 0.92f, 0.92f);

        var btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 14 };

        float pw = 460f;
        float rows = _inventory.Count + 6f;
        float ph = Mathf.Min(90f + rows * 34f, Screen.height - 100f);
        var panel = new Rect(Screen.width * 0.5f - pw * 0.5f, Screen.height * 0.5f - ph * 0.5f, pw, ph);

        var dim = new GUIStyle();
        dim.normal.background = MakeTex(1, 1, new Color(0f, 0f, 0f, 0.78f));
        GUI.Box(panel, "", dim);

        float repMul = Reputation.PriceMultiplier(TraderFaction);
        GUI.Label(new Rect(panel.x, panel.y + 8f, pw, 28f),
            $"Торговец ({TypeName}, {Factions.Russian(TraderFaction)})   |   Золото: {Inventory.Get("золото")}   |   Репутация: {Reputation.Get(TraderFaction)} (цены {Mathf.RoundToInt(repMul * 100f)}%)", titleStyle);

        float y = panel.y + 44f;
        foreach (var item in _inventory)
        {
            int price = Mathf.RoundToInt(item.price * repMul);
            GUI.Label(new Rect(panel.x + 16f, y + 4f, 250f, 26f),
                $"{item.name} — {price} зол. (ост. {item.stock})", labelStyle);
            bool canBuy = Inventory.Get("золото") >= price && item.stock > 0;
            GUI.enabled = canBuy;
            if (GUI.Button(new Rect(panel.x + 300f, y, 130f, 30f), "Купить", btnStyle) && canBuy)
                Buy(item, price);
            GUI.enabled = true;
            y += 34f;
        }

        // Продажа своих предметов по половине цены
        y += 8f;
        GUI.Label(new Rect(panel.x + 16f, y, pw - 32f, 24f), "Продажа (½ цены):", labelStyle);
        y += 28f;
        int shown = 0;
        foreach (var kv in new List<KeyValuePair<string, int>>(Inventory.Entries))
        {
            if (kv.Key == "золото" || kv.Value <= 0) continue;
            GUI.Label(new Rect(panel.x + 16f, y + 4f, 250f, 26f), $"{kv.Key}: {kv.Value}", labelStyle);
            int sellPrice = Mathf.Max(5, Mathf.RoundToInt(EstimatePrice(kv.Key) * 0.5f * repMul));
            if (GUI.Button(new Rect(panel.x + 300f, y, 130f, 30f), $"Продать +{sellPrice}", btnStyle))
                Sell(kv.Key, sellPrice);
            y += 34f;
            if (++shown >= 5 || y > panel.yMax - 80f) break;
        }

        // Цепочное поручение (этапы нарастают, как работа за торговца в Kenshi)
        string chainId = (traderType == TraderType.Weapon || traderType == TraderType.Armor)
            ? "bandit_hunt" : (traderType == TraderType.Food ? "supply_run" : "wolf_hunt");
        if (GUI.Button(new Rect(panel.x + 16f, panel.yMax - 44f, 260f, 32f),
            $"Спросить работу (выполнено этапов: {QuestSystem.Instance.GetChainStage(chainId)})", btnStyle))
            QuestSystem.Instance.OfferChainQuest(chainId);

        if (GUI.Button(new Rect(panel.xMax - 150f, panel.yMax - 44f, 130f, 32f), "Закрыть (F)", btnStyle))
            _menuOpen = false;
    }

    private void Buy(TraderItem item, int price)
    {
        if (Inventory.Get("золото") < price || item.stock <= 0) return;
        Inventory.Remove("золото", price);
        Inventory.Add(item.name);
        item.stock--;
        _guardGoldPool += price / 2;
    }

    private void Sell(string item, int price)
    {
        if (!Inventory.Remove(item, 1)) return;
        Inventory.Add("золото", price);
    }

    /// <summary>Оценка цены предмета игрока для продажи (эвристика по названию).</summary>
    private static int EstimatePrice(string name)
    {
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
}