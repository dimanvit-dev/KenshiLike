using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Нейтральные фракции и торговцы в стиле Kenshi.
/// Торговец: сидит в своём лагере, продаёт товары за золото, покупает у игрока.
/// Нейтральная фракция: не атакует игрока, может давать квесты.
/// </summary>
public class Trader : MonoBehaviour
{
    public enum TraderType { General, Weapon, Armor, Food }

    [Header("Торговец")]
    [SerializeField] private TraderType traderType = TraderType.General;
    [SerializeField] private List<TraderItem> inventory = new List<TraderItem>();
    [SerializeField] private int gold = 500; // золото торговца для покупок у игрока

    [System.Serializable]
    public class TraderItem
    {
        public string name;
        public int price;
        public int stock = 10;
    }

    private Bandit _guard; // охрана торговца (нейтральный бандит)
    private Transform _player;

    private void Awake()
    {
        SetupInventory();
        SpawnGuard();
    }

    private void SetupInventory()
    {
        inventory.Clear();
        switch (traderType)
        {
            case TraderType.Weapon:
                inventory.Add(new TraderItem { name = "Дубина", price = 50, stock = 5 });
                inventory.Add(new TraderItem { name = "Посох", price = 80, stock = 3 });
                inventory.Add(new TraderItem { name = "Катана", price = 200, stock = 1 });
                break;
            case TraderType.Armor:
                inventory.Add(new TraderItem { name = "Кожаная броня", price = 100, stock = 5 });
                inventory.Add(new TraderItem { name = "Кольчуга", price = 150, stock = 3 });
                inventory.Add(new TraderItem { name = "Латы", price = 300, stock = 1 });
                break;
            case TraderType.Food:
                inventory.Add(new TraderItem { name = "Сушёное мясо", price = 20, stock = 20 });
                inventory.Add(new TraderItem { name = "Хлеб", price = 10, stock = 30 });
                inventory.Add(new TraderItem { name = "Целебное зелье", price = 50, stock = 10 });
                break;
            default:
                inventory.Add(new TraderItem { name = "Верёвка", price = 30, stock = 10 });
                inventory.Add(new TraderItem { name = "Факел", price = 15, stock = 15 });
                inventory.Add(new TraderItem { name = "Аптечка", price = 40, stock = 8 });
                break;
        }
    }

    private void SpawnGuard()
    {
        // Нейтральный бандит-охранник (не атакует игрока)
        var guard = new GameObject("TraderGuard");
        guard.transform.position = transform.position + new Vector3(2f, 0f, 0f);
        var bandit = guard.AddComponent<Bandit>();
        bandit.SetFaction(Faction.Neutral);
        bandit.SetHostile(false);
        _guard = bandit;
    }

    private void Update()
    {
        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
        }

        // Если игрок рядом — показать меню торговли
        if (_player != null)
        {
            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist < 3f && Input.GetKeyDown(KeyCode.F))
            {
                OpenTradeMenu();
            }
        }
    }

    private void OpenTradeMenu()
    {
        //TODO: UI меню торговли
        ControlsHint.Notice("Торговец: F — открыть меню (в разработке)");
    }

    private void OnGUI()
    {
        // Простой UI: показать название торговца и товар
        var player = GameObject.Find("Player");
        if (player == null) return;
        float dist = Vector3.Distance(transform.position, player.transform.position);
        if (dist > 5f) return;

        var style = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.UpperLeft };
        style.normal.textColor = Color.white;

        string typeName = GetTypeName(traderType);
        GUI.Label(new Rect(10f, 100f, 300f, 30f), $"Торговец: {typeName}", style);
        GUI.Label(new Rect(10f, 130f, 300f, 30f), $"Золото: {gold}", style);

        int y = 160f;
        foreach (var item in inventory)
        {
            if (item.stock > 0)
            {
                GUI.Label(new Rect(10f, y, 300f, 25f), $"{item.name}: {item.price} зол. ({item.stock} шт.)", style);
                y += 25f;
            }
        }
    }

    private string GetTypeName(TraderType type)
    {
        switch (type)
        {
            case TraderType.Weapon: return "Оружие";
            case TraderType.Armor: return "Броня";
            case TraderType.Food: return "Еда/Зелья";
            default: return "Общее";
        }
    }
}