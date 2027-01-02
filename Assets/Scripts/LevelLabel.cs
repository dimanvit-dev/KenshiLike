using UnityEngine;

/// <summary>
/// Светящийся номер уровня над головой (семисегментные цифры).
/// M46: цифры стали компактнее (меньше и не мешают обзору), всегда развёрнуты
/// к камере (полный биллборд — не пропадают при взгляде сверху), имеют тёмную
/// подложку для контраста на любом фоне и окрашены по принадлежности:
/// враг — красный, нейтрал — голубой, свой — зелёный (как полоска здоровья).
/// </summary>
public class LevelLabel : MonoBehaviour
{
    // Семисегментная раскладка: a верх, b верх-право, c низ-право, d низ,
    // e низ-лево, f верх-лево, g середина.
    private static readonly bool[][] Segments =
    {
        new[]{true, true, true, true, true, true, false},   // 0
        new[]{false,false, true, true, false,false,false},  // 1
        new[]{true, true, false,false, true, true, false},  // 2
        new[]{true, true, true, true, false,false, true},   // 3
        new[]{false, true, false, true, false, true, true}, // 4
        new[]{true, false, true, true, false, true, true},  // 5
        new[]{true, false, true, true, true, true, true},   // 6
        new[]{true, true, true, false,false,false,false},   // 7
        new[]{true, true, true, true, true, true, true},    // 8
        new[]{true, true, true, true, false, true, true},   // 9
    };

    // M46: уменьшенные размеры цифр (было H=0.34, W=0.20, T=0.05)
    private const float H = 0.22f;  // высота цифры
    private const float W = 0.125f; // ширина цифры
    private const float T = 0.032f; // толщина сегмента

    private Material _mat;
    private UnitRelation _relation = UnitRelation.Neutral;
    private System.Func<UnitRelation> _relationProvider;

    /// <summary>Строит меш номера уровня и вешает рендерер.</summary>
    public void SetLevel(int level)
    {
        var batch = new ProceduralMesh.Batch();
        var digits = level.ToString().ToCharArray();
        float advance = W * 1.8f;
        float startX = -(digits.Length - 1) * advance * 0.5f;

        for (int d = 0; d < digits.Length; d++)
        {
            int digit = digits[d] - '0';
            if (digit < 0 || digit > 9) continue;
            AddDigit(batch, digit, startX + d * advance);
        }

        // Тёмная подложка позади цифр — контраст на светлом небе, траве и песке
        var plateMat = GameShaders.CreateUnlitMaterial(new Color(0.035f, 0.04f, 0.05f, 1f));
        plateMat.renderQueue = 2080;
        var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(plate.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(plate.GetComponent<MeshFilter>().sharedMesh);
        plate.GetComponent<MeshRenderer>().sharedMaterial = plateMat;
        plate.name = "LevelPlate";
        plate.transform.SetParent(transform, false);
        float totalW = (digits.Length - 1) * advance + W;
        plate.transform.localPosition = new Vector3(0f, 0f, 0.022f);
        plate.transform.localScale = new Vector3(totalW + 0.055f, H + 0.05f, 0.012f);

        var mf = gameObject.AddComponent<MeshFilter>();
        mf.sharedMesh = batch.Build("LevelDigits");
        var mr = gameObject.AddComponent<MeshRenderer>();
        _mat = GameShaders.CreateUnlitMaterial(HealthBar.RelationColor(_relation));
        _mat.renderQueue = 2100; // цифры поверх подложки
        mr.sharedMaterial = _mat;
    }

    private static void AddDigit(ProceduralMesh.Batch batch, int digit, float centerX)
    {
        var cube = ProceduralMesh.Prim(PrimitiveType.Cube);
        var segs = Segments[digit];

        void Seg(int idx, Vector3 pos, Vector3 scale)
        {
            if (!segs[idx]) return;
            var p = new Vector3(pos.x + centerX, pos.y, pos.z);
            // Белый вершинный цвет: итоговый цвет задаёт материал (_mat.color) по принадлежности
            batch.Add(cube, ProceduralMesh.TRS(p, Quaternion.identity, scale), Color.white);
        }

        // Горизонтальные: a (верх), g (середина), d (низ)
        Seg(0, new Vector3(0f,  H * 0.5f, 0f), new Vector3(W * 0.72f, T, T));
        Seg(6, new Vector3(0f,  0f,         0f), new Vector3(W * 0.72f, T, T));
        Seg(3, new Vector3(0f, -H * 0.5f, 0f), new Vector3(W * 0.72f, T, T));
        // Вертикальные
        Seg(5, new Vector3(-W * 0.5f,  H * 0.25f, 0f), new Vector3(T, H * 0.42f, T));
        Seg(1, new Vector3( W * 0.5f,  H * 0.25f, 0f), new Vector3(T, H * 0.42f, T));
        Seg(4, new Vector3(-W * 0.5f, -H * 0.25f, 0f), new Vector3(T, H * 0.42f, T));
        Seg(2, new Vector3( W * 0.5f, -H * 0.25f, 0f), new Vector3(T, H * 0.42f, T));
    }

    /// <summary>M46: цвет цифр по принадлежности.</summary>
    public void SetRelation(UnitRelation relation)
    {
        _relationProvider = null;
        ApplyRelation(relation);
    }

    /// <summary>M46: принадлежность может меняться (найм спутника, сдача, тревога).</summary>
    public void SetRelationProvider(System.Func<UnitRelation> provider)
    {
        _relationProvider = provider;
        if (provider != null) ApplyRelation(provider());
    }

    private void ApplyRelation(UnitRelation r)
    {
        _relation = r;
        if (_mat != null) _mat.color = HealthBar.RelationColor(r);
    }

    private void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;

        // M46: полный биллборд — цифры всегда лицом к камере (видны и при взгляде сверху)
        transform.rotation = cam.transform.rotation;

        // Компактно вблизи и читаемо вдали: мягкое увеличение с дистанцией
        float dist = Vector3.Distance(cam.transform.position, transform.position);
        float s = Mathf.Clamp(dist / 9f, 1f, 1.8f);
        float ps = transform.parent != null ? Mathf.Max(0.25f, transform.parent.lossyScale.y) : 1f;
        transform.localScale = Vector3.one * (s / ps);

        if (_relationProvider != null)
        {
            UnitRelation r = _relationProvider();
            if (r != _relation) ApplyRelation(r);
        }
    }
}
