using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Поп-эффекты ударов: мелкие кубики вылетают с гравитацией и гаснут.
/// Одиночный синглтон-менеджер: частицы переиспользуются из пула.
/// </summary>
public class BloodFX : MonoBehaviour
{
    private static BloodFX _instance;

    // B-75: телеметрия для самопроверок (-bleedtest) — число всплесков частиц и пятен на земле
    public static int BurstCount { get; private set; }
    public static int StainCount { get; private set; }

    /// <summary>B-75: сбросить телеметрию (перед тестом).</summary>
    public static void ResetTelemetry()
    {
        BurstCount = 0;
        StainCount = 0;
        _bleedBudget.Clear();
        _burstsByBleedId.Clear();
    }

    // B-75: счётчик капелек крови по каждому врагу (ключ = _bleedId Bandit/Wolf). Нужен
    // -bleedtest, чтобы проверять именно тестового врага, независимо от событий мира.
    private static readonly Dictionary<int, int> _burstsByBleedId = new Dictionary<int, int>();

    /// <summary>B-75: сколько капелек крови дал этот враг (0, если не капал).</summary>
    public static int BurstsOf(int bleedId)
    {
        int c;
        return _burstsByBleedId.TryGetValue(bleedId, out c) ? c : 0;
    }

    private static void CountBleed(int bleedId)
    {
        int c;
        _burstsByBleedId.TryGetValue(bleedId, out c);
        _burstsByBleedId[bleedId] = c + 1;
    }

    // B-75: бюджет «капающих» врагов — не больше 8 одновременно; при превышении капают
    // только ближайшие к герою. Запись: instanceId -> (время последнего капа, дистанция до героя).
    private static readonly Dictionary<int, (float time, float dist)> _bleedBudget = new Dictionary<int, (float, float)>();
    private const int BleedMax = 8;
    private const float BleedWindow = 1.5f; // «капающим» считаем врага, капавшего последние 1.5 с

    /// <summary>
    /// B-75: попытка разрешить врагу покапать кровью в рамках бюджета (≤ 8 одновременно).
    /// Возвращает true, если бюджет свободен либо враг ближе самого дальнего из капающих.
    /// </summary>
    public static bool TryBleed(int instanceId, Vector3 pos, Vector3 heroPos)
    {
        float now = Time.time;
        float myDist = (pos - heroPos).magnitude;

        // чистка устаревших записей (враг перестал капать / умер / ушёл)
        if (_bleedBudget.Count > 0)
        {
            var stale = new List<int>();
            foreach (var kv in _bleedBudget)
                if (now - kv.Value.time > BleedWindow) stale.Add(kv.Key);
            for (int i = 0; i < stale.Count; i++) _bleedBudget.Remove(stale[i]);
        }

        if (_bleedBudget.Count < BleedMax)
        {
            _bleedBudget[instanceId] = (now, myDist);
            CountBleed(instanceId); // B-75: счёт по врагу для самопроверок
            return true;
        }

        // бюджет полон — разрешить, только если этот враг ближе самого дальнего из капающих
        int farthestId = -1;
        float farthestDist = -1f;
        foreach (var kv in _bleedBudget)
            if (kv.Value.dist > farthestDist) { farthestDist = kv.Value.dist; farthestId = kv.Key; }

        if (myDist < farthestDist)
        {
            _bleedBudget.Remove(farthestId);
            _bleedBudget[instanceId] = (now, myDist);
            CountBleed(instanceId); // B-75: счёт по врагу для самопроверок
            return true;
        }
        return false;
    }

    private struct Particle
    {
        public Transform t;
        public Vector3 vel;
        public float life;
    }

    private readonly List<Particle> _pool = new List<Particle>();
    private Mesh _mesh;
    private readonly Dictionary<Color, Material> _mats = new Dictionary<Color, Material>();

