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
    private float _attackDuration = 0.55f;         // задаётся SwordCombat под скорость оружия
    private float _comboDir = 1f;                  // сторона диагонали в комбо

    /// <summary>Доля длительности удара, когда лезвие проходит через цель (на рубящем проходе).</summary>
    public const float HitPhase = 0.42f;

    private void Awake()
    {
        _lastPos = transform.position;
        Build();

        // Диагностика ориентации модели: гребень маедате стоит СПЕРЕДИ шлема.
        // Если он оказался за спиной (dot < 0), визуал развёрнут относительно логики.
        var maedate = _head.Find("Maedate");
        if (maedate != null)
        {
            Vector3 offset = maedate.position - transform.position;
            offset.y = 0f;
            Debug.Log($"[Rig] маедате впереди: dot={Vector3.Dot(offset.normalized, transform.forward):0.00} " +
                      $"(1 — визуал смотрит по forward, -1 — визуал развёрнут)");
        }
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

    /// <summary>
    /// Запуск удара мечом (вызывается из SwordCombat). duration — полная длительность
    /// замаха: она задаётся скоростью оружия, поэтому попадание всегда приходится
    /// на проход лезвия, а не на начало анимации.
    /// </summary>
    public void TriggerAttack(float duration = 0.55f)
    {
        _attackDuration = Mathf.Clamp(duration, 0.30f, 0.90f);
        _attackT = 0f; // быстрый повторный удар перехватывает замах, а не ждёт конца
        _comboDir = -_comboDir; // следующий удар — по другой диагонали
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
        // Визуал развёрнут на 180°: части тела построены лицом к -Z, а transform.forward — +Z.
        // Без этого герой визуально «ходит и бьёт спиной вперёд» относительно направления движения.
        var visual = Empty("Visual", transform, Vector3.zero);
        visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        var hipsGo = Empty("Hips", visual.transform, new Vector3(0f, HipY, 0f));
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
        Part("Maedate", _head, new Vector3(0f, 0.24f, 0.115f), new Vector3(0.13f, 0.08f, 0.03f), PrimitiveType.Sphere, Gold);        Part("MaedateTip", _head, new Vector3(0f, 0.29f, 0.02f), new Vector3(0.045f, 0.05f, 0.045f), PrimitiveType.Cube, Gold);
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
        // 172° — клинок продолжает линию предплечья: удар идёт вперёд-вниз,
        // а не назад через плечо (было 100°, из-за чего взмах читался как «бьёт назад»)
        swordGo.transform.localRotation = Quaternion.Euler(172f, 0f, 0f);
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
            if (_attackT > _attackDuration) _attackT = -1f;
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
        hp.z = 0f; // подшаг задаёт только удар
        _hips.localPosition = hp;

        // Дыхание в покое: грудная клетка медленно пульсирует
        float breath = 1f + 0.018f * Mathf.Sin(_time * 1.7f) * (1f - gait);
        _chestMesh.localScale = new Vector3(0.38f * breath, 0.42f, 0.24f * breath);

        // Голова смотрит вперёд, слегка поворачивается в покое
        _head.localRotation = Quaternion.Euler(-_lean * 0.6f + Mathf.Sin(_phase * 2f) * 1.2f * gait,
                                                Mathf.Sin(_time * 0.35f) * 5f * (1f - gait), 0f);

        // ---- Удар мечом: замах → рубящий проход → проводка → возврат в стойку ----
        // Фазы взяты из реального кэндо: сначала вес уходит назад и корпус скручивается,
        // затем бёдра разворачивают удар, лезвие проходит по диагонали, и только потом
        // тело возвращается в стойку. Левая рука — противовес.
        if (_attackT >= 0f)
        {
            float t = Mathf.Clamp01(_attackT / _attackDuration);

            const float WindupEnd = 0.30f;   // замах
            const float CutEnd = 0.52f;      // рубящий проход (здесь попадание)
            const float FollowEnd = 0.66f;   // проводка

            float armX, armZ, elbowX, torsoYaw, hipsYaw, lean, hipShift;

            if (t < WindupEnd)
            {
                float u = EaseOutCubic(t / WindupEnd);
                armX = Mathf.Lerp(0f, 118f, u);     // рука вверх-назад (плечо уходит за голову)
                armZ = Mathf.Lerp(0f, -18f, u);     // и чуть наружу, от корпуса
                elbowX = Mathf.Lerp(0f, -78f, u);   // локоть согнут, клинок у плеча
                torsoYaw = Mathf.Lerp(0f, -30f, u); // скрут вправо (плечо с мечом — назад)
                hipsYaw = Mathf.Lerp(0f, -12f, u);
                lean = Mathf.Lerp(0f, -6f, u);      // чуть откинуться, набирая замах
                hipShift = Mathf.Lerp(0f, -0.05f, u); // вес на заднюю ногу
            }
            else if (t < CutEnd)
            {
                float u = (t - WindupEnd) / (CutEnd - WindupEnd);
                float swing = EaseInQuad(u);                 // клинок ускоряется
                float hips = EaseOutQuad(Mathf.Clamp01(u * 1.6f)); // бёдра ведут удар
                armX = Mathf.Lerp(118f, -52f, swing);        // вниз-вперёд
                armZ = Mathf.Lerp(-18f, 8f, swing);          // по диагонали к центру
                elbowX = Mathf.Lerp(-78f, -8f, swing);       // рука раскрывается на проходе
                torsoYaw = Mathf.Lerp(-30f, 26f, Mathf.Clamp01(u * 1.15f));
                hipsYaw = Mathf.Lerp(-12f, 10f, hips);
                lean = Mathf.Lerp(-6f, 12f, swing);          // наклон вперёд, вкладывая вес
                hipShift = Mathf.Lerp(-0.05f, 0.07f, hips);  // шаг вперёд
            }
            else if (t < FollowEnd)
            {
                float u = (t - CutEnd) / (FollowEnd - CutEnd);
                armX = Mathf.Lerp(-52f, -62f, u);            // проводка ниже
                armZ = Mathf.Lerp(8f, 4f, u);
                elbowX = Mathf.Lerp(-8f, -16f, u);
                torsoYaw = Mathf.Lerp(26f, 30f, u);
                hipsYaw = Mathf.Lerp(10f, 12f, u);
                lean = Mathf.Lerp(12f, 10f, u);
                hipShift = Mathf.Lerp(0.07f, 0.06f, u);
            }
            else
            {
                float u = EaseInOutSine((t - FollowEnd) / (1f - FollowEnd));
                armX = Mathf.Lerp(-62f, 0f, u);
                armZ = Mathf.Lerp(4f, 0f, u);
                elbowX = Mathf.Lerp(-16f, 0f, u);
                torsoYaw = Mathf.Lerp(30f, 0f, u);
                hipsYaw = Mathf.Lerp(12f, 0f, u);
                lean = Mathf.Lerp(10f, 0f, u);
                hipShift = Mathf.Lerp(0.06f, 0f, u);
            }

            // Комбо: каждый следующий удар идёт по другой диагонали (слева/справа)
            armZ *= _comboDir;
            torsoYaw *= _comboDir;
            hipsYaw *= _comboDir;

            _shoulderR.localRotation = Quaternion.Euler(armX, 0f, armZ);
            _elbowR.localRotation = Quaternion.Euler(elbowX, 0f, 0f);

            // Левая рука — противовес: назад на замахе, к корпусу на проходе
            float counter = Mathf.Clamp01(t / CutEnd);
            _shoulderL.localRotation = Quaternion.Euler(Mathf.Lerp(-18f, 26f, counter), 0f, Mathf.Lerp(18f, 6f, counter));
            _elbowL.localRotation = Quaternion.Euler(-Mathf.Lerp(26f, 48f, counter), 0f, 0f);

            _torso.localRotation = Quaternion.Euler(_lean + air * 6f + lean, torsoYaw, 0f);
            _hips.localRotation = Quaternion.Euler(0f, hipsYaw, 0f);

            Vector3 hipsPos = _hips.localPosition;
            hipsPos.z = hipShift;
            _hips.localPosition = hipsPos;

            // Голова держит цель: компенсирует скрут корпуса, смотрит чуть вниз на удар
            _head.localRotation = Quaternion.Euler(-torsoYaw * 0.10f + lean * 0.25f, -torsoYaw * 0.45f, 0f);
        }
    }

    // Сглаживание фаз удара: без него движение читается как рывок робота
    private static float EaseInQuad(float t) => t * t;

    private static float EaseOutQuad(float t) => 1f - (1f - t) * (1f - t);

    private static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

    private static float EaseInOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
}