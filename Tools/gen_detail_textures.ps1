# Генератор общих detail/wear текстур (512x512, бесшовные).
# Запуск: powershell -ExecutionPolicy Bypass -File Tools\gen_detail_textures.ps1
# Результат: Assets\Resources\Textures\Shared\*.png
#   detail_terrain.png — RGB-серая мелкая крошка (0.35..0.65, среднее ~0.5)
#   detail_props.png    — RGB-серая мелкая фактура (волокна/поры, среднее ~0.5)
#   detail_normal.png   — нормаль микрорельефа (tangent-space, синий доминирует)
#   wear_noise.png      — RGBA: R грязь/пыль, G царапины, B ржавчина, A cavity
# M35/G05. Детерминированно, без внешних ассетов.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$code = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

public static class DetailTexGen
{
    const int S = 512;

    static float Hash(int x, int y)
    {
        unchecked
        {
            uint h = (uint)x * 374761393u + (uint)y * 668265263u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777215f;
        }
    }

    static int Wrap(int v, int p) { int r = v % p; return r < 0 ? r + p : r; }
    static float Smooth(float t) { return t * t * (3f - 2f * t); }
    static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }

    static float Noise(float x, float y, int period)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        float fx = x - ix, fy = y - iy;
        int x0 = Wrap(ix, period), x1 = Wrap(ix + 1, period);
        int y0 = Wrap(iy, period), y1 = Wrap(iy + 1, period);
        float a = Hash(x0, y0), b = Hash(x1, y0), c = Hash(x0, y1), d = Hash(x1, y1);
        float sx = Smooth(fx), sy = Smooth(fy);
        float top = a + (b - a) * sx;
        float bottom = c + (d - c) * sx;
        return top + (bottom - top) * sy;
    }

    static float Fbm(float x, float y, int period)
    {
        float v = 0f, amp = 0.6f;
        for (int i = 0; i < 3; i++)
        {
            v += amp * Noise(x, y, period);
            x *= 2f; y *= 2f; period *= 2; amp *= 0.5f;
        }
        return v;
    }

    static void SaveGray(float[,] g, string path)
    {
        var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                int c = (int)Math.Round(Clamp01(g[x, y]) * 255f);
                bmp.SetPixel(x, y, Color.FromArgb(255, c, c, c));
            }
        bmp.Save(path, ImageFormat.Png);
        bmp.Dispose();
    }

    static void SaveNormal(float[,] g, string path, float strength)
    {
        var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float tl = g[(x - 1 + S) % S, (y - 1 + S) % S];
                float tc = g[x, (y - 1 + S) % S];
                float tr = g[(x + 1) % S, (y - 1 + S) % S];
                float ml = g[(x - 1 + S) % S, y];
                float mr = g[(x + 1) % S, y];
                float bl = g[(x - 1 + S) % S, (y + 1) % S];
                float bc = g[x, (y + 1) % S];
                float br = g[(x + 1) % S, (y + 1) % S];
                float sx = (tr + 2f * mr + br) - (tl + 2f * ml + bl);
                float sy = (bl + 2f * bc + br) - (tl + 2f * tc + tr);
                float dx = sx * 0.125f * strength;
                float dy = sy * 0.125f * strength;
                float nx = -dx, ny = -dy, nz = 1f;
                float len = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                nx /= len; ny /= len; nz /= len;
                byte r = (byte)Math.Round((nx * 0.5f + 0.5f) * 255f);
                byte gg = (byte)Math.Round((ny * 0.5f + 0.5f) * 255f);
                byte b = (byte)Math.Round((nz * 0.5f + 0.5f) * 255f);
                bmp.SetPixel(x, y, Color.FromArgb(255, r, gg, b));
            }
        bmp.Save(path, ImageFormat.Png);
        bmp.Dispose();
    }

    static void SaveWear(float[,] dirt, float[,] scratch, float[,] rust, float[,] cavity, string path)
    {
        var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                int r = (int)Math.Round(Clamp01(dirt[x, y]) * 255f);
                int g = (int)Math.Round(Clamp01(scratch[x, y]) * 255f);
                int b = (int)Math.Round(Clamp01(rust[x, y]) * 255f);
                int a = (int)Math.Round(Clamp01(cavity[x, y]) * 255f);
                int argb = (a << 24) | (r << 16) | (g << 8) | b;
                bmp.SetPixel(x, y, Color.FromArgb(argb));
            }
        bmp.Save(path, ImageFormat.Png);
        bmp.Dispose();
    }

    public static void Generate(string dir)
    {
        Directory.CreateDirectory(dir);

        var detailTerrain = new float[S, S];
        var detailProps = new float[S, S];
        var height = new float[S, S];
        var dirt = new float[S, S];
        var scratch = new float[S, S];
        var rust = new float[S, S];
        var cavity = new float[S, S];

        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                // detail_terrain: мелкая крошка/песок/трава, 0.35..0.65, среднее ~0.5
                float grain = Hash(x, y);
                float blotch = Fbm(x / 16f, y / 16f, 16);
                detailTerrain[x, y] = 0.5f + 0.15f * (grain - 0.5f) + 0.06f * (blotch - 0.5f);

                // detail_props: волокна/поры — вытянутый шум по Y + крупные поры
                float fiber = Noise(x / 3f, y / 48f, 32);
                float pore = Fbm(x / 24f, y / 24f, 8);
                detailProps[x, y] = 0.5f + 0.12f * (fiber - 0.5f) + 0.10f * (pore - 0.5f);

                // height для detail_normal: комбинация обоих
                height[x, y] = 0.5f + 0.25f * (grain - 0.5f) + 0.15f * (pore - 0.5f);

                // wear_noise: R грязь (крупные пятна), G царапины (тонкие линии), B ржавчина (пятна), A cavity (впадины)
                dirt[x, y] = Smooth01(Fbm(x / 60f, y / 60f, 8) * 1.4f - 0.2f);
                scratch[x, y] = Hash(x / 2, y * 7) > 0.985f ? 0.8f : 0.05f;
                rust[x, y] = Smooth01(Fbm(x / 48f + 100f, y / 48f, 8) * 1.3f - 0.15f);
                cavity[x, y] = Smooth01(1f - Fbm(x / 20f, y / 20f, 8));
            }

        SaveGray(detailTerrain, Path.Combine(dir, "detail_terrain.png"));
        SaveGray(detailProps, Path.Combine(dir, "detail_props.png"));
        SaveNormal(height, Path.Combine(dir, "detail_normal.png"), 1.4f);
        SaveWear(dirt, scratch, rust, cavity, Path.Combine(dir, "wear_noise.png"));
    }

    static float Smooth01(float v) { float t = Clamp01(v); return t * t * (3f - 2f * t); }
}
'@

Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing
$target = Join-Path $PSScriptRoot '..\Assets\Resources\Textures\Shared'
[DetailTexGen]::Generate((Resolve-Path (New-Item -ItemType Directory -Force -Path $target)).Path)
Get-ChildItem $target -Filter *.png | ForEach-Object { "$($_.Name) $([math]::Round($_.Length/1kb,1))kb" }