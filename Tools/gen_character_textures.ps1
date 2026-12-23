# Генератор растровых текстур персонажа (без внешних ассетов).
# Запуск: powershell -ExecutionPolicy Bypass -File Tools\gen_character_textures.ps1
# Результат: Assets\Resources\Textures\Character\*.png (cloth, leather, skin, metal, wood, fur).
# M35/G01: базовое разрешение поднято 256→512; координаты рисунка масштабированы (u,v = x,y * 0.5),
# чтобы масштаб плетения/зерна/прядей в текстурном пространстве совпал с 256-версией.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$code = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

public static class CharacterTexGen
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

    // Периодический value-noise: текстура тайлится.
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

    static void Save(float[,] g, string path)
    {
        var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                int c = (int)Math.Round(Math.Max(0.0, Math.Min(1.0, g[x, y])) * 255.0);
                bmp.SetPixel(x, y, Color.FromArgb(255, c, c, c));
            }
        bmp.Save(path, ImageFormat.Png);
        bmp.Dispose();
    }

    // M35/G03: улучшенные нормали — Sobel 3x3 с wrap-краями (бесшовно), нормализация,
    // второй слой микрорельефа из per-pixel зерна.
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
                float micro = (Hash(x, y) - Hash((x - 1 + S) % S, y)) * 0.5f;
                sx += micro;
                float dx = sx * 0.125f;
                float dy = sy * 0.125f;
                float nx = -dx * strength;
                float ny = -dy * strength;
                float nz = 1f;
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

    // M35/G02: packed PBR-маска 512x512 RGBA: R=AO(0.65..1), G=roughness, B=metallic, A=height.
    static void SavePacked(float[,] g, string path, float roughness, bool metallic)
    {
        var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float h = Math.Max(0f, Math.Min(1f, g[x, y]));
                float hAvg = 0f;
                for (int oy = -2; oy <= 2; oy++)
                    for (int ox = -2; ox <= 2; ox++)
                        hAvg += Math.Max(0f, Math.Min(1f, g[(x + ox + S) % S, (y + oy + S) % S]));
                hAvg /= 25f;
                float cav = Math.Max(0f, Math.Min(1f, (hAvg - h) * 6f));
                int ao = (int)Math.Round((0.65f + 0.35f * (1f - cav)) * 255f);

                float rv = roughness + 0.06f * (Hash(x, y) - 0.5f);
                int rough = (int)Math.Round(Math.Max(0f, Math.Min(1f, rv)) * 255f);

                int metalB = metallic ? 230 : 13; // 0.9 / 0.05
                int alpha = (int)Math.Round(h * 255f);
                int argb = (alpha << 24) | (ao << 16) | (rough << 8) | metalB;
                bmp.SetPixel(x, y, Color.FromArgb(argb));
            }
        bmp.Save(path, ImageFormat.Png);
        bmp.Dispose();
    }

    // M35/G04: вариант _v2 — смещение координат на (137, 291).
    const int VOX = 137, VOY = 291;

    static float HashV(int x, int y) { return Hash(x + VOX, y + VOY); }

    public static void Generate(string dir)
    {
        Directory.CreateDirectory(dir);

        var cloth = new float[S, S];
        var leather = new float[S, S];
        var skin = new float[S, S];
        var metal = new float[S, S];
        var wood = new float[S, S];
        var fur = new float[S, S];

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                // u,v — масштабированные координаты (вид 256-версии при S=512)
                float u = x * 0.5f, v = y * 0.5f;

                // Ткань: нити 4 px + мелкое зерно и крупные пятна износа
                float weave = (float)(Math.Sin(2.0 * Math.PI * u / 4.0) * Math.Sin(2.0 * Math.PI * v / 4.0) * 0.5 + 0.5);
                float clothNoise = Fbm(u / 34f, v / 34f, 8);
                cloth[x, y] = 0.93f + 0.055f * weave + 0.05f * (clothNoise - 0.5f);

                // Кожа: крупное зерно, редкие заломы
                float leatherNoise = Fbm(u / 42f, v / 42f, 8);
                float crease = (float)Math.Abs(((v + 30.0 * Math.Sin(u * 0.021)) % 86.0) - 43.0);
                leather[x, y] = 0.89f + 0.09f * (leatherNoise - 0.5f) + (crease > 41.5f ? -0.05f : 0f);

                // Кожа лица: мягкое зерно и поры
                float skinNoise = Fbm(u / 70f, v / 70f, 8);
                skin[x, y] = 0.96f + 0.03f * (skinNoise - 0.5f) - (Hash(x, y) > 0.994f ? 0.055f : 0f);

                // Металл: горизонтальная шлифовка + царапины
                float row = Hash(0, y);
                float brushed = Fbm(u / 80f, v / 12f, 8);
                float scratch = Hash((int)(u / 7), (int)(v * 3)) > 0.987f ? -0.06f : 0f;
                metal[x, y] = 0.91f + 0.055f * (row - 0.5f) + 0.04f * (brushed - 0.5f) + scratch;

                // Дерево: вертикальные волокна и редкие сучки
                float woodNoise = Fbm(u / 48f, v / 48f, 8);
                float grain = (float)Math.Sin(u * 0.30 + woodNoise * 7.0);
                float knot = Hash((int)(u / 5), (int)(v / 5)) > 0.995f ? -0.05f : 0f;
                wood[x, y] = 0.90f + 0.055f * grain + 0.03f * (woodNoise - 0.5f) + knot;

                // Мех: вертикальные пряди, подшёрсток и редкие тёмные волоски
                float furNoise = Fbm(u / 26f, v / 64f, 8);
                float strand = (float)Math.Sin(u * 1.25 + furNoise * 9.0 + Hash(0, y) * 2.0);
                fur[x, y] = 0.88f + 0.075f * strand + 0.06f * (furNoise - 0.5f) + (Hash(x, y) > 0.97f ? -0.04f : 0f);
            }
        }

        Save(cloth, Path.Combine(dir, "cloth.png"));
        Save(leather, Path.Combine(dir, "leather.png"));
        Save(skin, Path.Combine(dir, "skin.png"));
        Save(metal, Path.Combine(dir, "metal.png"));
        Save(wood, Path.Combine(dir, "wood.png"));
        Save(fur, Path.Combine(dir, "fur.png"));

        SaveNormal(cloth, Path.Combine(dir, "cloth_n.png"), 1.6f);
        SaveNormal(leather, Path.Combine(dir, "leather_n.png"), 1.4f);
        SaveNormal(skin, Path.Combine(dir, "skin_n.png"), 0.8f);
        SaveNormal(metal, Path.Combine(dir, "metal_n.png"), 0.7f);
        SaveNormal(wood, Path.Combine(dir, "wood_n.png"), 1.2f);
        SaveNormal(fur, Path.Combine(dir, "fur_n.png"), 1.8f);

        // M35/G02: PBR-маски (roughness-ориентиры: cloth 0.90, leather 0.62, skin 0.50, metal 0.28, wood 0.72, fur 0.92)
        SavePacked(cloth, Path.Combine(dir, "cloth_p.png"), 0.90f, false);
        SavePacked(leather, Path.Combine(dir, "leather_p.png"), 0.62f, false);
        SavePacked(skin, Path.Combine(dir, "skin_p.png"), 0.50f, false);
        SavePacked(metal, Path.Combine(dir, "metal_p.png"), 0.28f, true);
        SavePacked(wood, Path.Combine(dir, "wood_p.png"), 0.72f, false);
        SavePacked(fur, Path.Combine(dir, "fur_p.png"), 0.92f, false);

        // M35/G04: варианты _v2
        GenerateVariant(dir);
    }

    static void GenerateVariant(string dir)
    {
        var cloth = new float[S, S];
        var leather = new float[S, S];
        var skin = new float[S, S];
        var metal = new float[S, S];
        var wood = new float[S, S];
        var fur = new float[S, S];

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float u = x * 0.5f, v = y * 0.5f;

                float weave = (float)(Math.Sin(2.0 * Math.PI * u / 4.0) * Math.Sin(2.0 * Math.PI * v / 4.0) * 0.5 + 0.5);
                float clothNoise = Fbm(u / 34f, v / 34f, 8);
                cloth[x, y] = 0.93f + 0.055f * weave + 0.05f * (clothNoise - 0.5f);

                float leatherNoise = Fbm(u / 42f, v / 42f, 8);
                float crease = (float)Math.Abs(((v + 30.0 * Math.Sin(u * 0.021)) % 86.0) - 43.0);
                leather[x, y] = 0.89f + 0.09f * (leatherNoise - 0.5f) + (crease > 41.5f ? -0.05f : 0f);

                float skinNoise = Fbm(u / 70f, v / 70f, 8);
                skin[x, y] = 0.96f + 0.03f * (skinNoise - 0.5f) - (HashV(x, y) > 0.994f ? 0.055f : 0f);

                float row = HashV(0, y);
                float brushed = Fbm(u / 80f, v / 12f, 8);
                float scratch = HashV((int)(u / 7), (int)(v * 3)) > 0.987f ? -0.06f : 0f;
                metal[x, y] = 0.91f + 0.055f * (row - 0.5f) + 0.04f * (brushed - 0.5f) + scratch;

                float woodNoise = Fbm(u / 48f, v / 48f, 8);
                float grain = (float)Math.Sin(u * 0.30 + woodNoise * 7.0);
                float knot = HashV((int)(u / 5), (int)(v / 5)) > 0.995f ? -0.05f : 0f;
                wood[x, y] = 0.90f + 0.055f * grain + 0.03f * (woodNoise - 0.5f) + knot;

                float furNoise = Fbm(u / 26f, v / 64f, 8);
                float strand = (float)Math.Sin(u * 1.25 + furNoise * 9.0 + HashV(0, y) * 2.0);
                fur[x, y] = 0.88f + 0.075f * strand + 0.06f * (furNoise - 0.5f) + (HashV(x, y) > 0.97f ? -0.04f : 0f);
            }
        }

        Save(cloth, Path.Combine(dir, "cloth_v2.png"));
        Save(leather, Path.Combine(dir, "leather_v2.png"));
        Save(skin, Path.Combine(dir, "skin_v2.png"));
        Save(metal, Path.Combine(dir, "metal_v2.png"));
        Save(wood, Path.Combine(dir, "wood_v2.png"));
        Save(fur, Path.Combine(dir, "fur_v2.png"));

        SaveNormal(cloth, Path.Combine(dir, "cloth_v2_n.png"), 1.6f);
        SaveNormal(leather, Path.Combine(dir, "leather_v2_n.png"), 1.4f);
        SaveNormal(skin, Path.Combine(dir, "skin_v2_n.png"), 0.8f);
        SaveNormal(metal, Path.Combine(dir, "metal_v2_n.png"), 0.7f);
        SaveNormal(wood, Path.Combine(dir, "wood_v2_n.png"), 1.2f);
        SaveNormal(fur, Path.Combine(dir, "fur_v2_n.png"), 1.8f);

        SavePacked(cloth, Path.Combine(dir, "cloth_v2_p.png"), 0.90f, false);
        SavePacked(leather, Path.Combine(dir, "leather_v2_p.png"), 0.62f, false);
        SavePacked(skin, Path.Combine(dir, "skin_v2_p.png"), 0.50f, false);
        SavePacked(metal, Path.Combine(dir, "metal_v2_p.png"), 0.28f, true);
        SavePacked(wood, Path.Combine(dir, "wood_v2_p.png"), 0.72f, false);
        SavePacked(fur, Path.Combine(dir, "fur_v2_p.png"), 0.92f, false);
    }
}
'@

Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing
$target = Join-Path $PSScriptRoot '..\Assets\Resources\Textures\Character'
[CharacterTexGen]::Generate((Resolve-Path (New-Item -ItemType Directory -Force -Path $target)).Path)
Get-ChildItem $target -Filter *.png | ForEach-Object { "$($_.Name) $([math]::Round($_.Length/1kb,1))kb" }