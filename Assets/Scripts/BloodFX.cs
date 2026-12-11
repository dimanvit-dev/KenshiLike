using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Поп-эффекты ударов: мелкие кубики вылетают с гравитацией и гаснут.
/// Одиночный синглтон-менеджер: частицы переиспользуются из пула.
/// </summary>
public class BloodFX : MonoBehaviour
{
    private static BloodFX _instance;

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
        var fx = Instance();
        fx.Spawn(pos, color, count, power);
    }

    private void Spawn(Vector3 pos, Color color, int count, float power)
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

            _pool.Add(new Particle
            {
                t = go.transform,
                vel = Random.insideUnitSphere * power + Vector3.up * power * 0.7f,
                life = Random.Range(0.35f, 0.6f)
            });
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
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