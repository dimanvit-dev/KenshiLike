using System;
using UnityEngine;

/// <summary>M46: принадлежность NPC для цветовой индикации над головой.</summary>
public enum UnitRelation { Ally, Neutral, Enemy }

/// <summary>
/// Полоска здоровья в мире над головой персонажа. M46: цвет и маркер-ромб
/// показывают принадлежность — враг (красный), нейтрал (голубой), свой (зелёный);
/// заполнение сохраняет оттенок принадлежности и меняется с долей HP.
/// Биллборд: поворачивается к камере целиком (не заваливается при взгляде сверху).
/// </summary>
public class HealthBar : MonoBehaviour
{
    private Func<float> _current;
    private float _max = 1f;
    private Func<float> _maxProvider;
    private Transform _fill;
    private Material _fillMat;
    private Material _frameMat;
    private Material _markerMat;
    private Vector3 _offset;
    private UnitRelation _relation = UnitRelation.Neutral;
    private Func<UnitRelation> _relationProvider;

    private const float Width = 0.80f;
    private const float Height = 0.10f;

    /// <summary>M46: цвет принадлежности (рамка, ромб-маркер и базовый оттенок полоски).</summary>
    public static Color RelationColor(UnitRelation r)
    {
        switch (r)
        {
            case UnitRelation.Enemy: return new Color(1.0f, 0.30f, 0.22f);
            case UnitRelation.Ally: return new Color(0.32f, 0.95f, 0.45f);
            default: return new Color(0.58f, 0.82f, 1.0f);
        }
    }

    /// <summary>max — максимум здоровья, current — источник текущего значения, offset — положение над головой.</summary>
    public void Init(float max, Func<float> current, Vector3 offset = default)
    {
        _max = Mathf.Max(0.001f, max);
        _current = current;
        _offset = offset;

        // M46: рамка-обводка цвета принадлежности (позади тёмного фона)
        _frameMat = GameShaders.CreateUnlitMaterial(RelationColor(_relation));
        _frameMat.renderQueue = 2080;
        var frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(frame.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(frame.GetComponent<MeshFilter>().sharedMesh);
        frame.GetComponent<MeshRenderer>().sharedMaterial = _frameMat;
        frame.transform.SetParent(transform, false);
        frame.transform.localPosition = offset + new Vector3(0f, 0f, 0.03f);
        frame.transform.localScale = new Vector3(Width + 0.10f, Height + 0.085f, 0.02f);

        var bgMat = GameShaders.CreateUnlitMaterial(new Color(0.05f, 0.055f, 0.065f, 1f));
        bgMat.renderQueue = 2090;
        var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(bg.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(bg.GetComponent<MeshFilter>().sharedMesh);
        bg.GetComponent<MeshRenderer>().sharedMaterial = bgMat;
        bg.transform.SetParent(transform, false);
        bg.transform.localPosition = offset;
        bg.transform.localScale = new Vector3(Width + 0.03f, Height + 0.03f, 0.02f);

        _fillMat = GameShaders.CreateUnlitMaterial(FillColor(_relation, 1f));
        _fillMat.renderQueue = 2100; // после фона: заполнение всегда рисуется поверх
        var fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(fill.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(fill.GetComponent<MeshFilter>().sharedMesh);
        fill.GetComponent<MeshRenderer>().sharedMaterial = _fillMat;
        fill.transform.SetParent(transform, false);
        fill.transform.localPosition = offset;
        // Запас по глубине 3 см хватает, чтобы depth-буфер на дистанции не съел заполнение
        fill.transform.localScale = new Vector3(Width, Height, 0.08f);
        _fill = fill.transform;

        // M46: ромб-маркер слева от полоски — форма и цвет принадлежности
        _markerMat = GameShaders.CreateUnlitMaterial(RelationColor(_relation));
        _markerMat.renderQueue = 2100;
        var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(marker.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(marker.GetComponent<MeshFilter>().sharedMesh);
        marker.GetComponent<MeshRenderer>().sharedMaterial = _markerMat;
        marker.transform.SetParent(transform, false);
        marker.transform.localPosition = offset + new Vector3(-(Width * 0.5f + 0.125f), 0f, 0f);
        marker.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        marker.transform.localScale = new Vector3(0.11f, 0.11f, 0.03f);
    }

    /// <summary>M46: задать принадлежность напрямую (враг/нейтрал/свой).</summary>
    public void SetRelation(UnitRelation relation)
    {
        _relationProvider = null;
        ApplyRelation(relation);
    }

    /// <summary>M46: принадлежность может меняться в рантайме (найм, сдача в плен, тревога).</summary>
    public void SetRelationProvider(Func<UnitRelation> provider)
    {
        _relationProvider = provider;
        if (provider != null) ApplyRelation(provider());
    }

    private void ApplyRelation(UnitRelation rel)
    {
        _relation = rel;
        Color c = RelationColor(rel);
        if (_frameMat != null) _frameMat.color = c;
        if (_markerMat != null) _markerMat.color = c;
        if (_fillMat != null) _fillMat.color = FillColor(rel, 1f);
    }

    private static Color FillColor(UnitRelation rel, float ratio)
    {
        switch (rel)
        {
            case UnitRelation.Enemy:
                return ratio > 0.55f ? new Color(1.0f, 0.30f, 0.22f)
                     : ratio > 0.25f ? new Color(0.95f, 0.45f, 0.16f)
                     : new Color(0.72f, 0.12f, 0.10f);
            case UnitRelation.Ally:
                return ratio > 0.55f ? new Color(0.32f, 0.95f, 0.45f)
                     : ratio > 0.25f ? new Color(0.65f, 0.90f, 0.30f)
                     : new Color(0.85f, 0.72f, 0.20f);
            default:
                return ratio > 0.55f ? new Color(0.58f, 0.82f, 1.0f)
                     : ratio > 0.25f ? new Color(0.45f, 0.65f, 0.95f)
                     : new Color(0.62f, 0.42f, 0.85f);
        }
    }

    /// <summary>Источник максимума здоровья: полоска пересчитывается, когда он растёт.</summary>
    public void SetMaxProvider(Func<float> max) { _maxProvider = max; }

    private void Update()
    {
        if (_relationProvider != null)
        {
            UnitRelation r = _relationProvider();
            if (r != _relation)
            {
                _relation = r;
                Color rc = RelationColor(r);
                if (_frameMat != null) _frameMat.color = rc;
                if (_markerMat != null) _markerMat.color = rc;
            }
        }
        if (_fill == null || _current == null) return;

        // Максимум может расти (стойкость, уровень игрока) — полоска тянется за ним
        float max = _maxProvider != null ? Mathf.Max(0.001f, _maxProvider()) : _max;
        float ratio = Mathf.Clamp01(_current() / max);
        _fill.localScale = new Vector3(Width * ratio, Height, 0.08f);
        _fill.localPosition = _offset + new Vector3(-Width * (1f - ratio) * 0.5f, 0f, 0f);
        _fillMat.color = FillColor(_relation, ratio);
    }

    private void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        // M46: полный биллборд — полоска всегда развёрнута к камере (не пропадает при взгляде сверху)
        transform.rotation = cam.transform.rotation;
    }
}
