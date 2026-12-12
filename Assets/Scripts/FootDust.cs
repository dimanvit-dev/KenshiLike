using UnityEngine;

/// <summary>
/// Пыль из-под ног при беге: маленькая система частиц, поднятая над землёй.
/// Живёт отдельным компонентом, чтобы PlayerController не занимался визуалом.
/// Интенсивность привязана к фактической скорости игрока.
/// </summary>
public class FootDust : MonoBehaviour
{
    [SerializeField] private float speedThreshold = 4.5f;   // бег
    [SerializeField] private float emitRate = 26f;

    private PlayerController _player;
    private ParticleSystem _ps;

    private void Awake()
    {
        _player = GetComponent<PlayerController>();
        _ps = Build();
    }

    private ParticleSystem Build()
    {
        var go = new GameObject("FootDust");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.1f, 0f);

        var ps = go.AddComponent<ParticleSystem>();
        // Материал обязателен: без него в билде частицы рисуются розовыми квадратами
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = GameShaders.SoftParticleMaterial();
        var main = ps.main;
        main.startColor = new Color(0.72f, 0.63f, 0.45f, 0.35f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
        main.startLifetime = 0.9f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
        main.maxParticles = 80;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = 0.25f;
        shape.rotation = new Vector3(90f, 0f, 0f); // пыль летит назад

        return ps;
    }

    private void Update()
    {
        if (_ps == null || _player == null) return;

        bool running = _player.LastSpeed > speedThreshold;
        var emission = _ps.emission;
        emission.rateOverTime = running ? emitRate : 0f;
    }
}
