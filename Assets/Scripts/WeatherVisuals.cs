using UnityEngine;

/// <summary>
/// M37: визуал погоды (Weather: ясно / дождь / туман).
///  - дождь — вытянутые капли-частицы вокруг героя, чуть приглушённое солнце;
///  - туман — сгущение и обесцвечивание дымки;
///  - облачность неба растёт в дождь/туман (шейдер Sky, _CloudAmount).
/// Работает в LateUpdate после DayNightCycle: тот каждый кадр заново выставляет
/// базовые туман/свет по времени суток, поэтому здесь их можно безопасно умножать.
/// </summary>
public class WeatherVisuals : MonoBehaviour
{
    private ParticleSystem _rain;
    private Transform _player;
    private float _fogT;
    private float _rainT;
    private float _cloudT = 0.42f;

    private void Start()
    {
        _player = transform;

        var go = new GameObject("RainParticles");
        go.transform.SetParent(transform, false);
        _rain = go.AddComponent<ParticleSystem>();

        var main = _rain.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.75f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.07f);
        main.startColor = new Color(0.84f, 0.92f, 1.0f, 0.58f);
        main.maxParticles = 1000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0f;

        var em = _rain.emission;
        em.enabled = true;
        em.rateOverTime = 0f;

        var shape = _rain.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(44f, 0.3f, 44f);

        var vel = _rain.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-1.8f, -0.6f);
        vel.y = new ParticleSystem.MinMaxCurve(-26f, -20f);
        vel.z = new ParticleSystem.MinMaxCurve(0.5f, 1.6f);

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = GameShaders.SoftParticleMaterial();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = 1.5f;
        r.velocityScale = 0.14f;
        r.cameraVelocityScale = 0f;
        r.maxParticleSize = 4f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;

        _rain.Play();
    }

    private void LateUpdate()
    {
        if (_player == null)
        {
            var p = GameObject.Find("Player");
            _player = p != null ? p.transform : null;
        }

        Weather.Kind kind = Weather.Current;
        float rainTarget = kind == Weather.Kind.Rain ? 1f : 0f;
        float fogTarget = kind == Weather.Kind.Fog ? 1f : (kind == Weather.Kind.Rain ? 0.35f : 0f);
        _rainT = Mathf.MoveTowards(_rainT, rainTarget, Time.deltaTime * 0.6f);
        _fogT = Mathf.MoveTowards(_fogT, fogTarget, Time.deltaTime * 0.25f);

        if (_rain != null)
        {
            var em = _rain.emission;
            em.rateOverTime = Mathf.Lerp(0f, 720f, _rainT);
            if (_player != null)
                _rain.transform.position = _player.position + new Vector3(-1.2f, 11f, 0.8f);
        }

        if (_fogT > 0.001f)
        {
            float distMul = 1f - 0.48f * _fogT;
            RenderSettings.fogStartDistance *= distMul;
            RenderSettings.fogEndDistance *= distMul;
            Color fog = RenderSettings.fogColor;
            float lum = fog.grayscale;
            Color mist = new Color(lum, lum, lum, 1f) * 1.06f + new Color(0.03f, 0.035f, 0.04f, 0f);
            RenderSettings.fogColor = Color.Lerp(fog, mist, _fogT * 0.55f);
        }

        if (_rainT > 0.001f && DayNightCycle.SunOverride != null)
            DayNightCycle.SunOverride.intensity *= 1f - 0.28f * _rainT;

        if (SkyAndClouds.SkyMat != null)
        {
            float targetCloud = Mathf.Lerp(0.42f, 0.88f, Mathf.Max(_rainT, _fogT));
            _cloudT = Mathf.MoveTowards(_cloudT, targetCloud, Time.deltaTime * 0.2f);
            SkyAndClouds.SkyMat.SetFloat("_CloudAmount", _cloudT);
        }
    }
}
