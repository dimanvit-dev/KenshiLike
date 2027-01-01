using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Миникарта: цветной «снимок» рельефа вокруг игрока (биомы, вода, высота),
/// точки врагов (красные — бандиты, оранжевые — волки, синие — нейтралы,
/// жёлтые — торговцы), метки лагерей и стрелка игрока.
/// Текстура пересчитывается редко (2 раза в секунду), точки — чаще.
/// </summary>
public class Minimap : MonoBehaviour
{
    public static bool IsVisible { get; private set; } = true;

    [SerializeField] private float worldSize = 320f;   // сколько метров показывает карта
    [SerializeField] private float mapPixels = 190f;

    private const int TexSize = 48;
    private Texture2D _tex;
    private Color32[] _pixels;

    private struct Dot
    {
        public Vector3 Pos;
        public Color Color;
        public float Radius;
    }

    private readonly List<Dot> _dots = new List<Dot>();
    private Transform _player;
    private WorldGenerator _world;
    private float _terrainTimer;
    private float _dotTimer;
    private string _biomeName = "";
    private GUIStyle _biomeStyle, _caption;
    private Texture2D _white;

    private void Awake()
    {
        _pixels = new Color32[TexSize * TexSize];
        _tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        _white = new Texture2D(1, 1);
        _white.SetPixel(0, 0, Color.white);
        _white.Apply();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M) && !MainMenu.IsOpen)
            IsVisible = !IsVisible;

        if (!IsVisible) return;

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
            _terrainTimer = 0.6f;
            RebuildTerrain();
        }

        _dotTimer -= Time.deltaTime;
        if (_dotTimer <= 0f)
        {
            _dotTimer = 0.25f;
            RebuildDots();
        }
    }

    private void RebuildTerrain()
    {
        Vector3 p = _player.position;
        float half = worldSize * 0.5f;

        for (int y = 0; y < TexSize; y++)
            for (int x = 0; x < TexSize; x++)
            {
                float wx = p.x + ((x + 0.5f) / TexSize - 0.5f) * worldSize;
                float wz = p.z + ((y + 0.5f) / TexSize - 0.5f) * worldSize;
                Color c = _world.SurfaceColorAt(wx, wz);
                _pixels[y * TexSize + x] = c;
            }

        _tex.SetPixels32(_pixels);
        _tex.Apply(false);

        int zoneTier = ZoneDanger.TierAt(p.x, p.z);
        _biomeName = $"{BiomeMap.Russian(_world.BiomeAt(p.x, p.z))} · {ZoneDanger.ShortName(zoneTier)}";
    }

    private void RebuildDots()
    {
        _dots.Clear();
        Vector3 p = _player.position;
        float half = worldSize * 0.5f;

        void Add(Vector3 pos, Color color, float radius)
        {
            if (Mathf.Abs(pos.x - p.x) > half || Mathf.Abs(pos.z - p.z) > half) return;
            _dots.Add(new Dot { Pos = pos, Color = color, Radius = radius });
        }

        foreach (var bandit in FindObjectsOfType<Bandit>())
        {
            if (bandit.IsDead) continue;
            bool trader = bandit.GetComponent<Trader>() != null;
            Color c = trader ? new Color(1f, 0.85f, 0.2f) : (!bandit.Hostile ? new Color(0.35f, 0.6f, 1f) : new Color(0.95f, 0.25f, 0.2f));
            Add(bandit.transform.position, c, trader ? 3.5f : 2.6f);
        }

        foreach (var wolf in FindObjectsOfType<Wolf>())
        {
            if (wolf.IsDead) continue;
            Add(wolf.transform.position, new Color(1f, 0.55f, 0.15f), 2.4f);
        }

        // Роботы руин — пурпурные точки (стражи заброшенного города)
        foreach (var robot in FindObjectsOfType<Robot>())
        {
            if (robot.IsDead) continue;
            Add(robot.transform.position, new Color(0.95f, 0.35f, 0.85f), 3.0f);
        }

        // Торговцы живут отдельными объектами (без Bandit) — отдельные жёлтые точки
        foreach (var trader in FindObjectsOfType<Trader>())
            Add(trader.transform.position, new Color(1f, 0.88f, 0.25f), 4.2f);

        foreach (var camp in BanditCamp.Camps)
            Add(camp.center, new Color(0.55f, 0.1f, 0.1f), 4f);

        foreach (var city in Cities.All)
            Add(city.Center, new Color(1f, 0.95f, 0.72f), 5f);

        // Кузнечные станции: наковальни и верстаки в городах и лагерях
        foreach (var station in CraftingStation.All)
            if (station != null) Add(station.transform.position, new Color(0.55f, 0.9f, 1f), 2.8f);

        // Ориентир города-призрака: обрушенная башня в центре руин
        Add(new Vector3(BiomeMap.RuinsAnchor.x, 0f, BiomeMap.RuinsAnchor.y), new Color(0.86f, 0.76f, 0.58f), 5.5f);
    }

    private void OnGUI()
    {
        if (!IsVisible || MainMenu.IsOpen) return;
        if (_player == null || _world == null) return;

        if (_biomeStyle == null)
        {
            _biomeStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
            _biomeStyle.normal.textColor = new Color(1f, 0.85f, 0.5f);

            _caption = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleCenter };
            _caption.normal.textColor = new Color(0.8f, 0.8f, 0.75f);
        }

        float size = mapPixels;
        var rect = new Rect(Screen.width - size - 16f, 56f, size, size);
        GUI.color = new Color(0f, 0f, 0f, 0.85f);
        GUI.DrawTexture(new Rect(rect.x - 3f, rect.y - 3f, rect.width + 6f, rect.height + 6f), _white);
        GUI.color = Color.white;

        GUI.DrawTexture(rect, _tex);

        var center = new Vector2(rect.x + size * 0.5f, rect.y + size * 0.5f);
        float scale = size / worldSize;

        // метки: лагеря ниже точек врагов, чтобы не перекрывать
        foreach (var dot in _dots)
        {
            float dx = (dot.Pos.x - _player.position.x) * scale;
            float dz = (dot.Pos.z - _player.position.z) * scale;
            GUI.color = dot.Color;
            GUI.DrawTexture(new Rect(center.x + dx - dot.Radius, center.y - dz - dot.Radius,
                                     dot.Radius * 2f, dot.Radius * 2f), _white);
        }

        // Метка с большой карты — маленький красный крестик
        if (Waypoint.Has)
        {
            float mx = (Waypoint.Position.x - _player.position.x) * scale;
            float mz = (Waypoint.Position.z - _player.position.z) * scale;
            if (Mathf.Abs(mx) <= size * 0.5f && Mathf.Abs(mz) <= size * 0.5f)
            {
                GUI.color = new Color(1f, 0.35f, 0.25f);
                GUI.DrawTexture(new Rect(center.x + mx - 4f, center.y - mz - 1f, 8f, 2f), _white);
                GUI.DrawTexture(new Rect(center.x + mx - 1f, center.y - mz - 4f, 2f, 8f), _white);
                GUI.color = Color.white;
            }
        }

        // игрок: стрелка по направлению взгляда
        float yaw = _player.eulerAngles.y;
        GUIUtility.RotateAroundPivot(yaw, center);
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(center.x - 1.6f, center.y - 7f, 3.2f, 10f), _white);
        GUI.color = new Color(0.2f, 0.2f, 0.2f);
        GUI.DrawTexture(new Rect(center.x - 2.2f, center.y - 1f, 4.4f, 4.4f), _white);
        GUIUtility.RotateAroundPivot(-yaw, center);
        GUI.color = Color.white;

        // T-317: название биома и тир зоны цветом опасности
        if (_biomeStyle != null && _world != null && _player != null)
            _biomeStyle.normal.textColor = ZoneDanger.ColorOf(ZoneDanger.TierAt(_player.position.x, _player.position.z));
        GUI.Label(new Rect(rect.x, rect.yMax - 2f, size, 18f), _biomeName, _biomeStyle);
        GUI.Label(new Rect(rect.x, rect.yMax + 14f, size, 16f),
            $"{Mathf.RoundToInt(worldSize)} м   |   M — скрыть", _caption);
    }
}
