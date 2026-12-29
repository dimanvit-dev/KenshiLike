using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-19: факел — палка с огоньком в левой руке бандита и точечный свет (дальность 9,
/// интенсивность 1.2). Горит только ночью. Свет не плодится: Light есть у каждого факела,
/// но включён не более чем у MaxLights ближайших к игроку факелов; остальным хватает огонька.
/// Горящие факелы и костры лагерей — источники огня для Wolf: волк не подходит к ним
/// ближе WolfKeepOut метров.
/// </summary>
public class Torch : MonoBehaviour
{
    public const float LightRange = 9f;
    public const float LightIntensity = 1.2f;
    public const int MaxLights = 10;
    public const float WolfKeepOut = 6f;

    private static readonly List<Torch> _all = new List<Torch>();
    private static readonly List<Torch> _litBuffer = new List<Torch>();
    private static readonly List<Vector3> _fires = new List<Vector3>();   // костры лагерей
    private static Mesh _stickMesh, _flameMesh, _poolMesh;
    private static Material _stickMat, _flameMat, _poolMat;

    private Light _light;
    private Transform _flame;
    private Transform _pool;     // пятно света на земле (отдельный объект: лежит на рельефе)
    private float _phase;
    private bool _lit;

    public bool Lit => _lit;

    /// <summary>Источник света факела включён (бюджет MaxLights).</summary>
    public bool HasLight => _light != null && _light.enabled;

    public static int LitCount
    {
        get
        {
            int n = 0;
            foreach (var t in _all) if (t != null && t._lit) n++;
            return n;
        }
    }

    public static int LightCount
    {
        get
        {
            int n = 0;
            foreach (var t in _all) if (t != null && t.HasLight) n++;
            return n;
        }
    }

    /// <summary>Костёр лагеря — постоянный источник огня (регистрирует BanditCamp).</summary>
    public static void RegisterFire(Vector3 pos) { _fires.Add(pos); }
    public static void UnregisterFire(Vector3 pos) { _fires.Remove(pos); }

    /// <summary>Ближайший огонь (горящий факел или костёр) и расстояние до него по горизонтали.</summary>
    public static bool TryGetNearestFire(Vector3 pos, out Vector3 fire, out float distance)
    {
        fire = Vector3.zero;
        distance = float.MaxValue;
        bool found = false;

        foreach (var f in _fires)
        {
            float d = Flat(pos, f);
            if (d < distance) { distance = d; fire = f; found = true; }
        }
        foreach (var t in _all)
        {
            if (t == null || !t._lit) continue;
            float d = Flat(pos, t.transform.position);
            if (d < distance) { distance = d; fire = t.transform.position; found = true; }
        }
        return found;
    }

    /// <summary>Бюджет света: Point Light включён только у MaxLights ближайших к игроку горящих факелов.</summary>
    public static void BudgetTick(Vector3 playerPos)
    {
        _all.RemoveAll(t => t == null);
        _litBuffer.Clear();
        foreach (var t in _all)
            if (t._lit) _litBuffer.Add(t);
        _litBuffer.Sort((a, b) => FlatSq(a.transform.position, playerPos).CompareTo(FlatSq(b.transform.position, playerPos)));

        for (int i = 0; i < _litBuffer.Count; i++)
        {
            bool on = i < MaxLights;
            Torch t = _litBuffer[i];
            if (t._light != null) t._light.enabled = on;
            if (t._pool != null) t._pool.gameObject.SetActive(on);
        }
    }

    /// <summary>Погасить все факелы (рассвет).</summary>
    public static void ExtinguishAll()
    {
        foreach (var t in _all)
            if (t != null) t.SetLit(false);
    }

    /// <summary>Дать факел бойцу (в левую руку); уже выданный факел используется повторно.</summary>
    public static Torch Attach(Bandit bearer)
    {
        Transform hand = bearer.LeftHand;
        if (hand == null) return null;

        Transform old = hand.Find("Torch");
        if (old != null) return old.GetComponent<Torch>();

        var root = new GameObject("Torch");
        root.transform.SetParent(hand, false);
        root.transform.localPosition = new Vector3(0f, -0.27f, 0.02f);
        root.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);

        EnsureAssets();

        // Палка
        var stick = new GameObject("Stick");
        stick.transform.SetParent(root.transform, false);
        stick.AddComponent<MeshFilter>().sharedMesh = _stickMesh;
        stick.AddComponent<MeshRenderer>().sharedMaterial = _stickMat;

        // Огонёк — неосвещаемый конус, как пламя костра
        var flame = new GameObject("Flame");
        flame.transform.SetParent(root.transform, false);
        flame.transform.localPosition = new Vector3(0f, 0.52f, 0f);
        flame.AddComponent<MeshFilter>().sharedMesh = _flameMesh;
        flame.AddComponent<MeshRenderer>().sharedMaterial = _flameMat;

        // Точечный свет: включается только в бюджете (BudgetTick)
        var lightGo = new GameObject("TorchLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.62f, 0.28f);
        light.range = LightRange;
        light.intensity = LightIntensity;
        light.shadows = LightShadows.None;
        light.enabled = false;

        var torch = root.AddComponent<Torch>();
        torch._light = light;
        torch._flame = flame.transform;
        torch._phase = Random.Range(0f, 6.28f);
        torch._pool = BuildPool();
        _all.Add(torch);

        root.SetActive(false); // до наступления ночи факел не горит
        return torch;
    }

    /// <summary>Отдельно стоящий факел (только для самопроверки -torchtest): тот же огонь и свет.</summary>
    public static Torch PlaceStatic(Vector3 groundPos)
    {
        EnsureAssets();
        var root = new GameObject("StaticTorch");
        root.transform.position = groundPos;
        root.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);

        var stick = new GameObject("Stick");
        stick.transform.SetParent(root.transform, false);
        stick.AddComponent<MeshFilter>().sharedMesh = _stickMesh;
        stick.AddComponent<MeshRenderer>().sharedMaterial = _stickMat;

        var flame = new GameObject("Flame");
        flame.transform.SetParent(root.transform, false);
        flame.transform.localPosition = new Vector3(0f, 0.52f, 0f);
        flame.AddComponent<MeshFilter>().sharedMesh = _flameMesh;
        flame.AddComponent<MeshRenderer>().sharedMaterial = _flameMat;

        var lightGo = new GameObject("TorchLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.62f, 0.28f);
        light.range = LightRange;
        light.intensity = LightIntensity;
        light.shadows = LightShadows.None;
        light.enabled = false;

        var torch = root.AddComponent<Torch>();
        torch._light = light;
        torch._flame = flame.transform;
        torch._phase = Random.Range(0f, 6.28f);
        torch._pool = BuildPool();
        _all.Add(torch);
        torch.SetLit(true);
        return torch;
    }

    /// <summary>Пятно тёплого света на земле — шейдер мира не реагирует на точечные источники.</summary>
    private static Transform BuildPool()
    {
        var pool = new GameObject("TorchPool");
        pool.AddComponent<MeshFilter>().sharedMesh = _poolMesh;
        pool.AddComponent<MeshRenderer>().sharedMaterial = _poolMat;
        pool.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        pool.transform.localScale = new Vector3(4.4f, 4.4f, 1f);
        pool.SetActive(false);
        return pool.transform;
    }

    private static void EnsureAssets()
    {
        if (_stickMesh != null) return;
        _stickMesh = ProceduralMesh.TaperedCylinder(6, 0.022f, 0.018f, 0.5f, 1);
        _flameMesh = ProceduralMesh.TaperedCylinder(6, 0.09f, 0.01f, 0.27f, 1);
        _poolMesh = ProceduralMesh.Prim(PrimitiveType.Quad);

        _stickMat = GameShaders.CreateCharacterMaterial(new Color(0.40f, 0.28f, 0.17f), 0.75f); // дерево
        _flameMat = GameShaders.CreateEmissiveMaterial(new Color(0.8f, 0.38f, 0.12f), new Color(3.2f, 1.55f, 0.42f), 0.25f, 1f); // M38: HDR-пламя
        _poolMat = new Material(GameShaders.SoftParticleMaterial()) { color = new Color(1.8f, 1.0f, 0.38f, 0.85f) };
    }

    /// <summary>Зажечь или погасить факел. Свет включается бюджетом (BudgetTick).</summary>
    public void SetLit(bool lit)
    {
        _lit = lit;
        if (!lit)
        {
            if (_light != null) _light.enabled = false;
            if (_pool != null) _pool.gameObject.SetActive(false);
        }
        if (gameObject.activeSelf != lit) gameObject.SetActive(lit);
    }

    private void Update()
    {
        // Огонёк мерцает; пятно света лежит на земле под носильщиком
        float t = Time.time * 13f + _phase;
        if (_flame != null)
            _flame.localScale = new Vector3(1f + Mathf.Sin(t) * 0.18f, 1f + Mathf.Sin(t * 1.7f) * 0.25f, 1f + Mathf.Cos(t * 1.3f) * 0.18f);
        if (_light != null && _light.enabled)
            _light.intensity = LightIntensity * (0.9f + 0.1f * Mathf.Sin(t * 1.3f));

        if (_pool != null && _pool.gameObject.activeSelf)
        {
            Vector3 p = transform.root.position;
            var world = WorldGenerator.Instance;
            p.y = (world != null ? world.GetHeight(p.x, p.z) : p.y) + 0.06f;
            _pool.position = p;
        }
    }

    private void OnDestroy()
    {
        _all.Remove(this);
        if (_pool != null) Destroy(_pool.gameObject);
    }

    private static float Flat(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }

    private static float FlatSq(Vector3 a, Vector3 b)
    {
        return (a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z);
    }
}
