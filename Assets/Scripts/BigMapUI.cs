using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Большая карта мира (N): полноэкранная карта на 3300 м вокруг игрока (M43: биомы ×6) — рельеф и биомы,
/// враги, торговцы, города с названиями, лагеря, кузнечные станции и ориентир руин.
/// Пока карта открыта, герой стоит на месте и не атакует; мир продолжает жить.
/// </summary>
public class BigMapUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [SerializeField] private float worldSize = 3300f;      // сколько метров по стороне (M43: биомы ×6)
    [SerializeField] private int texSize = 128;           // разрешение снимка рельефа
    [SerializeField] private float terrainRefresh = 2f;
    [SerializeField] private float dotsRefresh = 0.25f;

    private struct Dot
    {
        public Vector3 Pos;
        public Color Color;
        public float Radius;
        public string Label;
    }

    private Texture2D _tex;
    private Color32[] _pixels;
    private Texture2D _white;
    private Transform _player;
    private WorldGenerator _world;
    private readonly List<Dot> _dots = new List<Dot>();
    private float _terrainTimer, _dotTimer;
    private string _biomeName = "";
    private string _coords = "";

    private GUIStyle _title, _subtitle, _small, _city, _hint;

    private void Awake()
    {
        _pixels = new Color32[texSize * texSize];
        _tex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        _white = new Texture2D(1, 1);
        _white.SetPixel(0, 0, Color.white);
        _white.Apply();

        // Для скриншотов и отладки: открыть большую карту сразу
        foreach (var arg in System.Environment.GetCommandLineArgs())
            if (arg == "-bigmap") IsOpen = true;
    }

    private void Update()
    {
        if (MainMenu.IsOpen || ControlsHint.IsGameOver) { IsOpen = false; return; }

        if (Input.GetKeyDown(KeyCode.N))
        {
            if (!IsOpen && (InventoryUI.IsOpen || CraftingUI.IsOpen || DialogueSystem.IsOpen || QuestEditor.IsOpen))
                return; // другой экран уже открыт
            IsOpen = !IsOpen;
            GameAudio.Play2D(IsOpen ? GameAudio.UiOpen : GameAudio.UiClose, 0.3f, 1f);
            if (IsOpen) { _terrainTimer = 0f; _dotTimer = 0f; }
        }

        if (!IsOpen) return;

        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
        }
        if (_player == null) return;
        if (_world == null) _world = FindObjectOfType<WorldGenerator>();
        if (_world == null) return;

        _terrainTimer -= Time.deltaTime;
        if (_terrainTimer <= 0f)
        {
            _terrainTimer = terrainRefresh;
            RebuildTerrain();
        }

        _dotTimer -= Time.deltaTime;
        if (_dotTimer <= 0f)
        {
            _dotTimer = dotsRefresh;
            RebuildDots();
        }
    }

    private void RebuildTerrain()
    {
        Vector3 p = _player.position;
        for (int y = 0; y < texSize; y++)
            for (int x = 0; x < texSize; x++)
            {
                float wx = p.x + ((x + 0.5f) / texSize - 0.5f) * worldSize;
                float wz = p.z + ((y + 0.5f) / texSize - 0.5f) * worldSize;
                _pixels[y * texSize + x] = _world.SurfaceColorAt(wx, wz);
            }

        _tex.SetPixels32(_pixels);
        _tex.Apply(false);

        int zoneTier = ZoneDanger.TierAt(p.x, p.z);
        _biomeName = $"{BiomeMap.Russian(_world.BiomeAt(p.x, p.z))} · опасность {ZoneDanger.ShortName(zoneTier)}";
        _coords = $"{p.x:0}, {p.z:0}";
    }

    private void RebuildDots()
    {
        _dots.Clear();
        Vector3 p = _player.position;
        float half = worldSize * 0.5f;

        void Add(Vector3 pos, Color color, float radius, string label = null)
        {
            if (Mathf.Abs(pos.x - p.x) > half || Mathf.Abs(pos.z - p.z) > half) return;
            _dots.Add(new Dot { Pos = pos, Color = color, Radius = radius, Label = label });
        }

        foreach (var bandit in FindObjectsOfType<Bandit>())
        {
            if (bandit.IsDead) continue;
            bool trader = bandit.GetComponent<Trader>() != null;
            Color c = trader ? new Color(1f, 0.85f, 0.2f)
                    : !bandit.Hostile ? new Color(0.35f, 0.6f, 1f)
                    : new Color(0.95f, 0.25f, 0.2f);
            Add(bandit.transform.position, c, trader ? 5f : 3.5f);
        }

        foreach (var wolf in FindObjectsOfType<Wolf>())
            if (!wolf.IsDead) Add(wolf.transform.position, new Color(1f, 0.55f, 0.15f), 3.2f);

        foreach (var robot in FindObjectsOfType<Robot>())
            if (!robot.IsDead) Add(robot.transform.position, new Color(0.95f, 0.35f, 0.85f), 3.6f);

        foreach (var trader in FindObjectsOfType<Trader>())
            Add(trader.transform.position, new Color(1f, 0.88f, 0.25f), 5f);

        foreach (var camp in BanditCamp.Camps)
            Add(camp.center, new Color(0.55f, 0.1f, 0.1f), 5.5f);

        foreach (var city in Cities.All)
        {
            // T-347 (HB15): торговая карта — специализация города и известные цены
            var industries = CityEconomy.Industries(city.Name, city.Center);
            string industryText = industries.Count > 0 ? " · " + string.Join("/", industries) : "";
            string priceText = "";
            if (PriceIntel.KnownCities("оружие").Count > 0 || PriceIntel.KnownCities("броня").Count > 0)
            {
                var bestWeapon = PriceIntel.BestCityFor("оружие", city.Name);
                var bestArmor = PriceIntel.BestCityFor("броня", city.Name);
                priceText = $" · оружие {bestWeapon.price:0}, броня {bestArmor.price:0}";
            }
            Add(city.Center, new Color(1f, 0.95f, 0.72f), 7f,
                city.Name + " · " + ZoneDanger.ShortName(ZoneDanger.TierAt(city.Center.x, city.Center.z)) + industryText + priceText);
        }

        foreach (var station in CraftingStation.All)
            if (station != null) Add(station.transform.position, new Color(0.55f, 0.9f, 1f), 3.5f);

        // Ориентир: башня города-призрака
        Add(new Vector3(BiomeMap.RuinsAnchor.x, 0f, BiomeMap.RuinsAnchor.y), new Color(0.86f, 0.76f, 0.58f), 7f,
            "Руины · " + ZoneDanger.ShortName(ZoneDanger.TierAt(BiomeMap.RuinsAnchor.x, BiomeMap.RuinsAnchor.y)));
        // M26: ориентир пепельных земель
        Add(new Vector3(BiomeMap.AshAnchor.x, 0f, BiomeMap.AshAnchor.y), new Color(0.92f, 0.55f, 0.35f), 7f,
            "Пепельные земли · " + ZoneDanger.ShortName(ZoneDanger.TierAt(BiomeMap.AshAnchor.x, BiomeMap.AshAnchor.y)));
        // M27: ориентиры новых биомов
        Add(new Vector3(BiomeMap.CanyonAnchor.x, 0f, BiomeMap.CanyonAnchor.y), new Color(0.85f, 0.35f, 0.22f), 7f,
            "Красные каньоны · " + ZoneDanger.ShortName(ZoneDanger.TierAt(BiomeMap.CanyonAnchor.x, BiomeMap.CanyonAnchor.y)));
        Add(new Vector3(BiomeMap.SaltAnchor.x, 0f, BiomeMap.SaltAnchor.y), new Color(0.95f, 0.93f, 0.86f), 7f,
            "Соляные равнины · " + ZoneDanger.ShortName(ZoneDanger.TierAt(BiomeMap.SaltAnchor.x, BiomeMap.SaltAnchor.y)));
        // M28: стартовая обучающая долина и школа новичка
        Add(new Vector3(BiomeMap.ValleyAnchor.x, 0f, BiomeMap.ValleyAnchor.y), new Color(0.45f, 0.85f, 0.45f), 8f, "Долина новичка · T1");
        Add(new Vector3(TutorialCamp.CenterX, 0f, TutorialCamp.CenterZ), new Color(0.95f, 0.82f, 0.40f), 5f, "Школа новичка");
    }

    private void OnGUI()
    {
        if (!IsOpen) return;
        EnsureStyles();

        // Затемнение и карта
        GUI.color = new Color(0f, 0f, 0f, 0.78f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _white);
        GUI.color = Color.white;

        float size = Mathf.Min(Screen.width, Screen.height) - 160f;
        float x = (Screen.width - size) * 0.5f;
        float y = Mathf.Max(70f, (Screen.height - size) * 0.5f - 8f);
        var rect = new Rect(x, y, size, size);

        GUI.color = new Color(0f, 0f, 0f, 0.9f);
        GUI.DrawTexture(new Rect(rect.x - 4f, rect.y - 4f, rect.width + 8f, rect.height + 8f), _white);
        GUI.color = Color.white;
        GUI.DrawTexture(rect, _tex, ScaleMode.StretchToFill);

        GUI.Label(new Rect(0f, y - 46f, Screen.width, 30f), "КАРТА ПУСТОШИ", _title);
        GUI.Label(new Rect(0f, y - 20f, Screen.width, 20f), $"{_biomeName}   ·   {_coords}", _subtitle);

        float scale = size / worldSize;
        float cx = rect.center.x;
        float cy = rect.center.y;

        // Метки
        foreach (var d in _dots)
        {
            float dx = (d.Pos.x - _player.position.x) * scale;
            float dz = (d.Pos.z - _player.position.z) * scale;
            if (Mathf.Abs(dx) > size * 0.5f || Mathf.Abs(dz) > size * 0.5f) continue;

            GUI.color = d.Color;
            GUI.DrawTexture(new Rect(cx + dx - d.Radius, cy - dz - d.Radius, d.Radius * 2f, d.Radius * 2f), _white);
            GUI.color = Color.white;

            if (!string.IsNullOrEmpty(d.Label))
            {
                var labelRect = new Rect(cx + dx + d.Radius + 3f, cy - dz - 9f, 160f, 18f);
                GUI.color = new Color(0f, 0f, 0f, 0.8f);
                GUI.Label(new Rect(labelRect.x + 1f, labelRect.y + 1f, labelRect.width, labelRect.height), d.Label, _city);
                GUI.color = new Color(1f, 0.9f, 0.65f);
                GUI.Label(labelRect, d.Label, _city);
                GUI.color = Color.white;
            }
        }

        // Игрок — стрелка по направлению взгляда
        float yaw = _player.eulerAngles.y;
        GUIUtility.RotateAroundPivot(yaw, new Vector2(cx, cy));
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(cx - 2f, cy - 10f, 4f, 14f), _white);
        GUI.color = new Color(0.1f, 0.1f, 0.1f);
        GUI.DrawTexture(new Rect(cx - 2.6f, cy - 1f, 5.2f, 5.2f), _white);
        GUIUtility.RotateAroundPivot(-yaw, new Vector2(cx, cy));
        GUI.color = Color.white;

        // Север
        GUI.Label(new Rect(cx - 10f, rect.y + 2f, 20f, 18f), "С", _small);

        // Метка игрока на большой карте: клик ставит, ПКМ снимает
        HandleWaypointClicks(rect, cx, cy, scale);

        // T-001: линии маршрутов караванов (пунктир между городами/лагерями)
        DrawCaravanRoutes(rect, cx, cy, scale);

        if (Waypoint.Has)
        {
            float wx = (Waypoint.Position.x - _player.position.x) * scale;
            float wz = (Waypoint.Position.z - _player.position.z) * scale;
            float mx = cx + wx, my = cy - wz;
            if (Mathf.Abs(wx) <= size * 0.5f && Mathf.Abs(wz) <= size * 0.5f)
            {
                GUI.color = new Color(1f, 0.35f, 0.25f);
                GUI.DrawTexture(new Rect(mx - 5f, my - 2f, 10f, 4f), _white);
                GUI.DrawTexture(new Rect(mx - 2f, my - 5f, 4f, 10f), _white);
                GUI.color = Color.white;
                GUI.Label(new Rect(mx + 8f, my - 9f, 180f, 18f), $"метка · {Waypoint.Distance:0} м", _city);
            }
        }

        // Легенда
        float lx = rect.x;
        float ly = rect.yMax + 8f;
        Legend(ref lx, ly, new Color(0.95f, 0.25f, 0.2f), "бандиты");
        Legend(ref lx, ly, new Color(1f, 0.55f, 0.15f), "волки");
        Legend(ref lx, ly, new Color(0.95f, 0.35f, 0.85f), "роботы");
        Legend(ref lx, ly, new Color(1f, 0.88f, 0.25f), "торговцы");
        Legend(ref lx, ly, new Color(1f, 0.95f, 0.72f), "города");
        Legend(ref lx, ly, new Color(0.55f, 0.9f, 1f), "станции");
        Legend(ref lx, ly, new Color(0.55f, 0.1f, 0.1f), "лагеря");
        // T-316: легенда тиров опасности зон
        for (int t = 1; t <= 5; t++)
            Legend(ref lx, ly, ZoneDanger.ColorOf(t), ZoneDanger.ShortName(t));

        GUI.Label(new Rect(0f, rect.yMax + 30f, Screen.width, 20f),
            "N — закрыть   |   ЛКМ — метка   |   ПКМ — снять   |   M — мини-карта", _hint);
    }

    /// <summary>Клик по карте: ЛКМ ставит метку, ПКМ снимает.</summary>
    private void HandleWaypointClicks(Rect rect, float cx, float cy, float scale)
    {
        var ev = Event.current;
        if (ev == null || ev.type != EventType.MouseDown || !rect.Contains(ev.mousePosition)) return;

        if (ev.button == 0)
        {
            float wx = _player.position.x + (ev.mousePosition.x - cx) / scale;
            float wz = _player.position.z - (ev.mousePosition.y - cy) / scale;
            Waypoint.Set(new Vector3(wx, 0f, wz));
            ev.Use();
        }
        else if (ev.button == 1)
        {
            if (Waypoint.Has) Waypoint.Clear();
            ev.Use();
        }
    }

    /// <summary>
    /// T-001: нарисовать маршруты караванов на карте (пунктирные линии между точками).
    /// </summary>
    private void DrawCaravanRoutes(Rect rect, float cx, float cy, float scale)
    {
        var routes = Caravan.GetRoutes();
        if (routes.Count == 0) return;

        GUI.color = new Color(1f, 0.85f, 0.3f, 0.6f); // золотистый полупрозрачный
        float dashSize = 6f;
        float gapSize = 4f;

        foreach (var route in routes)
        {
            Vector3 from = route.from;
            Vector3 to = route.to;

            // Пропустить маршруты далеко за пределами карты
            float fx = (from.x - _player.position.x) * scale;
            float fz = (from.z - _player.position.z) * scale;
            float tx = (to.x - _player.position.x) * scale;
            float tz = (to.z - _player.position.z) * scale;

            if (Mathf.Abs(fx) > rect.width * 0.6f || Mathf.Abs(fz) > rect.height * 0.6f) continue;
            if (Mathf.Abs(tx) > rect.width * 0.6f || Mathf.Abs(tz) > rect.height * 0.6f) continue;

            // Нарисовать пунктирную линию от from к to
            Vector3 start = new Vector3(cx + fx, cy - fz, 0);
            Vector3 end = new Vector3(cx + tx, cy - tz, 0);
            Vector3 dir = (end - start).normalized;
            float length = Vector3.Distance(start, end);

            float pos = 0f;
            bool drawDash = true;
            while (pos < length)
            {
                float dashLen = drawDash ? dashSize : gapSize;
                if (pos + dashLen > length) dashLen = length - pos;

                Vector3 p1 = start + dir * pos;
                Vector3 p2 = start + dir * (pos + dashLen);

                if (drawDash)
                {
                    // Горизонтальная или вертикальная линия (упрощённо — прямоугольник)
                    GUI.DrawTexture(new Rect(p1.x, p1.y, p2.x - p1.x, p2.y - p1.y), _white);
                }

                pos += dashLen;
                drawDash = !drawDash;
            }
        }
        GUI.color = Color.white;
    }

    private void Legend(ref float x, float y, Color color, string text)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(x, y + 3f, 10f, 10f), _white);
        GUI.color = new Color(0.9f, 0.9f, 0.85f);
        GUI.Label(new Rect(x + 14f, y, 80f, 18f), text, _small);
        GUI.color = Color.white;
        x += 100f;
    }

    private void EnsureStyles()
    {
        if (_title != null) return;

        _title = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter
        };
        _title.normal.textColor = new Color(1f, 0.85f, 0.45f);

        _subtitle = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.UpperCenter };
        _subtitle.normal.textColor = new Color(0.85f, 0.82f, 0.72f);

        _small = new GUIStyle(GUI.skin.label) { fontSize = 11 };
        _small.normal.textColor = new Color(0.85f, 0.85f, 0.8f);

        _city = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold };
        _city.normal.textColor = new Color(1f, 0.9f, 0.65f);

        _hint = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.UpperCenter };
        _hint.normal.textColor = new Color(0.72f, 0.7f, 0.62f);
    }
}
