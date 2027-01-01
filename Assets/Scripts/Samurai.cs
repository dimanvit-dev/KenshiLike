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
    private static readonly Color WoodShaft = new Color(0.46f, 0.32f, 0.18f);
    private static readonly Color RustBlade = new Color(0.58f, 0.38f, 0.24f);
    private static readonly Color GoldSteel = new Color(0.86f, 0.78f, 0.46f);

    private static readonly Dictionary<Color, Material> _materials = new Dictionary<Color, Material>();
    private static readonly Dictionary<string, Material> _bodyMats = new Dictionary<string, Material>();

    // ---- Узлы rig-а ----
    private Transform _hips, _torso, _head;
    private Transform _shoulderL, _shoulderR, _elbowL, _elbowR;
    private Transform _hipL, _hipR, _kneeL, _kneeR;
    private Transform _footL, _footR;              // M42: голеностопы — перекат ступни при шаге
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
    private bool _heavyAttack;                     // M29: сильный удар (X) — отдельная, более тяжёлая дуга
    private float _comboDir = 1f;                  // сторона диагонали в комбо
    private Transform _sword;                      // клинок (для диагностики направления удара)
    private string _weaponVisualId;                // модель какого оружия сейчас в руке
    private SwordCombat _combat;                   // для стойки блока
    private bool _blocking;
    private bool _swingLogged;                     // лог один раз на удар

    // Одежда и броня
    private Transform _chestPlate1, _chestPlate2, _sodeL, _sodeR, _shikoro, _hakama;
    private Transform _armorTrim, _armorSkirt, _armorShoulderL, _armorShoulderR, _armorKneeL, _armorKneeR;
    private Transform _koteL, _koteR, _shinGuardL, _shinGuardR; // M42: наручи и щитки голени (по броне)
    private Transform _saya;                       // M42: ножны на левом бедре
    private string _armorVisualId;
    private readonly List<Transform> _capeStrips = new List<Transform>();
    private Transform _capePivot;

    // Движение: наклон в повороте и приседание после приземления
    private float _turnLean, _lastYaw, _landDip, _airPrev;

    /// <summary>Доля длительности удара, когда лезвие проходит через цель (конец рубящего прохода).</summary>
    public const float HitPhase = 0.47f;

    private void Awake()
    {
        _lastPos = transform.position;
        Equipment.EnsureDefaults();
        Build();
        RefreshWeaponVisual();
        RefreshArmorVisual();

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

    /// <summary>
    /// Материал тела с процедурной текстурой: 0 — ткань (плетение), 0.5 — кожа,
    /// 1 — металл (шлифовка и блик). Кэшируется по цвету и типу.
    /// </summary>
    private static Material BodyMat(Color c, float detail)
    {
        string key = $"{c.r:F3}/{c.g:F3}/{c.b:F3}/{detail:F2}";
        Material m;
        if (!_bodyMats.TryGetValue(key, out m))
        {
            m = GameShaders.CreateCharacterMaterial(c, detail);
            _bodyMats[key] = m;
        }
        return m;
    }

    private static Material ClothMat(Color c) => BodyMat(c, 0f);
    private static Material MetalMat(Color c) => BodyMat(c, 1f);

    /// <summary>Часть тела: примитив без коллайдера, с общим материалом.</summary>
    private GameObject Part(string name, Transform parent, Vector3 pos, Vector3 scale, PrimitiveType type, Color color, Quaternion rot = default)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        var mf = go.GetComponent<MeshFilter>();
        GameShaders.EnsureWhiteVertexColors(mf.sharedMesh);
        go.GetComponent<MeshRenderer>().sharedMaterial = BodyMat(color, 0.25f);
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
    public void TriggerAttack(float duration = 0.55f, bool heavy = false)
    {
        _attackDuration = Mathf.Clamp(duration, 0.30f, 0.90f);
        _heavyAttack = heavy;       // M29: сильный удар — замах выше, корпус и бёдра разворачиваются сильнее
        _attackT = 0f; // быстрый повторный удар перехватывает замах, а не ждёт конца
        _comboDir = -_comboDir; // следующий удар — по другой диагонали
        _swingLogged = false;
        _windLogged = false;
        _followLogged = false;
        _returnLogged = false;
        SwingWindupDot = 0f;
        SwingHitDot = 0f;
        SwingFollowDot = 0f;
        SwingReturnDot = 0f;
        for (int i = 0; i < 4; i++) SwingPhaseDots[i] = -1f;
    }

    // M31: замеры направления клинка по фазам удара (для -heroswingtest и отладки).
    public float SwingWindupDot { get; private set; }
    public float SwingHitDot { get; private set; }
    public float SwingFollowDot { get; private set; }
    public float SwingReturnDot { get; private set; }
    public bool Attacking => _attackT >= 0f;
    public int ComboDirection => _comboDir > 0f ? 1 : -1;

    // Совместимость с B-83: фазовые замеры последнего удара (0=замах,1=удар,2=проводка,3=возврат).
    public static readonly float[] SwingPhaseDots = new float[] { -1f, -1f, -1f, -1f };
    public static bool SwingCaptureFrames;
    private bool _windLogged, _followLogged, _returnLogged;

    private float SwordForwardDot()
    {
        if (_sword == null) return 0f;
        Vector3 tip = _sword.TransformPoint(new Vector3(0f, 0.7f, 0f));
        Vector3 flat = tip - transform.position;
        flat.y = 0f;
        return flat.sqrMagnitude > 0.0001f ? Vector3.Dot(flat.normalized, transform.forward) : 0f;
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
        // M31: риг собран лицом к +Z (как transform.forward: маэдате/нагрудник на +Z, плащ на -Z).
        // Раньше visual разворачивали на 180° — герой оказывался лицом к камере и двигался спиной вперёд,
        // а взмах уходил за его спину (жалоба «меч махает за спину»). Теперь визуал совпадает с forward.
        var visual = Empty("Visual", transform, Vector3.zero);
        visual.transform.localRotation = Quaternion.identity;

        var hipsGo = Empty("Hips", visual.transform, new Vector3(0f, HipY, 0f));
        _hips = hipsGo.transform;

        Part("Pelvis", _hips, new Vector3(0f, 0.02f, 0f), new Vector3(0.30f, 0.18f, 0.22f), PrimitiveType.Cube, Hakama);

        // Хакама: широкие шаровары (сужающийся цилиндр, широкий низ)
        var hakama = new GameObject("Hakama");
        hakama.transform.SetParent(_hips, false);
        hakama.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(10, 0.30f, 0.16f, 0.52f, 2);
        hakama.AddComponent<MeshRenderer>().sharedMaterial = ClothMat(Hakama);
        _hakama = hakama.transform;

        var torsoGo = Empty("Torso", _hips, new Vector3(0f, 0.10f, 0f));
        _torso = torsoGo.transform;

        _chestMesh = Part("Chest", _torso, new Vector3(0f, 0.24f, 0f), new Vector3(0.38f, 0.42f, 0.24f), PrimitiveType.Cube, ArmorDark).transform;
        _chestPlate1 = Part("ChestPlate1", _torso, new Vector3(0f, 0.16f, 0f), new Vector3(0.40f, 0.05f, 0.26f), PrimitiveType.Cube, ArmorRed).transform;
        _chestPlate2 = Part("ChestPlate2", _torso, new Vector3(0f, 0.30f, 0f), new Vector3(0.40f, 0.05f, 0.26f), PrimitiveType.Cube, ArmorDark).transform;
        Part("Obi", _torso, new Vector3(0f, 0.02f, 0f), new Vector3(0.40f, 0.10f, 0.26f), PrimitiveType.Cube, ArmorRed);

        // Поясные мелочи: сумка и моток верёвки — силуэт перестаёт быть «коробкой»
        Part("BeltPouch", _torso, new Vector3(0.19f, -0.01f, 0.10f), new Vector3(0.11f, 0.12f, 0.06f), PrimitiveType.Cube, new Color(0.34f, 0.24f, 0.15f));
        var ropeCoil = new GameObject("RopeCoil");
        ropeCoil.transform.SetParent(_torso, false);
        ropeCoil.transform.localPosition = new Vector3(-0.20f, 0.0f, 0.10f);
        ropeCoil.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(10, 0.055f, 0.055f, 0.10f, 1);
        ropeCoil.AddComponent<MeshRenderer>().sharedMaterial = ClothMat(new Color(0.62f, 0.54f, 0.38f));
        ropeCoil.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        // Голова + шлем-кабуто: купол, поля-визир, золотой гребень маедате, нащётник-шикоро
        var headGo = Empty("HeadPivot", _torso, new Vector3(0f, 0.50f, 0f));
        _head = headGo.transform;
        Part("Head", _head, new Vector3(0f, 0.10f, 0f), new Vector3(0.21f, 0.25f, 0.21f), PrimitiveType.Sphere, Skin)
            .GetComponent<MeshRenderer>().sharedMaterial = BodyMat(Skin, 0.5f);
        Part("KabutoDome", _head, new Vector3(0f, 0.155f, 0f), new Vector3(0.27f, 0.23f, 0.27f), PrimitiveType.Sphere, IronDark)
            .GetComponent<MeshRenderer>().sharedMaterial = MetalMat(IronDark);
        Part("KabutoBrim", _head, new Vector3(0f, 0.105f, 0.03f), new Vector3(0.37f, 0.03f, 0.37f), PrimitiveType.Cylinder, IronDark, Quaternion.Euler(-8f, 0f, 0f))
            .GetComponent<MeshRenderer>().sharedMaterial = MetalMat(IronDark);
        Part("Maedate", _head, new Vector3(0f, 0.24f, 0.115f), new Vector3(0.13f, 0.08f, 0.03f), PrimitiveType.Sphere, Gold)
            .GetComponent<MeshRenderer>().sharedMaterial = MetalMat(Gold);
        Part("MaedateTip", _head, new Vector3(0f, 0.29f, 0.02f), new Vector3(0.045f, 0.05f, 0.045f), PrimitiveType.Cube, Gold)
            .GetComponent<MeshRenderer>().sharedMaterial = MetalMat(Gold);
        var shikoro = new GameObject("KabutoShikoro");
        shikoro.transform.SetParent(_head, false);
        shikoro.transform.localPosition = new Vector3(0f, -0.01f, -0.01f);
        shikoro.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(10, 0.25f, 0.17f, 0.09f, 1);
        shikoro.AddComponent<MeshRenderer>().sharedMaterial = MetalMat(IronDark);
        _shikoro = shikoro.transform;

        // M42: отвороты кабуто (фукигаэси) и лицевая маска (мэнпо) — узнаваемый самурайский силуэт
        Part("FukigaeshiL", _head, new Vector3(0.15f, 0.095f, 0.03f), new Vector3(0.035f, 0.09f, 0.12f),
             PrimitiveType.Cube, IronDark, Quaternion.Euler(0f, 0f, -16f))
            .GetComponent<MeshRenderer>().sharedMaterial = MetalMat(IronDark);
        Part("FukigaeshiR", _head, new Vector3(-0.15f, 0.095f, 0.03f), new Vector3(0.035f, 0.09f, 0.12f),
             PrimitiveType.Cube, IronDark, Quaternion.Euler(0f, 0f, 16f))
            .GetComponent<MeshRenderer>().sharedMaterial = MetalMat(IronDark);
        Part("Menpo", _head, new Vector3(0f, 0.05f, 0.092f), new Vector3(0.15f, 0.085f, 0.055f),
             PrimitiveType.Cube, ArmorDark, Quaternion.Euler(-6f, 0f, 0f))
            .GetComponent<MeshRenderer>().sharedMaterial = MetalMat(IronDark);

        // M42: ножны (сая) на левом бедре — силуэт перестаёт быть симметричным
        var saya = new GameObject("Saya");
        saya.transform.SetParent(_hips, false);
        saya.transform.localPosition = new Vector3(0.185f, -0.02f, -0.03f);
        saya.transform.localRotation = Quaternion.Euler(-118f, 0f, -6f);
        saya.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(8, 0.032f, 0.022f, 0.70f, 1);
        saya.AddComponent<MeshRenderer>().sharedMaterial = BodyMat(SayaBlack, 0.75f);
        _saya = saya.transform;
        Part("SayaKurigata", _hips, new Vector3(0.215f, -0.015f, -0.03f), new Vector3(0.03f, 0.05f, 0.05f),
             PrimitiveType.Cube, Gold).GetComponent<MeshRenderer>().sharedMaterial = MetalMat(Gold);

        // Руки: плечо → локоть → кисть
        _shoulderL = Empty("ShoulderL", _torso, new Vector3(0.26f, 0.42f, 0f)).transform;
        _shoulderR = Empty("ShoulderR", _torso, new Vector3(-0.26f, 0.42f, 0f)).transform;
        BuildArm(_shoulderL, "L");
        BuildArm(_shoulderR, "R");

        // Наплечники (содэ)
        _sodeL = Part("SodeL", _torso, new Vector3(0.27f, 0.47f, 0f), new Vector3(0.14f, 0.09f, 0.20f), PrimitiveType.Cube, ArmorRed).transform;
        _sodeR = Part("SodeR", _torso, new Vector3(-0.27f, 0.47f, 0f), new Vector3(0.14f, 0.09f, 0.20f), PrimitiveType.Cube, ArmorRed).transform;

        // Плащ-лохмотья: три полосы разной длины за спиной, колышутся на бегу
        _capePivot = Empty("Cape", _torso, new Vector3(0f, 0.44f, -0.15f)).transform;
        float[] capeLen = { 0.66f, 0.80f, 0.58f };
        for (int i = 0; i < 3; i++)
        {
            var strip = Part("CapeStrip" + i, _capePivot,
                new Vector3((i - 1) * 0.145f, -capeLen[i] * 0.5f, (i - 1) * 0.014f),
                new Vector3(0.14f, capeLen[i], 0.022f), PrimitiveType.Cube, new Color(0.30f, 0.20f, 0.15f));
            strip.transform.localRotation = Quaternion.Euler(0f, 0f, (i - 1) * 3.5f);
            strip.GetComponent<MeshRenderer>().sharedMaterial = ClothMat(new Color(0.30f, 0.20f, 0.15f) * (0.88f + i * 0.08f));
            _capeStrips.Add(strip.transform);
        }

        // --- броня: дополнительные слои, видимость включает RefreshArmorVisual ---
        var trim = Empty("ArmorTrim", _torso, Vector3.zero);
        _armorTrim = trim.transform;
        Part("TrimBar1", trim.transform, new Vector3(0f, 0.20f, 0.125f), new Vector3(0.34f, 0.02f, 0.01f), PrimitiveType.Cube, Gold);
        Part("TrimBar2", trim.transform, new Vector3(0f, 0.31f, 0.125f), new Vector3(0.34f, 0.02f, 0.01f), PrimitiveType.Cube, Gold);
        Part("TrimBarV", trim.transform, new Vector3(0f, 0.255f, 0.125f), new Vector3(0.02f, 0.13f, 0.01f), PrimitiveType.Cube, Gold);
        foreach (var mr in trim.GetComponentsInChildren<MeshRenderer>())
            mr.sharedMaterial = MetalMat(Gold);
        trim.SetActive(false);

        var skirt = new GameObject("ArmorSkirt");
        skirt.transform.SetParent(_hips, false);
        skirt.transform.localPosition = new Vector3(0f, -0.10f, 0f);
        skirt.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(12, 0.35f, 0.30f, 0.32f, 1);
        skirt.AddComponent<MeshRenderer>().sharedMaterial = MetalMat(new Color(0.38f, 0.40f, 0.43f));
        _armorSkirt = skirt.transform;
        skirt.SetActive(false);

        _armorShoulderL = Part("ArmorShoulderL", _torso, new Vector3(0.29f, 0.535f, 0f), new Vector3(0.20f, 0.06f, 0.24f), PrimitiveType.Cube, new Color(0.38f, 0.40f, 0.43f)).transform;
        _armorShoulderR = Part("ArmorShoulderR", _torso, new Vector3(-0.29f, 0.535f, 0f), new Vector3(0.20f, 0.06f, 0.24f), PrimitiveType.Cube, new Color(0.38f, 0.40f, 0.43f)).transform;
        _armorShoulderL.gameObject.SetActive(false);
        _armorShoulderR.gameObject.SetActive(false);

        // Оружие в правой руке (правая сторона при взгляде по +Z — это -X).
        // Модель строится в RefreshWeaponVisual по текущей экипировке (Tab/добыча).
        var swordGo = Empty("Weapon", _elbowL, new Vector3(0f, -0.29f, 0.03f));
        _sword = swordGo.transform;

        // Ноги: бедро → колено → голень → ступня
        _hipL = Empty("HipL", _hips, new Vector3(0.13f, 0f, 0f)).transform;
        _hipR = Empty("HipR", _hips, new Vector3(-0.13f, 0f, 0f)).transform;
        BuildLeg(_hipL, "L");
        BuildLeg(_hipR, "R");

        // Наколенники включаются на высокой броне
        _armorKneeL = Part("KneePlateL", _kneeL, new Vector3(0f, -0.05f, 0.075f), new Vector3(0.14f, 0.14f, 0.05f), PrimitiveType.Cube, new Color(0.38f, 0.40f, 0.43f)).transform;
        _armorKneeR = Part("KneePlateR", _kneeR, new Vector3(0f, -0.05f, 0.075f), new Vector3(0.14f, 0.14f, 0.05f), PrimitiveType.Cube, new Color(0.38f, 0.40f, 0.43f)).transform;
        _armorKneeL.gameObject.SetActive(false);
        _armorKneeR.gameObject.SetActive(false);
    }

    private void BuildArm(Transform shoulder, string side)
    {
        Limb("UpperArm" + side, shoulder, 0.28f, 0.055f, ArmorDark);
        var elbow = Empty("Elbow" + side, shoulder, new Vector3(0f, -0.28f, 0f)).transform;
        Limb("Forearm" + side, elbow, 0.26f, 0.048f, ArmorDark);
        // M42: наруч (котэ) — пластина на предплечье, видимость по броне
        var kote = Part("Kote" + side, elbow, new Vector3(0f, -0.12f, 0.048f),
                        new Vector3(0.10f, 0.18f, 0.032f), PrimitiveType.Cube, ArmorDark);
        kote.GetComponent<MeshRenderer>().sharedMaterial = MetalMat(ArmorDark);
        if (side == "L") _koteL = kote.transform; else _koteR = kote.transform;
        Part("Hand" + side, elbow, new Vector3(0f, -0.29f, 0f), new Vector3(0.07f, 0.09f, 0.06f), PrimitiveType.Cube, Skin)
            .GetComponent<MeshRenderer>().sharedMaterial = BodyMat(Skin, 0.5f);
        if (side == "L") _elbowL = elbow; else _elbowR = elbow;
    }

    /// <summary>
    /// Перестроить модель оружия под текущую экипировку: клинки смотрят вперёд-вниз,
    /// древковое оружие держится горизонтально. Вызывается при смене оружия.
    /// </summary>
    private void RefreshWeaponVisual()
    {
        if (_sword == null) return;
        _weaponVisualId = Equipment.WeaponId;

        // Сносим прежние детали (Destroy отложен, поэтому сразу отвязываем)
        for (int i = _sword.childCount - 1; i >= 0; i--)
        {
            var child = _sword.GetChild(i).gameObject;
            child.transform.SetParent(null, false);
            Destroy(child);
        }

        bool polearm = _weaponVisualId == "spear" || _weaponVisualId == "staff" || _weaponVisualId == "naginata";
        _sword.localRotation = Quaternion.Euler(polearm ? -84f : 188f, 0f, 0f);

        switch (_weaponVisualId)
        {
            case "wakizashi":
                AddBlade(0.50f, 0.026f, 0.018f, Steel);
                AddHilt(0.15f);
                break;
            case "sickle":
                Part("Tsuka", _sword, new Vector3(0f, -0.12f, 0f), new Vector3(0.03f, 0.24f, 0.03f), PrimitiveType.Cube, WoodShaft);
                Part("SickleBlade", _sword, new Vector3(0.10f, 0.02f, 0f), new Vector3(0.52f, 0.035f, 0.10f), PrimitiveType.Cube, Steel, Quaternion.Euler(0f, 0f, 32f));
                break;
            case "spear":
                AddPolearm(1.55f, 0.022f, WoodShaft, 0.30f, Steel);
                break;
            case "staff":
                AddPolearm(1.90f, 0.026f, WoodShaft, 0f, Steel);
                Part("StaffCap", _sword, new Vector3(0f, 1.23f, 0f), new Vector3(0.06f, 0.05f, 0.06f), PrimitiveType.Cube, Gold);
                break;
            case "naginata":
                AddPolearm(1.45f, 0.026f, WoodShaft, 0.55f, Steel);
                break;
            case "guardian_blade":
                AddBlade(0.80f, 0.034f, 0.022f, GoldSteel);
                AddHilt(0.22f);
                break;
            case "hammer":
                Part("Handle", _sword, new Vector3(0f, 0.30f, 0f), new Vector3(0.05f, 0.72f, 0.05f), PrimitiveType.Cube, WoodShaft);
                Part("Head", _sword, new Vector3(0f, 0.72f, 0f), new Vector3(0.26f, 0.16f, 0.18f), PrimitiveType.Cube, Steel);
                Part("HeadBand", _sword, new Vector3(0f, 0.72f, 0f), new Vector3(0.28f, 0.05f, 0.20f), PrimitiveType.Cube, Gold);
                break;
            case "katana":
                AddBlade(0.72f, 0.030f, 0.020f, Steel);
                AddHilt(0.20f);
                break;
            default: // katana_rusty и неизвестные
                AddBlade(0.72f, 0.030f, 0.020f, RustBlade);
                AddHilt(0.20f);
                break;
        }
    }

    private void AddBlade(float length, float r0, float r1, Color color)
    {
        var go = new GameObject("Blade");
        go.transform.SetParent(_sword, false);
        go.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(8, r0, r1, length, 1);
        go.AddComponent<MeshRenderer>().sharedMaterial = MetalMat(color);
    }

    private void AddHilt(float length)
    {
        Part("Tsuka", _sword, new Vector3(0f, -length * 0.5f + 0.01f, 0f),
             new Vector3(0.035f, length, 0.035f), PrimitiveType.Cube, ArmorRed);
        Part("Tsuba", _sword, new Vector3(0f, -0.005f, 0f),
             new Vector3(0.09f, 0.02f, 0.09f), PrimitiveType.Cylinder, Steel)
            .GetComponent<MeshRenderer>().sharedMaterial = MetalMat(Steel);
    }

    /// <summary>Древко: хват ближе к комлю, наконечник — впереди.</summary>
    private void AddPolearm(float length, float radius, Color shaftColor, float tipLength, Color tipColor)
    {
        var shaft = new GameObject("Shaft");
        shaft.transform.SetParent(_sword, false);
        shaft.transform.localPosition = new Vector3(0f, -length * 0.35f, 0f);
        shaft.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(8, radius, radius, length, 1);
        shaft.AddComponent<MeshRenderer>().sharedMaterial = BodyMat(shaftColor, 0.75f);

        if (tipLength <= 0f) return;

        var tip = new GameObject("Tip");
        tip.transform.SetParent(_sword, false);
        tip.transform.localPosition = new Vector3(0f, length * 0.65f, 0f);
        tip.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.TaperedCylinder(8, radius * 2.4f, 0.006f, tipLength, 1);
        tip.AddComponent<MeshRenderer>().sharedMaterial = MetalMat(tipColor);
    }

    /// <summary>
    /// Переодеть героя под текущую броню: цвет и «металличность» нагрудника, наплечников,
    /// шлема, плаща; включаются наколенники, юбка-подол и золотая отделка на высоких тирах.
    /// Вызывается при смене брони (Tab / добыча / крафт).
    /// </summary>
    private void RefreshArmorVisual()
    {
        if (_chestMesh == null) return;
        _armorVisualId = Equipment.ArmorId;

        Color chest, plate, sode, cape;
        bool heavy, trimOn, kneeOn;
        switch (_armorVisualId)
        {
            case "leather":
                chest = new Color(0.42f, 0.28f, 0.16f);
                plate = new Color(0.30f, 0.20f, 0.12f);
                sode = new Color(0.38f, 0.26f, 0.15f);
                cape = new Color(0.36f, 0.26f, 0.16f);
                heavy = false; trimOn = false; kneeOn = false;
                break;
            case "padded":
                chest = new Color(0.34f, 0.33f, 0.27f);
                plate = new Color(0.27f, 0.26f, 0.21f);
                sode = new Color(0.33f, 0.32f, 0.26f);
                cape = new Color(0.30f, 0.30f, 0.24f);
                heavy = false; trimOn = false; kneeOn = false;
                break;
            case "chain":
                chest = new Color(0.42f, 0.44f, 0.47f);
                plate = new Color(0.30f, 0.32f, 0.35f);
                sode = new Color(0.36f, 0.38f, 0.41f);
                cape = new Color(0.22f, 0.23f, 0.26f);
                heavy = true; trimOn = false; kneeOn = false;
                break;
            case "scale":
                chest = new Color(0.34f, 0.38f, 0.34f);
                plate = new Color(0.26f, 0.30f, 0.27f);
                sode = new Color(0.31f, 0.35f, 0.31f);
                cape = new Color(0.24f, 0.28f, 0.23f);
                heavy = true; trimOn = false; kneeOn = false;
                break;
            case "lacquer":
                chest = new Color(0.52f, 0.13f, 0.12f);
                plate = new Color(0.30f, 0.08f, 0.08f);
                sode = new Color(0.48f, 0.11f, 0.10f);
                cape = new Color(0.40f, 0.12f, 0.10f);
                heavy = true; trimOn = true; kneeOn = true;
                break;
            case "plate":
                chest = new Color(0.22f, 0.23f, 0.29f);
                plate = new Color(0.52f, 0.13f, 0.12f);
                sode = new Color(0.45f, 0.11f, 0.10f);
                cape = new Color(0.16f, 0.17f, 0.22f);
                heavy = true; trimOn = true; kneeOn = true;
                break;
            default: // лохмотья
                chest = ArmorDark;
                plate = ArmorRed;
                sode = ArmorRed;
                cape = new Color(0.30f, 0.20f, 0.15f);
                heavy = false; trimOn = false; kneeOn = false;
                break;
        }

        bool rags = string.IsNullOrEmpty(_armorVisualId) || _armorVisualId == "rags";
        float surf = heavy ? 1f : (rags ? 0f : 0.25f);
        _chestMesh.GetComponent<MeshRenderer>().sharedMaterial = BodyMat(chest, surf);
        _chestPlate1.GetComponent<MeshRenderer>().sharedMaterial = BodyMat(plate, surf);
        _chestPlate2.GetComponent<MeshRenderer>().sharedMaterial = BodyMat(chest * 0.9f, surf);
        _sodeL.GetComponent<MeshRenderer>().sharedMaterial = BodyMat(sode, surf);
        _sodeR.GetComponent<MeshRenderer>().sharedMaterial = BodyMat(sode, surf);
        if (_shikoro != null)
            _shikoro.GetComponent<MeshRenderer>().sharedMaterial = BodyMat(plate, surf);

        if (_armorTrim != null) _armorTrim.gameObject.SetActive(trimOn);
        if (_armorSkirt != null)
        {
            _armorSkirt.gameObject.SetActive(heavy);
            _armorSkirt.GetComponent<MeshRenderer>().sharedMaterial = BodyMat(plate, 1f);
        }
        if (_armorShoulderL != null)
        {
            _armorShoulderL.gameObject.SetActive(heavy);
            _armorShoulderR.gameObject.SetActive(heavy);
            _armorShoulderL.GetComponent<MeshRenderer>().sharedMaterial = BodyMat(sode * 1.1f, 1f);
            _armorShoulderR.GetComponent<MeshRenderer>().sharedMaterial = BodyMat(sode * 1.1f, 1f);
        }
        if (_armorKneeL != null)
        {
            _armorKneeL.gameObject.SetActive(kneeOn);
            _armorKneeR.gameObject.SetActive(kneeOn);
            _armorKneeL.GetComponent<MeshRenderer>().sharedMaterial = BodyMat(plate, 1f);
            _armorKneeR.GetComponent<MeshRenderer>().sharedMaterial = BodyMat(plate, 1f);
        }

        // M42: наручи и щитки голени — только в броне (в лохмотьях их нет), цвет от тира брони
        if (_koteL != null)
        {
            _koteL.gameObject.SetActive(!rags);
            _koteR.gameObject.SetActive(!rags);
            Material guardMat = BodyMat(plate, heavy ? 1f : 0.25f);
            _koteL.GetComponent<MeshRenderer>().sharedMaterial = guardMat;
            _koteR.GetComponent<MeshRenderer>().sharedMaterial = guardMat;
        }
        if (_shinGuardL != null)
        {
            _shinGuardL.gameObject.SetActive(!rags);
            _shinGuardR.gameObject.SetActive(!rags);
            Material shinMat = BodyMat(heavy ? plate : chest, heavy ? 1f : 0.25f);
            _shinGuardL.GetComponent<MeshRenderer>().sharedMaterial = shinMat;
            _shinGuardR.GetComponent<MeshRenderer>().sharedMaterial = shinMat;
        }
        if (_saya != null)
            _saya.GetComponent<MeshRenderer>().sharedMaterial = BodyMat(SayaBlack, 0.75f);

        for (int i = 0; i < _capeStrips.Count; i++)
        {
            var renderer = _capeStrips[i].GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = ClothMat(cape * (0.92f + i * 0.05f));
        }
    }

    private void BuildLeg(Transform hip, string side)
    {
        Limb("Thigh" + side, hip, ThighLen, 0.075f, Hakama);
        var knee = Empty("Knee" + side, hip, new Vector3(0f, -ThighLen, 0f)).transform;
        Limb("Shin" + side, knee, ShinLen, 0.062f, ArmorDark);
        // M42: голеностоп на отдельном пивоте — ступня перекатывается с пятки на носок
        var ankle = Empty("Ankle" + side, knee, new Vector3(0f, -ShinLen, 0f)).transform;
        Part("Foot" + side, ankle, new Vector3(0f, -0.035f, 0.055f), new Vector3(0.105f, 0.07f, 0.23f), PrimitiveType.Cube, SayaBlack);
        Part("Sandal" + side, ankle, new Vector3(0f, -0.072f, 0.055f), new Vector3(0.115f, 0.022f, 0.245f),
             PrimitiveType.Cube, new Color(0.62f, 0.54f, 0.38f))
            .GetComponent<MeshRenderer>().sharedMaterial = ClothMat(new Color(0.62f, 0.54f, 0.38f));
        // M42: щиток голени (сунэатэ) — металлическая пластина спереди
        var shinGuard = Part("ShinGuard" + side, knee, new Vector3(0f, -ShinLen * 0.5f, 0.06f),
                             new Vector3(0.11f, ShinLen * 0.72f, 0.035f), PrimitiveType.Cube, ArmorDark);
        shinGuard.GetComponent<MeshRenderer>().sharedMaterial = MetalMat(ArmorDark);
        if (side == "L") { _kneeL = knee; _footL = ankle; _shinGuardL = shinGuard.transform; }
        else { _kneeR = knee; _footR = ankle; _shinGuardR = shinGuard.transform; }
    }

    private void Update()    {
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

        // Приземление: короткое приседание, чтобы прыжок ощущался весомым
        if (_airPrev > 0.35f && _air < 0.15f) _landDip = 1f;
        _airPrev = _air;
        _landDip = Mathf.MoveTowards(_landDip, 0f, dt * 3.5f);

        // Наклон в повороте: корпус «закладывает» вираж
        float yawNow = transform.eulerAngles.y;
        float yawDelta = Mathf.DeltaAngle(_lastYaw, yawNow);
        _lastYaw = yawNow;
        _turnLean = Mathf.Lerp(_turnLean, Mathf.Clamp(-yawDelta * 0.8f, -12f, 12f), 1f - Mathf.Exp(-6f * dt));

        _time += dt;

        // Смена оружия/брони (Tab, добыча, крафт) — модель обновляется сразу
        if (_weaponVisualId != Equipment.WeaponId) RefreshWeaponVisual();
        if (_armorVisualId != Equipment.ArmorId) RefreshArmorVisual();

        // Стойка блока зависит от ввода в SwordCombat
        if (_combat == null) _combat = GetComponent<SwordCombat>();
        _blocking = _combat != null && _combat.IsBlocking;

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
            {
                if (PlayerController.WaterDepth > 0.3f)
                {
                    // брод: глухой шлепок и брызги у ног
                    GameAudio.Footstep(transform.position, "water", 0.5f);
                    BloodFX.Burst(transform.position + Vector3.up * 0.15f,
                                  new Color(0.72f, 0.82f, 0.88f), 5, 1.4f);
                }
                else
                    GameAudio.Footstep(transform.position, GameAudio.SurfaceAt(transform.position), 0.42f);
            }
        }

        // Сглаживание амплитуд (переходы без рывков)
        float k = 1f - Mathf.Exp(-6f * dt);
        _legAmp = Mathf.Lerp(_legAmp, Mathf.Lerp(20f, 46f, gait), k);
        _armAmp = Mathf.Lerp(_armAmp, Mathf.Lerp(16f, 42f, gait), k);
        _lean = Mathf.Lerp(_lean, gait * 11f, k);

        Animate(gait);
    }

    /// <summary>
    /// Направить плечо и предплечье по заданным направлениям в системе корпуса.
    /// Рука в rest-позе «висит» по -Y, поэтому поворот плеча — это FromToRotation(down, dir),
    /// а локоть добирает оставшийся угол. wristRoll крутит кисть вокруг предплечья.
    /// </summary>
    private void SetSwordArm(Vector3 upperDir, Vector3 foreDir, float wristRoll)
    {
        if (upperDir.sqrMagnitude < 1e-6f || foreDir.sqrMagnitude < 1e-6f) return;
        upperDir.Normalize();
        foreDir.Normalize();

        Quaternion shoulder = Quaternion.FromToRotation(Vector3.down, upperDir);
        Vector3 localFore = Quaternion.Inverse(shoulder) * foreDir;
        Quaternion elbow = Quaternion.AngleAxis(wristRoll, Vector3.down) *
                           Quaternion.FromToRotation(Vector3.down, localFore);

        _shoulderL.localRotation = shoulder;
        _elbowL.localRotation = elbow;
    }

    private void Animate(float gait)
    {
        float s = Mathf.Sin(_phase);
        float c = Mathf.Cos(_phase);
        float air = _air;
        float idle = 1f - gait;

        // ---- Ноги: качание в противофазе, колено сгибается на маховой фазе ----
        float kneeAmp = Mathf.Lerp(28f, 65f, gait);
        float bendL = Mathf.Max(0f, -c) * kneeAmp + 4f;
        float bendR = Mathf.Max(0f, c) * kneeAmp + 4f;
        _hipL.localRotation = Quaternion.Euler(s * _legAmp + air * 22f, 0f, 0f);
        _hipR.localRotation = Quaternion.Euler(-s * _legAmp + air * 22f, 0f, 0f);
        _kneeL.localRotation = Quaternion.Euler(bendL + air * 34f + _landDip * 22f, 0f, 0f);
        _kneeR.localRotation = Quaternion.Euler(bendR + air * 34f + _landDip * 22f, 0f, 0f);

        // M42: перекат ступни — на замахе носок вверх, на толчке вниз, в воздухе носки тянутся
        if (_footL != null)
        {
            _footL.localRotation = Quaternion.Euler(Mathf.Clamp(c * 16f * gait, -15f, 12f) + air * 26f - _landDip * 6f, 0f, 0f);
            _footR.localRotation = Quaternion.Euler(Mathf.Clamp(-c * 16f * gait, -15f, 12f) + air * 26f - _landDip * 6f, 0f, 0f);
        }

        // ---- Руки: противофазно одноимённой ноге, локоть чуть подогнут ----
        float elbowBend = Mathf.Lerp(16f, 38f, gait);
        float armOut = Mathf.Lerp(3f, 8f, gait) + _landDip * 14f;   // M42: на приземлении руки чуть в стороны
        float idleSway = Mathf.Sin(_time * 1.25f) * 1.4f * idle;
        _shoulderL.localRotation = Quaternion.Euler(-s * _armAmp - air * 26f + idleSway, 0f, armOut);
        _shoulderR.localRotation = Quaternion.Euler(s * _armAmp - air * 26f - idleSway, 0f, -armOut);
        _elbowL.localRotation = Quaternion.Euler(-elbowBend - Mathf.Max(0f, s) * 10f - air * 18f - _landDip * 10f, 0f, 0f);
        _elbowR.localRotation = Quaternion.Euler(-elbowBend - Mathf.Max(0f, -s) * 10f - air * 18f - _landDip * 10f, 0f, 0f);

        // ---- Корпус: наклон вперёд при беге, скрутка бёдер и плеч в противофазе, крен в повороте ----
        float hipTwist = s * 5.5f * gait;
        float torsoTwist = -s * 6.5f * gait;
        float idleWeight = Mathf.Sin(_time * 0.8f) * idle;
        _torso.localRotation = Quaternion.Euler(_lean + air * 6f + _landDip * 4f, torsoTwist,
                                                s * 1.6f * gait + idleWeight * 1.3f + _turnLean * 0.35f);
        _hips.localRotation = Quaternion.Euler(0f, hipTwist, s * 2.2f * gait + _turnLean);

        Vector3 hp = _hips.localPosition;
        hp.x = s * 0.024f * gait + idleWeight * 0.012f;  // M42: перенос веса на опорную ногу
        hp.y = HipY + Mathf.Abs(s) * Mathf.Lerp(0.015f, 0.055f, gait) - 0.02f * gait
               - _landDip * 0.10f + idleWeight * 0.004f;
        hp.z = 0f; // подшаг задаёт только удар
        _hips.localPosition = hp;

        // Дыхание в покое: грудная клетка медленно пульсирует
        float breath = 1f + 0.018f * Mathf.Sin(_time * 1.7f) * idle;
        _chestMesh.localScale = new Vector3(0.38f * breath, 0.42f, 0.24f * breath);

        // Голова смотрит вперёд (компенсирует скрутку корпуса), в покое медленно оглядывается
        _head.localRotation = Quaternion.Euler(-_lean * 0.6f + Mathf.Sin(_phase * 2f) * 1.2f * gait,
                                                -torsoTwist * 0.75f + Mathf.Sin(_time * 0.35f) * 5f * idle,
                                                -s * 1.4f * gait - _turnLean * 0.45f);

        // ---- Удар мечом: замах → рубящий проход → проводка → возврат в стойку ----
        // Рука ведётся не «углами», а направлениями плеча и предплечья (мини-2-bone IK):
        // замах за голову вправо-назад, затем диагональный разрез влево-вниз с
        // разворотом бёдер и корпуса. Так клинок идёт по дуге, а не «мельницей».
        if (_attackT >= 0f)
        {
            float t = Mathf.Clamp01(_attackT / _attackDuration);

            const float WindupEnd = 0.28f;   // замах
            const float CutEnd = HitPhase;   // рубящий проход: клинок приходит в цель
            const float FollowEnd = 0.62f;   // проводка

            // Замах уводим В СТОРОНУ (вправо-вверх), а не перед лицом: игрок смотрит
            // герою в спину, и клинок должен читаться сбоку от силуэта, а не пропадать за телом.
            // M31: локальные оси визуала теперь совпадают с героем: +Z = вперёд, +X = вправо (правая рука с мечом).
            Vector3 uIdle = new Vector3(0.22f, -1f, -0.02f);
            Vector3 fIdle = new Vector3(0.08f, -1f, 0.14f);
            // M29: сильный удар — отдельная, более тяжёлая дуга: замах выше над головой,
            // рубящий проход круче вниз, проводка глубже; обычный удар без изменений.
            Vector3 uWind = _heavyAttack ? new Vector3(0.10f, 0.50f, 0.86f) : new Vector3(0.30f, 0.35f, 0.88f);   // плечо вперёд-вверх
            Vector3 fWind = _heavyAttack ? new Vector3(-0.12f, 0.78f, 0.68f) : new Vector3(-0.10f, 0.72f, 0.68f); // клинок поднят вперёд-вверх, перед героем
            Vector3 uCut = _heavyAttack ? new Vector3(0.04f, -0.45f, 0.86f) : new Vector3(0.08f, -0.20f, 0.92f);   // рука выносится вперёд-вниз
            Vector3 fCut = _heavyAttack ? new Vector3(-0.06f, -0.56f, 0.92f) : new Vector3(-0.12f, -0.36f, 0.93f); // клинок рубит вниз-влево-вперёд, оставаясь впереди
            Vector3 uFollow = _heavyAttack ? new Vector3(-0.22f, -0.65f, 0.72f) : new Vector3(-0.32f, -0.48f, 0.74f);
            Vector3 fFollow = _heavyAttack ? new Vector3(-0.26f, -0.64f, 0.74f) : new Vector3(-0.42f, -0.48f, 0.78f);

            float yawW = _heavyAttack ? 8f : 5f, yawC = _heavyAttack ? -4f : -1f, yawF = _heavyAttack ? -10f : -6f;
            float leanW = _heavyAttack ? -10f : -5f, leanC = _heavyAttack ? 19f : 12f, leanF = _heavyAttack ? 13f : 8f;
            float shiftW = _heavyAttack ? -0.07f : -0.05f, shiftC = _heavyAttack ? 0.12f : 0.08f, shiftF = _heavyAttack ? 0.09f : 0.06f;
            float sideW = _heavyAttack ? 6f : 4f, sideC = _heavyAttack ? -8f : -6f, sideF = _heavyAttack ? -10f : -8f;

            Vector3 upper, fore;
            float torsoYaw, hipsYaw, lean, hipShift, sideLean;

            if (t < WindupEnd)
            {
                float u = EaseOutCubic(t / WindupEnd);
                upper = Vector3.Slerp(uIdle, uWind, u);
                fore = Vector3.Slerp(fIdle, fWind, u);
                torsoYaw = Mathf.Lerp(0f, yawW, u);
                hipsYaw = Mathf.Lerp(0f, yawW * 0.4f, u);
                lean = Mathf.Lerp(0f, leanW, u);
                hipShift = Mathf.Lerp(0f, shiftW, u);
                sideLean = Mathf.Lerp(0f, sideW, u);
            }
            else if (t < CutEnd)
            {
                float u = (t - WindupEnd) / (CutEnd - WindupEnd);
                float swing = EaseInQuad(u);
                float hips = EaseOutQuad(Mathf.Clamp01(u * 1.6f));
                upper = Vector3.Slerp(uWind, uCut, swing);
                fore = Vector3.Slerp(fWind, fCut, swing);
                torsoYaw = Mathf.Lerp(yawW, yawC, Mathf.Clamp01(u * 1.15f));
                hipsYaw = Mathf.Lerp(yawW * 0.4f, yawC * 0.45f, hips);
                lean = Mathf.Lerp(leanW, leanC, swing);
                hipShift = Mathf.Lerp(shiftW, shiftC, hips);
                sideLean = Mathf.Lerp(sideW, sideC, hips);
            }
            else if (t < FollowEnd)
            {
                float u = EaseOutQuad((t - CutEnd) / (FollowEnd - CutEnd));
                upper = Vector3.Slerp(uCut, uFollow, u);
                fore = Vector3.Slerp(fCut, fFollow, u);
                torsoYaw = Mathf.Lerp(yawC, yawF, u);
                hipsYaw = Mathf.Lerp(yawC * 0.45f, yawF * 0.45f, u);
                lean = Mathf.Lerp(leanC, leanF, u);
                hipShift = Mathf.Lerp(shiftC, shiftF, u);
                sideLean = Mathf.Lerp(sideC, sideF, u);
            }
            else
            {
                float u = EaseInOutSine((t - FollowEnd) / (1f - FollowEnd));
                upper = Vector3.Slerp(uFollow, uIdle, u);
                fore = Vector3.Slerp(fFollow, fIdle, u);
                torsoYaw = Mathf.Lerp(yawF, 0f, u);
                hipsYaw = Mathf.Lerp(yawF * 0.45f, 0f, u);
                lean = Mathf.Lerp(leanF, 0f, u);
                hipShift = Mathf.Lerp(shiftF, 0f, u);
                sideLean = Mathf.Lerp(sideF, 0f, u);
            }

            // Комбо: каждый следующий удар — по другой диагонали
            if (_comboDir < 0f)
            {
                upper.x = -upper.x;
                fore.x = -fore.x;
                torsoYaw = -torsoYaw;
                hipsYaw = -hipsYaw;
                sideLean = -sideLean;
            }

            SetSwordArm(upper, fore, 0f);

            // Вторая рука — противовес: на замахе у корпуса, на проходе уходит назад
            float counter = Mathf.Clamp01(t / CutEnd);
            _shoulderR.localRotation = Quaternion.Euler(-18f + 44f * counter, 0f, 18f - 12f * counter);
            _elbowR.localRotation = Quaternion.Euler(-26f - 22f * counter, 0f, 0f);

            _torso.localRotation = Quaternion.Euler(_lean + air * 6f + lean, torsoYaw, sideLean);
            _hips.localRotation = Quaternion.Euler(0f, hipsYaw, 0f);
            _head.localRotation = Quaternion.Euler(-torsoYaw * 0.10f + lean * 0.25f, -torsoYaw * 0.45f, 0f);

            // Стойка: колени чуть сгибаются, бёдра просаживаются в фазе разреза (сильный удар — глубже)
            float stance = Mathf.Sin(t * Mathf.PI);
            float stanceKnee = _heavyAttack ? 1.5f : 1f;
            _kneeL.localRotation = Quaternion.Euler(bendL + 10f * stance * stanceKnee, 0f, 0f);
            _kneeR.localRotation = Quaternion.Euler(bendR + 14f * stance * stanceKnee, 0f, 0f);

            Vector3 hipsPos = _hips.localPosition;
            hipsPos.z = hipShift;
            hipsPos.y -= stance * (_heavyAttack ? 0.06f : 0.035f);
            _hips.localPosition = hipsPos;

            // M31: замеры направления клинка по фазам: замах, удар, проводка, возврат.
            if (_sword != null)
            {
                float fdot = SwordForwardDot();

                if (!_windLogged && t >= WindupEnd)
                {
                    _windLogged = true;
                    SwingWindupDot = fdot;
                    SwingPhaseDots[0] = fdot;
                }

                // Диагностика направления удара: куда смотрит клинок относительно «вперёд»
                if (!_swingLogged && t >= HitPhase)
                {
                    _swingLogged = true;
                    SwingHitDot = fdot;
                    SwingPhaseDots[1] = fdot;
                    Vector3 tip = _sword.TransformPoint(new Vector3(0f, 0.7f, 0f));
                    Vector3 rigLocal = _hips.InverseTransformPoint(tip);
                    Debug.Log($"[Rig] удар: клинок впереди = {fdot:0.00}, " +
                              $"upper=({upper.x:0.00},{upper.y:0.00},{upper.z:0.00}), " +
                              $"tipRig=({rigLocal.x:0.00},{rigLocal.y:0.00},{rigLocal.z:0.00}), t={t:0.00}" +
                              (_heavyAttack ? " (сильный)" : ""));
                }

                if (!_followLogged && t >= 0.55f)
                {
                    _followLogged = true;
                    SwingFollowDot = fdot;
                    SwingPhaseDots[2] = fdot;
                }

                if (!_returnLogged && t >= 0.80f)
                {
                    _returnLogged = true;
                    SwingReturnDot = fdot;
                    SwingPhaseDots[3] = fdot;
                }
            }
        }

        // ---- Стойка блока: клинок поперёк корпуса, вторая рука поддерживает ----
        if (_blocking && _attackT < 0f)
        {
            _shoulderL.localRotation = Quaternion.Euler(-100f, 0f, 22f);
            _elbowL.localRotation = Quaternion.Euler(-42f, 0f, 0f);
            _shoulderR.localRotation = Quaternion.Euler(-34f, 0f, -26f);
            _elbowR.localRotation = Quaternion.Euler(-64f, 0f, 0f);
            _torso.localRotation = Quaternion.Euler(_lean * 0.5f, 8f, 0f);
        }

        // ---- Нокаут: герой лежит на земле, пока не очнётся ----
        float downed = Knockout.Visual;
        if (downed > 0.01f)
        {
            _torso.localRotation = Quaternion.Euler(86f, 0f, 8f * downed);
            _hips.localRotation = Quaternion.Euler(-6f, 0f, 14f * downed);

            Vector3 dp = _hips.localPosition;
            dp.y = HipY - 0.62f * downed;
            dp.z = 0f;
            _hips.localPosition = dp;

            _hipL.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            _hipR.localRotation = Quaternion.Euler(-6f, 0f, 0f);
            _kneeL.localRotation = Quaternion.Euler(38f, 0f, 0f);
            _kneeR.localRotation = Quaternion.Euler(14f, 0f, 0f);

            _shoulderL.localRotation = Quaternion.Euler(-118f, 0f, 34f);
            _shoulderR.localRotation = Quaternion.Euler(-104f, 0f, -28f);
            _elbowL.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            _elbowR.localRotation = Quaternion.Euler(-16f, 0f, 0f);

            _head.localRotation = Quaternion.Euler(-30f, 28f * downed, 0f);
            return;
        }

        // ---- Плавание: корпус почти горизонтально, руки гребут, ноги бьют ----
        if (PlayerController.Swimming)
        {
            float t = _time * 6f;
            float roll = Mathf.Sin(t * 0.5f) * 4f;

            _torso.localRotation = Quaternion.Euler(62f, 0f, roll);
            _hips.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Vector3 sp = _hips.localPosition;
            sp.y = HipY - 0.42f;
            sp.z = 0f;
            _hips.localPosition = sp;

            // ноги: попеременный удар, колени чуть согнуты
            _hipL.localRotation = Quaternion.Euler(Mathf.Sin(t) * 22f + 8f, 0f, 0f);
            _hipR.localRotation = Quaternion.Euler(-Mathf.Sin(t) * 22f + 8f, 0f, 0f);
            _kneeL.localRotation = Quaternion.Euler(18f + Mathf.Max(0f, -Mathf.Sin(t)) * 26f, 0f, 0f);
            _kneeR.localRotation = Quaternion.Euler(18f + Mathf.Max(0f, Mathf.Sin(t)) * 26f, 0f, 0f);

            // руки: попеременные гребки перед собой
            _shoulderL.localRotation = Quaternion.Euler(-70f + Mathf.Sin(t + 1.4f) * 45f, 0f, 22f);
            _elbowL.localRotation = Quaternion.Euler(-30f - Mathf.Max(0f, Mathf.Sin(t + 1.4f)) * 25f, 0f, 0f);
            _shoulderR.localRotation = Quaternion.Euler(-70f - Mathf.Sin(t + 1.4f) * 45f, 0f, -22f);
            _elbowR.localRotation = Quaternion.Euler(-30f - Mathf.Max(0f, -Mathf.Sin(t + 1.4f)) * 25f, 0f, 0f);

            _head.localRotation = Quaternion.Euler(-46f + Mathf.Sin(t) * 3f, 0f, 0f);
            return;
        }

        // ---- Плащ: колышется от скорости, полосы идут волной, на прыжке взлетает ----
        if (_capePivot != null)
        {
            float wind = Mathf.Clamp01(_speed / 6.5f);
            float sway = Mathf.Sin(_time * (3.2f + wind * 5f)) * (2f + 5f * wind);
            _capePivot.localRotation = Quaternion.Euler(
                8f + 34f * wind + 20f * _air + _landDip * 10f + sway,
                Mathf.Sin(_time * 1.3f) * 3f * wind - _turnLean * 0.5f, 0f);
            for (int i = 0; i < _capeStrips.Count; i++)
                _capeStrips[i].localRotation = Quaternion.Euler(
                    sway * 0.35f + i * 2f, 0f, Mathf.Sin(_time * 2.1f + i * 1.7f) * 2.5f - s * 2.4f * gait);
        }

        // ---- Рана ноги: хромота — левая нога волочится, корпус валится набок ----
        float dodge = PlayerController.DodgeVisual;
        float limp = Wounds.LimpAmount;
        if (limp > 0.01f && dodge <= 0.01f)
        {
            float s2 = Mathf.Sin(_phase);
            float swing = Mathf.Abs(s2) * Mathf.Lerp(0.4f, 1f, gait);

            // больная нога почти не выносится вперёд и подволакивается
            _hipL.localRotation = Quaternion.Euler(Mathf.Min(0f, s2) * 16f * limp - 8f * limp, 0f, 0f);
            _kneeL.localRotation = Quaternion.Euler(30f * limp + 22f * limp * Mathf.Max(0f, -s2), 0f, 0f);

            // корпус компенсирует перекос: наклон и крен в сторону здоровой ноги
            _torso.localRotation = Quaternion.Euler(_lean + 7f * limp + swing * 3f, 0f, 9f * limp);
            _hips.localRotation = Quaternion.Euler(0f, 4f * limp, -5f * limp + s2 * 3f);

            Vector3 lhp = _hips.localPosition;
            lhp.y = HipY - 0.045f * limp + Mathf.Abs(s2) * Mathf.Lerp(0.006f, 0.018f, gait) - 0.02f * limp * swing;
            _hips.localPosition = lhp;

            // рука на стороне больной ноги придерживает бедро
            _shoulderL.localRotation = Quaternion.Euler(-s2 * _armAmp * 0.3f, 0f, 16f * limp);
        }

        // ---- Уклонение: быстрое приседание-рывок ----
        if (dodge > 0.01f)
        {
            Vector3 dh = _hips.localPosition;
            dh.y = HipY - 0.16f * dodge;
            _hips.localPosition = dh;
            _torso.localRotation = Quaternion.Euler(_lean + 26f * dodge, 0f, 0f);
            _hipL.localRotation = Quaternion.Euler(-55f * dodge, 0f, 0f);
            _hipR.localRotation = Quaternion.Euler(-55f * dodge, 0f, 0f);
            _kneeL.localRotation = Quaternion.Euler(80f * dodge, 0f, 0f);
            _kneeR.localRotation = Quaternion.Euler(80f * dodge, 0f, 0f);
        }

        // ---- Скрытность (M24): присед — бёдра ниже, колени согнуты, корпус вперёд ----
        float sneak = Stealth.Visual;
        if (sneak > 0.01f)
        {
            Vector3 sh = _hips.localPosition;
            sh.y -= 0.26f * sneak;
            _hips.localPosition = sh;

            _hipL.localRotation = Quaternion.Euler(s * _legAmp * 0.5f - 44f * sneak, 0f, 0f);
            _hipR.localRotation = Quaternion.Euler(-s * _legAmp * 0.5f - 44f * sneak, 0f, 0f);
            _kneeL.localRotation = Quaternion.Euler(bendL * 0.55f + 68f * sneak, 0f, 0f);
            _kneeR.localRotation = Quaternion.Euler(bendR * 0.55f + 68f * sneak, 0f, 0f);

            // В момент удара/блока руки и корпус ведёт боевая стойка — трогаем только ноги
            if (_attackT < 0f && !_blocking)
            {
                _torso.localRotation = Quaternion.Euler(_lean + 20f * sneak, 0f, 0f);
                _head.localRotation = Quaternion.Euler(-12f * sneak, Mathf.Sin(_time * 0.35f) * 5f * (1f - gait), 0f);
            }
        }
    }

    // Сглаживание фаз удара: без него движение читается как рывок робота
    private static float EaseInQuad(float t) => t * t;

    private static float EaseOutQuad(float t) => 1f - (1f - t) * (1f - t);

    private static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

    private static float EaseInOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
}
