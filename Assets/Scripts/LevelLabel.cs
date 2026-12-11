using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Светящийся номер уровня над головой (семисегментные цифры из кубиков).
/// Цифры используют Unlit-шейдер — постоянный яркий цвет, не зависит от света
/// (выглядит как свечение). Метка-биллборд: доворачивается к камере по Y.
/// </summary>
public class LevelLabel : MonoBehaviour
{
    private static Material _glowMat;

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

    private const float H = 0.34f;  // высота цифры
    private const float W = 0.20f;  // ширина цифры
    private const float T = 0.05f;  // толщина сегмента

    private static readonly Color Glow = new Color(1f, 0.85f, 0.30f);

    /// <summary>Строит меш номера уровня и вешает рендерер.</summary>
    public void SetLevel(int level)
    {
        if (_glowMat == null)
            _glowMat = GameShaders.CreateUnlitMaterial(Color.white);

        var batch = new ProceduralMesh.Batch();
        var digits = level.ToString().ToCharArray();
        float advance = W * 1.7f;
        float startX = -(digits.Length - 1) * advance * 0.5f;

        for (int d = 0; d < digits.Length; d++)
        {
            int digit = digits[d] - '0';
            if (digit < 0 || digit > 9) continue;
            AddDigit(batch, digit, startX + d * advance);
        }

        var mf = gameObject.AddComponent<MeshFilter>();
        mf.sharedMesh = batch.Build("LevelDigits");
        var mr = gameObject.AddComponent<MeshRenderer>();
        mr.sharedMaterial = _glowMat;
    }

    private static void AddDigit(ProceduralMesh.Batch batch, int digit, float centerX)
    {
        var cube = ProceduralMesh.Prim(PrimitiveType.Cube);
        var segs = Segments[digit];

        void Seg(int idx, Vector3 pos, Vector3 scale)
        {
            if (!segs[idx]) return;
            var p = new Vector3(pos.x + centerX, pos.y, pos.z);
            batch.Add(cube, ProceduralMesh.TRS(p, Quaternion.identity, scale), Glow);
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