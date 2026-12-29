using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// M38: процедурные пятна крови на земле (декали). Один динамический меш на все
/// активные пятна: сетка 5×5 на пятно, вершины проецируются на рельеф
/// (WorldGenerator.GetHeight) + 0.035 м, поэтому пятно повторяет склон.
/// Шейдер BloodDecal рисует рваное пятно с брызгами и плавно растворяет за FadeTime.
/// Пул ≤ MaxDecals (старые вытесняются), перестройка меша — только при добавлении/чистке.
/// </summary>
public class BloodDecals : MonoBehaviour
{
    public const int MaxDecals = 64;
    public const float FadeTime = 70f;
    private const int Grid = 5;

    private static BloodDecals _instance;

    private struct Decal
    {
        public Vector3 pos;
        public float radius;
        public float seed;
        public float spawn;
        public Color color;
    }

    private readonly List<Decal> _decals = new List<Decal>();
    private Mesh _mesh;
    private Material _mat;
    private float _cleanupTimer;

    public static int Count => _instance != null ? _instance._decals.Count : 0;

    private static BloodDecals Instance()
    {
        if (_instance != null) return _instance;
        var go = new GameObject("BloodDecals");
        _instance = go.AddComponent<BloodDecals>();
        return _instance;
    }

    private void Awake()
    {
        _mesh = new Mesh { name = "BloodDecalsMesh", indexFormat = UnityEngine.Rendering.IndexFormat.UInt16 };
        _mesh.MarkDynamic();
        gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
        var mr = gameObject.AddComponent<MeshRenderer>();
        var sh = Resources.Load<Shader>("Shaders/BloodDecal");
        if (sh != null)
        {
            _mat = new Material(sh);
            _mat.SetFloat("_FadeTime", FadeTime);
        }
        else
        {
            _mat = GameShaders.CreateUnlitMaterial(new Color(0.35f, 0.05f, 0.04f));
        }
        _mat.renderQueue = 2995;
        mr.sharedMaterial = _mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    /// <summary>Добавить пятно в точке (проецируется на землю).</summary>
    public static void Spawn(Vector3 pos, float radius = 0.6f, Color? color = null)
    {
        var fx = Instance();
        fx.Add(pos, radius, color ?? new Color(0.32f, 0.035f, 0.032f, 0.92f));
    }

    private void Add(Vector3 pos, float radius, Color color)
    {
        if (_decals.Count >= MaxDecals)
            _decals.RemoveAt(0);
        pos.y = GroundY(pos.x, pos.z, pos.y);
        _decals.Add(new Decal
        {
            pos = pos,
            radius = Mathf.Clamp(radius, 0.22f, 1.6f),
            seed = Random.value,
            spawn = Time.time,
            color = color
        });
        Rebuild();
    }

    private static float GroundY(float x, float z, float fallback)
    {
        var wg = WorldGenerator.Instance;
        return wg != null ? wg.GetHeight(x, z) : fallback;
    }

    private void Update()
    {
        _cleanupTimer -= Time.deltaTime;
        if (_cleanupTimer > 0f || _decals.Count == 0) return;
        _cleanupTimer = 2f;
        float now = Time.time;
        bool removed = false;
        for (int i = _decals.Count - 1; i >= 0; i--)
        {
            if (now - _decals[i].spawn > FadeTime + 0.5f)
            {
                _decals.RemoveAt(i);
                removed = true;
            }
        }
        if (removed) Rebuild();
    }

    private void Rebuild()
    {
        _mesh.Clear();
        if (_decals.Count == 0) return;

        int per = Grid * Grid;
        var verts = new List<Vector3>(_decals.Count * per);
        var cols = new List<Color32>(_decals.Count * per);
        var uvs = new List<Vector2>(_decals.Count * per);
        var uv2s = new List<Vector2>(_decals.Count * per);
        var tris = new List<int>(_decals.Count * (Grid - 1) * (Grid - 1) * 6);

        for (int d = 0; d < _decals.Count; d++)
        {
            Decal dec = _decals[d];
            int baseIndex = verts.Count;
            for (int gy = 0; gy < Grid; gy++)
            {
                float lz = gy / (float)(Grid - 1) * 2f - 1f;
                for (int gx = 0; gx < Grid; gx++)
                {
                    float lx = gx / (float)(Grid - 1) * 2f - 1f;
                    float wx = dec.pos.x + lx * dec.radius;
                    float wz = dec.pos.z + lz * dec.radius;
                    float wy = GroundY(wx, wz, dec.pos.y) + 0.035f;
                    verts.Add(new Vector3(wx, wy, wz));
                    cols.Add(new Color32(
                        (byte)Mathf.Clamp(dec.color.r * 255f, 0f, 255f),
                        (byte)Mathf.Clamp(dec.color.g * 255f, 0f, 255f),
                        (byte)Mathf.Clamp(dec.color.b * 255f, 0f, 255f),
                        (byte)Mathf.Clamp(dec.color.a * 255f, 0f, 255f)));
                    uvs.Add(new Vector2(lx, lz));
                    uv2s.Add(new Vector2(dec.spawn, dec.seed));
                }
            }
            for (int gy = 0; gy < Grid - 1; gy++)
            {
                for (int gx = 0; gx < Grid - 1; gx++)
                {
                    int i0 = baseIndex + gy * Grid + gx;
                    int i1 = i0 + 1;
                    int i2 = i0 + Grid;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }
        }

        _mesh.SetVertices(verts);
        _mesh.SetColors(cols);
        _mesh.SetUVs(0, uvs);
        _mesh.SetUVs(1, uv2s);
        _mesh.SetTriangles(tris, 0);
        _mesh.RecalculateBounds();
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
        if (_mat != null) Destroy(_mat);
    }
}
