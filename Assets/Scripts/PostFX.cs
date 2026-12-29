using UnityEngine;

/// <summary>
/// Постобработка камеры (M32): bloom, ACES-тонмаппинг, лёгкая цветокоррекция,
/// виньетка и FXAA. Всё процедурное, без внешних пакетов; отключается
/// настройкой «Постобработка» в меню (ESC → Игра).
/// </summary>
[RequireComponent(typeof(Camera))]
public class PostFX : MonoBehaviour
{
    private Material _mat;
    private Shader _shader;
    private Camera _cam;

    // Параметры под «пыльную пустошь»: тёплый свет, мягкий bloom огней/солнца.
    private const float BloomThreshold = 0.75f;
    private const float BloomIntensity = 0.55f;
    private const float Exposure = 1.06f;
    private const float Contrast = 1.08f;
    private const float Saturation = 1.10f;
    private const float Vignette = 0.16f;
    private static readonly Color Tint = new Color(1.02f, 1.0f, 0.97f, 1f);

    private void OnEnable()
    {
        // M37: глубина сцены нужна для SSAO (и для глубинной воды в Water.shader)
        _cam = GetComponent<Camera>();
        if (_cam != null) _cam.depthTextureMode |= DepthTextureMode.Depth;
    }

    private Material Mat
    {
        get
        {
            if (_mat == null)
            {
                if (_shader == null) _shader = Resources.Load<Shader>("Shaders/PostFX");
                if (_shader != null) _mat = new Material(_shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            return _mat;
        }
    }

    private void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        Settings.Load();
        var mat = Mat;
        if (!Settings.PostFx || mat == null || src == null)
        {
            Graphics.Blit(src, dst);
            return;
        }

        int halfW = Mathf.Max(2, src.width / 2);
        int halfH = Mathf.Max(2, src.height / 2);
        var fmt = src.format;

        var bright = RenderTexture.GetTemporary(halfW, halfH, 0, fmt);
        var blurA = RenderTexture.GetTemporary(halfW, halfH, 0, fmt);
        var blurB = RenderTexture.GetTemporary(halfW, halfH, 0, fmt);

        mat.SetFloat("_Threshold", BloomThreshold);
        Graphics.Blit(src, bright, mat, 0);

        // Два прохода разделимого размытия (горизонт + вертикаль).
        mat.SetVector("_BlurDir", new Vector4(1f / halfW, 0f, 0f, 0f));
        Graphics.Blit(bright, blurA, mat, 1);
        mat.SetVector("_BlurDir", new Vector4(0f, 1f / halfH, 0f, 0f));
        Graphics.Blit(blurA, blurB, mat, 1);
        mat.SetVector("_BlurDir", new Vector4(1.6f / halfW, 0f, 0f, 0f));
        Graphics.Blit(blurB, blurA, mat, 1);
        mat.SetVector("_BlurDir", new Vector4(0f, 1.6f / halfH, 0f, 0f));
        Graphics.Blit(blurA, blurB, mat, 1);

        mat.SetTexture("_BloomTex", blurB);
        mat.SetFloat("_BloomIntensity", BloomIntensity);
        mat.SetFloat("_Exposure", Exposure);
        mat.SetFloat("_Contrast", Contrast);
        mat.SetFloat("_Saturation", Saturation);
        mat.SetFloat("_Vignette", Vignette);
        mat.SetColor("_Tint", Tint);

        // M37: параметры SSAO для восстановления позиции из глубины
        if (_cam == null) _cam = GetComponent<Camera>();
        float fov = _cam != null ? _cam.fieldOfView : 60f;
        mat.SetFloat("_AOTanHalfFov", Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad));
        mat.SetFloat("_AOAspect", (float)src.width / Mathf.Max(1, src.height));
        mat.SetFloat("_AORadius", 0.65f);
        mat.SetFloat("_AOStrength", 0.36f);

        // M38: объёмные солнечные лучи — маска яркого неба + радиальное размытие к солнцу
        bool godRays = false;
        Light sun = DayNightCycle.SunOverride;
        if (sun != null && _cam != null && !DayNightCycle.IsNight)
        {
            Vector3 toSun = -sun.transform.forward;
            if (toSun.y > 0.02f)
            {
                Vector3 wp = _cam.transform.position + toSun * 500f;
                Vector3 vp = _cam.WorldToViewportPoint(wp);
                if (vp.z > 0f && vp.x > -0.6f && vp.x < 1.6f && vp.y > -0.6f && vp.y < 2.2f)
                {
                    mat.SetVector("_SunScreen", new Vector4(vp.x, vp.y, 0f, 0f));
                    float low = 1f - Mathf.Clamp01(toSun.y / 0.6f);
                    mat.SetFloat("_GodRayIntensity", Mathf.Lerp(0.6f, 1.15f, low));
                    godRays = true;
                }
            }
        }
        if (!godRays) mat.SetFloat("_GodRayIntensity", 0f);

        RenderTexture rays = null, raysBlur = null;
        if (godRays)
        {
            int gw = Mathf.Max(8, src.width / 4);
            int gh = Mathf.Max(8, src.height / 4);
            rays = RenderTexture.GetTemporary(gw, gh, 0, fmt);
            raysBlur = RenderTexture.GetTemporary(gw, gh, 0, fmt);
            Graphics.Blit(src, rays, mat, 4);
            Graphics.Blit(rays, raysBlur, mat, 5);
            mat.SetTexture("_GodRayTex", raysBlur);
        }
        else
        {
            mat.SetTexture("_GodRayTex", Texture2D.blackTexture);
        }

        var tonemapped = RenderTexture.GetTemporary(src.width, src.height, 0, fmt);
        Graphics.Blit(src, tonemapped, mat, 2);
        if (rays != null) RenderTexture.ReleaseTemporary(rays);
        if (raysBlur != null) RenderTexture.ReleaseTemporary(raysBlur);
        Graphics.Blit(tonemapped, dst, mat, 3);

        RenderTexture.ReleaseTemporary(bright);
        RenderTexture.ReleaseTemporary(blurA);
        RenderTexture.ReleaseTemporary(blurB);
        RenderTexture.ReleaseTemporary(tonemapped);
    }

    private void OnDestroy()
    {
        if (_mat != null) Destroy(_mat);
    }
}