    private static BloodFX Instance()
    {
        if (_instance != null) return _instance;
        var go = new GameObject("BloodFX");
        _instance = go.AddComponent<BloodFX>();
        return _instance;
    }

    /// <summary>Вспышка частиц в точке удара.</summary>
    public static void Burst(Vector3 pos, Color color, int count = 8, float power = 2.2f)
    {
        BurstCount++; // B-75: телеметрия
        var fx = Instance();
        fx.Spawn(pos, color, count, power, Vector3.zero);
    }

    /// <summary>B-6: направленный всплеск — частицы летят от точки удара по направлению взмаха.</summary>
    public static void BurstDirectional(Vector3 pos, Vector3 dir, Color color, int count = 8)
    {
        BurstCount++; // B-75: телеметрия
        var fx = Instance();
        fx.Spawn(pos, color, count, 2.2f, dir);
        Stain(pos);
    }

    // ---------------- B-6: пятна крови на земле, медленно «засыпающие» ----------------

    private struct StainRec { public Transform t; public float life; public float maxLife; public Vector3 baseScale; }
    private readonly List<StainRec> _stains = new List<StainRec>();

    private static void Stain(Vector3 pos)
    {
        var fx = Instance();
        fx.AddStain(pos);
    }

    private void AddStain(Vector3 pos)
    {
        StainCount++; // B-75: телеметрия
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(go.GetComponent<MeshFilter>().sharedMesh);
        go.GetComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateUnlitMaterial(new Color(0.35f, 0.05f, 0.04f));
        go.transform.position = pos + Vector3.up * 0.03f;
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        float s = Random.Range(0.35f, 0.7f);
        go.transform.localScale = new Vector3(s, 0.015f, s);

        float life = Random.Range(25f, 40f);
        _stains.Add(new StainRec { t = go.transform, life = life, maxLife = life, baseScale = go.transform.localScale });

        // Кап: старые пятна убираем
        while (_stains.Count > 48)
        {
            Destroy(_stains[0].t.gameObject);
            _stains.RemoveAt(0);
        }
    }

    private void Spawn(Vector3 pos, Color color, int count, float power, Vector3 dirBias)
    {
        if (_mesh == null)
        {
            _mesh = ProceduralMesh.Prim(PrimitiveType.Cube);
        }

        Material mat;
        if (!_mats.TryGetValue(color, out mat))
        {
            mat = GameShaders.CreateUnlitMaterial(color);
            _mats[color] = mat;
        }

        for (int i = 0; i < count; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            GameShaders.EnsureWhiteVertexColors(go.GetComponent<MeshFilter>().sharedMesh);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.transform.position = pos + Random.insideUnitSphere * 0.08f;
            float s = Random.Range(0.04f, 0.09f);
            go.transform.localScale = Vector3.one * s;

            Vector3 vel = Random.insideUnitSphere * power * 0.5f + Vector3.up * power * 0.6f;
            if (dirBias.sqrMagnitude > 0.001f)
                vel += dirBias.normalized * power;
            _pool.Add(new Particle
            {
                t = go.transform,
                vel = vel,
                life = Random.Range(0.35f, 0.6f)
            });
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        // B-6: пятна крови сжимаются и «засыпают»
        for (int i = _stains.Count - 1; i >= 0; i--)
        {
            var s = _stains[i];
            s.life -= dt;
            if (s.life <= 0f)
            {
                Destroy(s.t.gameObject);
                _stains.RemoveAt(i);
                continue;
            }
            float k = 0.15f + 0.85f * (s.life / s.maxLife);
            s.t.localScale = s.baseScale * k;
            _stains[i] = s;
        }

        for (int i = _pool.Count - 1; i >= 0; i--)
        {
            var p = _pool[i];
            p.vel += Vector3.down * 9.8f * dt;
            p.t.position += p.vel * dt;
            p.life -= dt;
            if (p.life <= 0f)
            {
                Destroy(p.t.gameObject);
                _pool.RemoveAt(i);
            }
        }
    }
}