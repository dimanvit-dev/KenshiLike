using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Тайники лута в руинах (POI): подбор золота/расходников при подходе игрока.
/// Состояние "чанк разграблен" хранится в сессии и сохраняется в save.json
/// (через SaveSystem — список ключей чанков "cx|cz").
/// </summary>
public class RuinLoot : MonoBehaviour
{
    private static RuinLoot _instance;
    public static RuinLoot Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("RuinLoot");
                _instance = go.AddComponent<RuinLoot>();
            }
            return _instance;
        }
    }

    private struct Spot
    {
        public Vector3 pos;
        public string chunkKey;
    }

    private readonly List<Spot> _spots = new List<Spot>();
    private readonly HashSet<string> _lootedChunks = new HashSet<string>();
    private Transform _player;
    private float _timer;

    /// <summary>Сколько тайников сейчас в памяти (для DIAG).</summary>
    public static int SpotCount => _instance != null ? _instance._spots.Count : 0;

    private void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
    }

    /// <summary>Вызывается WorldGenerator при построении чанка: регистрирует тайники руин.</summary>
    public void RegisterSpots(int cx, int cz, List<Vector3> positions)
    {
        string key = cx + "|" + cz;
        if (_lootedChunks.Contains(key)) return; // чанк уже разграблен — лута больше нет
        foreach (var p in positions)
            _spots.Add(new Spot { pos = p, chunkKey = key });
    }

    /// <summary>Вызывается при выгрузке чанка: убираем его тайники (при возврате чанк перестроится).</summary>
    public void RemoveChunk(int cx, int cz)
    {
        string key = cx + "|" + cz;
        _spots.RemoveAll(s => s.chunkKey == key);
    }

    private void Update()
    {
        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        _timer = 0.5f;

        if (_spots.Count == 0) return;
        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
            if (_player == null) return;
        }

        for (int i = _spots.Count - 1; i >= 0; i--)
        {
            if (Vector3.Distance(_spots[i].pos, _player.position) > 2.4f) continue;

            // Подбор: золото + иногда расходник
            // T-313 (HB12): ценность золота и шанс редкого лута растут с тиром зоны
            int zoneTier = ZoneDanger.TierAt(_spots[i].pos);
            int gold = ZoneLootScale.ScaleGold(Random.Range(30, 91), zoneTier);
            Inventory.Add("золото", gold);

            string extra = "";
            double roll = Random.value;
            float rareBonus = ZoneLootScale.RareBonus(zoneTier);
            if (roll < 0.25 + rareBonus) { Inventory.Add("целебное зелье"); extra = " (+целебное зелье)"; }
            else if (roll < 0.40 + rareBonus) { Inventory.Add("сушёное мясо"); extra = " (+сушёное мясо)"; }
            else if (roll < 0.50 + rareBonus) { Inventory.Add("верёвка"); extra = " (+верёвка)"; }

            ControlsHint.Notice($"Тайник в руинах: +{gold} золота{extra}");
            Debug.Log($"[ZoneLoot] руины {ZoneLootScale.Describe(zoneTier)}: +{gold} золота{extra}");
            GameAudio.PlayAt(_spots[i].pos, GameAudio.Thud, 0.8f, 1.2f);

            // Чанк помечаем разграбленным, когда все его тайники подобраны
            string chunkKey = _spots[i].chunkKey;
            _spots.RemoveAt(i);
            MarkChunkIfEmpty(chunkKey);
        }
    }

    private void MarkChunkIfEmpty(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        bool any = false;
        foreach (var s in _spots)
            if (s.chunkKey == key) { any = true; break; }
        if (!any) _lootedChunks.Add(key);
    }

    // ---------------- сохранение ----------------

    public static List<SaveEntry> ToSave()
    {
        var list = new List<SaveEntry>();
        if (_instance != null)
            foreach (var key in _instance._lootedChunks)
                list.Add(new SaveEntry { key = key, value = 1 });
        return list;
    }

    public static void Load(List<SaveEntry> entries)
    {
        if (_instance == null || entries == null) return;
        foreach (var e in entries)
        {
            _instance._lootedChunks.Add(e.key);
            // Чанки могли построиться ещё до загрузки сейва — убираем их тайники
            _instance._spots.RemoveAll(s => s.chunkKey == e.key);
        }
    }
}