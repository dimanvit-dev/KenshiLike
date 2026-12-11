using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Процедурный самурай: составной rig из примитивов (шляпа-каса, хакама,
/// катана в ножнах, доспех) + процедурная анимация ходьбы/бега/покоя/прыжка.
/// Фаза шага растёт от пройденного расстояния, амплитуды сглаживаются
/// экспоненциально — переходы покоя-ходьбы-бега плавные.
/// </summary>
public class Samurai : MonoBehaviour
{
    // ---- Палитра ----
    private static readonly Color ArmorDark = new Color(0.13f, 0.13f, 0.19f);
    private static readonly Color ArmorRed  = new Color(0.52f, 0.13f, 0.12f);
    private static readonly Color Hakama    = new Color(0.15f, 0.16f, 0.27f);
    private static readonly Color Skin      = new Color(0.87f, 0.66f, 0.53f);
    private static readonly Color IronDark  = new Color(0.16f, 0.16f, 0.21f);
    private static readonly Color Gold      = new Color(0.85f, 0.68f, 0.22f);
    private static readonly Color SayaBlack = new Color(0.07f, 0.07f, 0.08f);
    private static readonly Color Steel     = new Color(0.62f, 0.64f, 0.68f);

    private static readonly Dictionary<Color, Material> _materials = new Dictionary<Color, Material>();

    // ---- Узлы rig-а ----
    private Transform _hips, _torso, _head;
    private Transform _shoulderL, _shoulderR, _elbowL, _elbowR;
    private Transform _hipL, _hipR, _kneeL, _kneeR;
    private Transform _chestMesh;

    private const float HipY = -0.05f;      // высота бёдер относительно корня (корень ≈ 1 м над землёй)
    private const float ThighLen = 0.42f;
    private const float ShinLen = 0.42f;

    // ---- Состояние анимации ----
    private float _speed;          // сглаженная горизонтальная скорость, м/с
    private float _phase;          // фаза шага (радианы, растёт от пройденного пути)
    private float _air;            // 0 = на земле, 1 = в воздухе
    private float _time;
    private Vector3 _lastPos;

    private float _legAmp = 20f, _armAmp = 16f, _lean = 0f;
    private float _attackT = -1f;                 // время с начала удара (-1 = не бьёт)
    private int _lastStepIdx;                      // индекс шага для звука подошв
    private const float AttackDuration = 0.45f;

    private void Awake()
    {
        _lastPos = transform.position;
        Build();
    }

    private static Material Mat(Color c)
    {
        Material m;
        if (!_materials.TryGetValue(c, out m))
        {
            m = GameShaders.CreateMaterial(c);
            _materials[c] = m;
        }
        return m;
    }

    /// <summary>Часть тела: примитив без коллайдера, с общим материалом.</summary>
    private GameObject Part(string name, Transform parent, Vector3 pos, Vector3 scale, PrimitiveType type, Color color, Quaternion rot = default)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        var mf = go.GetComponent<MeshFilter>();
        GameShaders.EnsureWhiteVertexColors(mf.sharedMesh);
        go.GetComponent<MeshRenderer>().sharedMaterial = Mat(color);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localRotation = rot;
        return go;
    }

    /// <summary>Запуск удара мечом (вызывается из SwordCombat).</summary>
    public void TriggerAttack()
    {
        if (_attackT < 0f) _attackT = 0f;
    }

    private GameObject Empty(string name, Transform parent, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go;
    }

    /// <summary>Сегмент конечности (капсула), висящий от pivot-а вниз на length.</summary>
    private GameObject Limb(string name, Transform parent, float length, float radius, Color color)
    {
        // Примитивная капсула: высота 2, радиус 0.5 → масштабом получаем нужные длину и радиус
        return Part(name, parent, new Vector3(0f, -length * 0.5f, 0f),
                    new Vector3(radius * 2f, length * 0.5f, radius * 2f),
                    PrimitiveType.Capsule, color);
    }

    private void Build()
    {
        var hipsGo = Empty("Hips", transform, new Vector3(0f, HipY, 0f));
        _hips = hipsGo.transform;

        Part("Pelvis", _hips, new Vector3(0f, 0.02f, 0f), new Vector3(0.30f, 0.18f, 0.22f), PrimitiveType.Cube, Hakama);

        // Хакама: широкие шаровары (сужающийся цилиндр, широкий низ)
        var hakama = new GameObject("Hakama");
        hakama.transform.SetParent(_hips, false);
        hakama.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(10, 0.30f, 0.16f, 0.52f, 2);
        hakama.AddComponent<MeshRenderer>().sharedMaterial = Mat(Hakama);

        var torsoGo = Empty("Torso", _hips, new Vector3(0f, 0.10f, 0f));
        _torso = torsoGo.transform;

        _chestMesh = Part("Chest", _torso, new Vector3(0f, 0.24f, 0f), new Vector3(0.38f, 0.42f, 0.24f), PrimitiveType.Cube, ArmorDark).transform;
        Part("ChestPlate1", _torso, new Vector3(0f, 0.16f, 0f), new Vector3(0.40f, 0.05f, 0.26f), PrimitiveType.Cube, ArmorRed);
        Part("ChestPlate2", _torso, new Vector3(0f, 0.30f, 0f), new Vector3(0.40f, 0.05f, 0.26f), PrimitiveType.Cube, ArmorDark);
        Part("Obi", _torso, new Vector3(0f, 0.02f, 0f), new Vector3(0.40f, 0.10f, 0.26f), PrimitiveType.Cube, ArmorRed);

        // Голова + шлем-кабуто: купол, поля-визир, золотой гребень маедате, нащётник-шикоро
        var headGo = Empty("HeadPivot", _torso, new Vector3(0f, 0.50f, 0f));
        _head = headGo.transform;
        Part("Head", _head, new Vector3(0f, 0.10f, 0f), new Vector3(0.21f, 0.25f, 0.21f), PrimitiveType.Sphere, Skin);
        Part("KabutoDome", _head, new Vector3(0f, 0.155f, 0f), new Vector3(0.27f, 0.23f, 0.27f), PrimitiveType.Sphere, IronDark);
        Part("KabutoBrim", _head, new Vector3(0f, 0.105f, 0.03f), new Vector3(0.37f, 0.03f, 0.37f), PrimitiveType.Cylinder, IronDark, Quaternion.Euler(-8f, 0f, 0f));
        Part("Maedate", _head, new Vector3(0f, 0.24f, 0.115f), new Vector3(0.13f, 0.08f, 0.03f), PrimitiveType.Sphere, Gold);
        Part("MaedateTip", _head, new Vector3(0f, 0.29f, 0.02f), new Vector3(0.045f, 0.05f, 0.045f), PrimitiveType.Cube, Gold);
        var shikoro = new GameObject("KabutoShikoro");
        shikoro.transform.SetParent(_head, false);
        shikoro.transform.localPosition = new Vector3(0f, -0.01f, -0.01f);
        shikoro.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(10, 0.25f, 0.17f, 0.09f, 1);
        shikoro.AddComponent<MeshRenderer>().sharedMaterial = Mat(IronDark);

        // Руки: плечо → локоть → кисть
        _shoulderL = Empty("ShoulderL", _torso, new Vector3(0.26f, 0.42f, 0f)).transform;
        _shoulderR = Empty("ShoulderR", _torso, new Vector3(-0.26f, 0.42f, 0f)).transform;
        BuildArm(_shoulderL, "L");
        BuildArm(_shoulderR, "R");

        // Наплечники (содэ)
        Part("SodeL", _torso, new Vector3(0.27f, 0.47f, 0f), new Vector3(0.14f, 0.09f, 0.20f), PrimitiveType.Cube, ArmorRed);
        Part("SodeR", _torso, new Vector3(-0.27f, 0.47f, 0f), new Vector3(0.14f, 0.09f, 0.20f), PrimitiveType.Cube, ArmorRed);

        // Катана в правой руке (правая сторона при взгляде по +Z — это -X)
        var swordGo = Empty("Katana", _elbowR, new Vector3(0f, -0.29f, 0.03f));
        swordGo.transform.localRotation = Quaternion.Euler(100f, 0f, 0f);
        var saya = new GameObject("Saya");
        saya.transform.SetParent(swordGo.transform, false);
        saya.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(8, 0.030f, 0.020f, 0.72f, 1);
        // Лезвие стальное, иначе чёрные ножны сливаются с доспехом и меч не виден
        saya.AddComponent<MeshRenderer>().sharedMaterial = Mat(Steel);
        Part("Tsuka", swordGo.transform, new Vector3(0f, -0.10f, 0f), new Vector3(0.035f, 0.20f, 0.035f), PrimitiveType.Cube, ArmorRed);
        Part("Tsuba", swordGo.transform, new Vector3(0f, -0.01f, 0f), new Vector3(0.09f, 0.02f, 0.09f), PrimitiveType.Cylinder, Steel);

        // Ноги: бедро → колено → голень → ступня
        _hipL = Empty("HipL", _hips, new Vector3(0.13f, 0f, 0f)).transform;
        _hipR = Empty("HipR", _hips, new Vector3(-0.13f, 0f, 0f)).transform;
        BuildLeg(_hipL, "L");
        BuildLeg(_hipR, "R");
    }

    private void BuildArm(Transform shoulder, string side)
    {
        Limb("UpperArm" + side, shoulder, 0.28f, 0.055f, ArmorDark);
        var elbow = Empty("Elbow" + side, shoulder, new Vector3(0f, -0.28f, 0f)).transform;
        Limb("Forearm" + side, elbow, 0.26f, 0.048f, ArmorDark);
        Part("Hand" + side, elbow, new Vector3(0f, -0.29f, 0f), new Vector3(0.07f, 0.09f, 0.06f), PrimitiveType.Cube, Skin);
        if (side == "L") _elbowL = elbow; else _elbowR = elbow;
    }

    private void BuildLeg(Transform hip, string side)
    {
        Limb("Thigh" + side, hip, ThighLen, 0.075f, Hakama);
        var knee = Empty("Knee" + side, hip, new Vector3(0f, -ThighLen, 0f)).transform;
        Limb("Shin" + side, knee, ShinLen, 0.062f, ArmorDark);
        Part("Foot" + side, knee, new Vector3(0f, -ShinLen - 0.04f, 0.05f), new Vector3(0.11f, 0.08f, 0.24f), PrimitiveType.Cube, SayaBlack);
        if (side == "L") _kneeL = knee; else _kneeR = knee;
    }

    private void Update()
    {
        // Скорость из фактического перемещения
        Vector3 delta = transform.position - _lastPos;
        delta.y = 0f;
        _lastPos = transform.position;
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        float instant = delta.magnitude / dt;
        _speed = Mathf.Lerp(_speed, instant, 1f - Mathf.Exp(-10f * dt));

        var cc = GetComponent<CharacterController>();
        bool grounded = cc == null || cc.isGrounded;
        _air = Mathf.Lerp(_air, grounded ? 0f : 1f, 1f - Mathf.Exp(-8f * dt));

        _time += dt;

        // Тикер удара
        if (_attackT >= 0f)
        {
            _attackT += dt;
            if (_attackT > AttackDuration) _attackT = -1f;
        }

        // Фаза шага растёт от пройденного расстояния: при беге шаг длиннее, рад/метр меньше
        float gait = Mathf.Clamp01((_speed - 0.4f) / 5.0f);   // 0 = стоя, 1 = бег
        _phase += delta.magnitude * (3.4f - gait * 0.9f);

        // Звуки шагов: сик при пересечении фазы шага (только на земле и при движении)
        int stepIdx = Mathf.FloorToInt(_phase / Mathf.PI);
        if (stepIdx != _lastStepIdx)
        {
            _lastStepIdx = stepIdx;
            if (grounded && _speed > 0.8f)
                GameAudio.PlayAt(transform.position, GameAudio.Step, 0.4f, Random.Range(0.9f, 1.12f));
        }

        // Сглаживание амплитуд (переходы без рывков)
        float k = 1f - Mathf.Exp(-6f * dt);
        _legAmp = Mathf.Lerp(_legAmp, Mathf.Lerp(20f, 46f, gait), k);
        _armAmp = Mathf.Lerp(_armAmp, Mathf.Lerp(16f, 42f, gait), k);
        _lean = Mathf.Lerp(_lean, gait * 11f, k);

        Animate(gait);
    }

    private void Animate(float gait)
    {
        float s = Mathf.Sin(_phase);
        float air = _air;

        // ---- Ноги: качание в противофазе, колено сгибается на маховой фазе ----
        float kneeAmp = Mathf.Lerp(28f, 65f, gait);
        float bendL = Mathf.Max(0f, -Mathf.Cos(_phase)) * kneeAmp + 4f;
        float bendR = Mathf.Max(0f, Mathf.Cos(_phase)) * kneeAmp + 4f;
        _hipL.localRotation = Quaternion.Euler(s * _legAmp + air * 22f, 0f, 0f);
        _hipR.localRotation = Quaternion.Euler(-s * _legAmp + air * 22f, 0f, 0f);
        _kneeL.localRotation = Quaternion.Euler(bendL + air * 34f, 0f, 0f);
        _kneeR.localRotation = Quaternion.Euler(bendR + air * 34f, 0f, 0f);

        // ---- Руки: противофазно одноимённой ноге, локоть чуть подогнут ----
        float elbowBend = Mathf.Lerp(16f, 38f, gait);
        _shoulderL.localRotation = Quaternion.Euler(-s * _armAmp - air * 26f, 0f, Mathf.Lerp(3f, 8f, gait));
        _shoulderR.localRotation = Quaternion.Euler(s * _armAmp - air * 26f, 0f, -Mathf.Lerp(3f, 8f, gait));
        _elbowL.localRotation = Quaternion.Euler(-elbowBend - Mathf.Max(0f, s) * 10f - air * 18f, 0f, 0f);
        _elbowR.localRotation = Quaternion.Euler(-elbowBend - Mathf.Max(0f, -s) * 10f - air * 18f, 0f, 0f);

        // ---- Корпус: наклон вперёд при беге, покачивание бёдер ----
        _torso.localRotation = Quaternion.Euler(_lean + air * 6f, 0f, 0f);
        _hips.localRotation = Quaternion.Euler(0f, 0f, s * 2.2f * gait);

        Vector3 hp = _hips.localPosition;
        hp.y = HipY + Mathf.Abs(s) * Mathf.Lerp(0.015f, 0.05f, gait);
        _hips.localPosition = hp;

        // Дыхание в покое: грудная клетка медленно пульсирует
        float breath = 1f + 0.018f * Mathf.Sin(_time * 1.7f) * (1f - gait);
        _chestMesh.localScale = new Vector3(0.38f * breath, 0.42f, 0.24f * breath);

        // Голова смотрит вперёд, слегка поворачивается в покое
        _head.localRotation = Quaternion.Euler(-_lean * 0.6f + Mathf.Sin(_phase * 2f) * 1.2f * gait,
                                                Mathf.Sin(_time * 0.35f) * 5f * (1f - gait), 0f);

        // ---- Удар мечом: правая рука с катаной идёт по дуге ----
        if (_attackT >= 0f)
        {
            float t = _attackT / AttackDuration;
            float armX, torsoY;
            if (t < 0.30f)          // замах: рука назад, корпус скручивается
            {
                float u = t / 0.30f;
                armX = Mathf.Lerp(0f, 55f, u);
                torsoY = Mathf.Lerp(0f, 14f, u);
            }
            else if (t < 0.55f)     // рубящий удар вниз-вперёд (с ускорением)
            {
                float u = (t - 0.30f) / 0.25f;
                armX = Mathf.Lerp(55f, -75f, u * u);
                torsoY = Mathf.Lerp(14f, -22f, u);
            }
            else                    // возврат в покой
            {
                float u = (t - 0.55f) / 0.45f;
                armX = Mathf.Lerp(-75f, 0f, u);
                torsoY = Mathf.Lerp(-22f, 0f, u);
            }
            _shoulderR.localRotation = Quaternion.Euler(armX, 0f, -6f);
            _elbowR.localRotation = Quaternion.Euler(-12f, 0f, 0f);   // рука почти прямая при ударе
            _torso.localRotation = Quaternion.Euler(_lean + air * 6f, torsoY, 0f);
        }
    }
}