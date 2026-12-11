using System;
using UnityEngine;

/// <summary>
/// Полоска здоровья в мире над головой персонажа: фон (тёмный) + заполнение
/// (зелёный -> жёлтый -> красный). Биллборд: доворачивается к камере по Y.
/// </summary>
public class HealthBar : MonoBehaviour
{
    private Func<float> _current;
    private float _max = 1f;
    private Func<float> _maxProvider;
    private Transform _fill;
    private Material _fillMat;
    private Vector3 _offset;

    private const float Width = 0.9f;
    private const float Height = 0.11f;

    /// <summary>max — максимум здоровья, current — источник текущего значения, offset — положение над головой.</summary>
    public void Init(float max, Func<float> current, Vector3 offset = default)
    {
        _max = Mathf.Max(0.001f, max);
        _current = current;
        _offset = offset;

        var bgMat = GameShaders.CreateUnlitMaterial(new Color(0.06f, 0.06f, 0.07f, 1f));

        var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(bg.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(bg.GetComponent<MeshFilter>().sharedMesh);
        bg.GetComponent<MeshRenderer>().sharedMaterial = bgMat;
        bg.transform.SetParent(transform, false);
        bg.transform.localPosition = offset;
        bg.transform.localScale = new Vector3(Width + 0.05f, Height + 0.05f, 0.02f);

        _fillMat = GameShaders.CreateUnlitMaterial(Color.white);
        _fillMat.renderQueue = 2100; // после фона: заполнение всегда рисуется поверх
        var fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(fill.GetComponent<Collider>());
        GameShaders.EnsureWhiteVertexColors(fill.GetComponent<MeshFilter>().sharedMesh);
        fill.GetComponent<MeshRenderer>().sharedMaterial = _fillMat;
        fill.transform.SetParent(transform, false);
        fill.transform.localPosition = offset;
        // Запаса по глубины 3 см хватает, чтобы depth-буфер на дистанции не съел заполнение
        fill.transform.localScale = new Vector3(Width, Height, 0.08f);
        _fill = fill.transform;
    }

    /// <summary>Источник максимума здоровья: полоска пересчитывается, когда он растёт.</summary>
    public void SetMaxProvider(Func<float> max) { _maxProvider = max; }

    private void Update()
    {
        if (_fill == null || _current == null) return;

        // Максимум может расти (стойкость, уровень игрока) — полоска тянется за ним
        float max = _maxProvider != null ? Mathf.Max(0.001f, _maxProvider()) : _max;
        float ratio = Mathf.Clamp01(_current() / max);
        _fill.localScale = new Vector3(Width * ratio, Height, 0.08f);
        _fill.localPosition = _offset + new Vector3(-Width * (1f - ratio) * 0.5f, 0f, 0f);

        Color col = ratio > 0.55f ? new Color(0.35f, 0.85f, 0.3f)
                  : ratio > 0.25f ? new Color(0.95f, 0.75f, 0.25f)
                  : new Color(0.9f, 0.2f, 0.15f);
        _fillMat.color = col;
    }

    private void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 d = cam.transform.position - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.000001f) return;

        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float parentYaw = transform.parent != null ? transform.parent.eulerAngles.y : 0f;
        transform.localRotation = Quaternion.Euler(0f, yaw - parentYaw, 0f);
    }
}