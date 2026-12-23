# Генератор растровых текстур земли (512x512, тайлящиеся).
# Запуск: powershell -ExecutionPolicy Bypass -File Tools\gen_terrain_textures.ps1
# Результат: Assets\Resources\Textures\Terrain\*.png (sand, rock, grass, mud, ruins).
# M35/G01: базовое разрешение поднято 256→512; координаты рисунка масштабированы (u,v = x,y * 0.5),
# чтобы масштаб пятен/ряби/швов в текстурном пространстве совпал с 256-версией.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$code = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

public static class TerrainTexGen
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

    static float SmoothStep(float a, float b, float v)
    {
        float t = Clamp01((v - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    static void Save(float[,] g, string path)
    {
        var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                int c = (int)Math.Round(Clamp01(g[x, y]) * 255.0);
                bmp.SetPixel(x, y, Color.FromArgb(255, c, c, c));
            }
        bmp.Save(path, ImageFormat.Png);
        bmp.Dispose();
    }

    // M35/G03: улучшенные нормали — Sobel 3x3 с wrap-краями (бесшовно), нормализация,
    // второй слой микрорельефа из per-pixel зерна (половина шага), синий канал аккуратный.
    static void SaveNormal(float[,] g, string path, float strength)
    {
        var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                // Sobel по X и Y с заворотом краёв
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

                // Микрорельеф: per-pixel зерно как второй слой (сглаженный центральными разностями)
                float micro = (Hash(x, y) - Hash((x - 1 + S) % S, y)) * 0.5f;
                sx += micro;

                float dx = sx * 0.125f;   // Sobel / 8 — сила сопоставима с центральной разностью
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
    // Color.FromArgb не принимает 5 каналов — собираем ARGB int вручную.
    static void SavePacked(float[,] g, string path, float roughness, bool metallic)
    {
        var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                // AO из локальных впадин: height ниже среднего соседнего окна → темнее
                float h = Clamp01(g[x, y]);
                float hAvg = 0f;
                for (int oy = -2; oy <= 2; oy++)
                    for (int ox = -2; ox <= 2; ox++)
                        hAvg += Clamp01(g[(x + ox + S) % S, (y + oy + S) % S]);
                hAvg /= 25f;
                float cav = Clamp01((hAvg - h) * 6f);          // 0 — нет впадины, 1 — глубокая
                int ao = (int)Math.Round((0.65f + 0.35f * (1f - cav)) * 255f);

                // Roughness: базовое значение + мелкая вариация по зерну
                float rv = roughness + 0.06f * (Hash(x, y) - 0.5f);
                int rough = (int)Math.Round(Clamp01(rv) * 255f);

                int metalB = metallic ? 230 : 13;               // 0.9 / 0.05
                int alpha = (int)Math.Round(h * 255f);
                int argb = (alpha << 24) | (ao << 16) | (rough << 8) | metalB;
                bmp.SetPixel(x, y, Color.FromArgb(argb));
            }
        bmp.Save(path, ImageFormat.Png);
        bmp.Dispose();
    }

    // M35/G04: вариант _v2 — смещение координат на (137, 291) даёт другой детерминированный
    // рисунок при той же палитре и масштабе; швы/трещины/волокна отличаются, края бесшовные.
    const int VOX = 137, VOY = 291;

    static float HashV(int x, int y) { return Hash(x + VOX, y + VOY); }

    public static void Generate(string dir)
    {
        Directory.CreateDirectory(dir);

        var sand = new float[S, S];
        var rock = new float[S, S];
        var grass = new float[S, S];
        var mud = new float[S, S];
        var ruins = new float[S, S];

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                // u,v — масштабированные координаты (вид 256-версии при S=512)
                float u = x * 0.5f, v = y * 0.5f;

                // Песок: ветровые ряби и мелкое зерно
                float dune = (float)Math.Sin((u * 0.85 + v * 0.42) * 0.42 + Fbm(u / 42f, v / 42f, 8) * 7.0);
                float grain = Hash(x, y) - 0.5f;
                sand[x, y] = 0.92f + 0.035f * dune + 0.03f * grain + 0.035f * (Fbm(u / 22f, v / 22f, 8) - 0.5f);

                // Скалы: трещины по fbm, слоистость и зерно
                float f = Math.Abs(Fbm(u / 36f, v / 36f, 8) - 0.5f);
                float crack = SmoothStep(0.0f, 0.045f, f);
                float strata = 0.94f + 0.05f * (float)Math.Sin(v * 0.16 + Fbm(u / 70f, v / 70f, 8) * 6.0);
                rock[x, y] = (0.78f + 0.20f * crack) * strata + 0.045f * (Hash(x, y) - 0.5f);

                // Джунгли: пятна травы и мелкие былинки
                float clump = Fbm(u / 26f, v / 26f, 8);
                float blades = Fbm(u / 6f, v / 11f, 16);
                grass[x, y] = 0.84f + 0.13f * clump + 0.07f * (blades - 0.5f) + 0.03f * (Hash(x, y) - 0.5f);

                // Болото: мокрые пятна и слабая рябь
                float wet = Fbm(u / 30f, v / 30f, 8);
                float ripple = (float)Math.Sin((u + v) * 0.30 + wet * 8.0) * 0.5f + 0.5f;
                mud[x, y] = 0.78f + 0.14f * wet + 0.05f * ripple * (1f - wet) + 0.04f * (Hash(x, y) - 0.5f);

                // Руины: швы каменных плит, трещины и пепел
                float cx = Math.Abs(((u % 32f) + 32f) % 32f - 16f) / 16f;
                float cy = Math.Abs(((v % 32f) + 32f) % 32f - 16f) / 16f;
                float seam = SmoothStep(0.0f, 0.20f, Math.Min(cx, cy));
                float f2 = Math.Abs(Fbm(u / 30f, v / 30f, 8) - 0.5f);
                float crack2 = SmoothStep(0.0f, 0.035f, f2);
                float ash = Hash(x, y) - 0.5f;
                ruins[x, y] = (0.80f + 0.20f * Math.Min(seam, crack2)) + 0.05f * ash;
            }
        }

        Save(sand, Path.Combine(dir, "sand.png"));
        Save(rock, Path.Combine(dir, "rock.png"));
        Save(grass, Path.Combine(dir, "grass.png"));
        Save(mud, Path.Combine(dir, "mud.png"));
        Save(ruins, Path.Combine(dir, "ruins.png"));

        SaveNormal(sand, Path.Combine(dir, "sand_n.png"), 1.2f);
        SaveNormal(rock, Path.Combine(dir, "rock_n.png"), 2.0f);
        SaveNormal(grass, Path.Combine(dir, "grass_n.png"), 1.5f);
        SaveNormal(mud, Path.Combine(dir, "mud_n.png"), 1.2f);
        SaveNormal(ruins, Path.Combine(dir, "ruins_n.png"), 1.8f);

        // M35/G02: PBR-маски (roughness-ориентиры: sand 0.86, rock 0.70, grass 0.80, mud 0.55, ruins 0.82)
        SavePacked(sand, Path.Combine(dir, "sand_p.png"), 0.86f, false);
        SavePacked(rock, Path.Combine(dir, "rock_p.png"), 0.70f, false);
        SavePacked(grass, Path.Combine(dir, "grass_p.png"), 0.80f, false);
        SavePacked(mud, Path.Combine(dir, "mud_p.png"), 0.55f, false);
        SavePacked(ruins, Path.Combine(dir, "ruins_p.png"), 0.82f, false);

        // M35/G04: варианты _v2 (смещённый hash → другой детерминированный рисунок)
        GenerateVariant(dir);
    }

    static void GenerateVariant(string dir)
    {
        var sand = new float[S, S];
        var rock = new float[S, S];
        var grass = new float[S, S];
        var mud = new float[S, S];
        var ruins = new float[S, S];

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float u = x * 0.5f, v = y * 0.5f;
                float dune = (float)Math.Sin((u * 0.85 + v * 0.42) * 0.42 + Fbm(u / 42f, v / 42f, 8) * 7.0);
                float grain = HashV(x, y) - 0.5f;
                sand[x, y] = 0.92f + 0.035f * dune + 0.03f * grain + 0.035f * (Fbm(u / 22f, v / 22f, 8) - 0.5f);

                float f = Math.Abs(Fbm(u / 36f, v / 36f, 8) - 0.5f);
                float crack = SmoothStep(0.0f, 0.045f, f);
                float strata = 0.94f + 0.05f * (float)Math.Sin(v * 0.16 + Fbm(u / 70f, v / 70f, 8) * 6.0);
                rock[x, y] = (0.78f + 0.20f * crack) * strata + 0.045f * (HashV(x, y) - 0.5f);

                float clump = Fbm(u / 26f, v / 26f, 8);
                float blades = Fbm(u / 6f, v / 11f, 16);
                grass[x, y] = 0.84f + 0.13f * clump + 0.07f * (blades - 0.5f) + 0.03f * (HashV(x, y) - 0.5f);

                float wet = Fbm(u / 30f, v / 30f, 8);
                float ripple = (float)Math.Sin((u + v) * 0.30 + wet * 8.0) * 0.5f + 0.5f;
                mud[x, y] = 0.78f + 0.14f * wet + 0.05f * ripple * (1f - wet) + 0.04f * (HashV(x, y) - 0.5f);

                float cx = Math.Abs(((u % 32f) + 32f) % 32f - 16f) / 16f;
                float cy = Math.Abs(((v % 32f) + 32f) % 32f - 16f) / 16f;
                float seam = SmoothStep(0.0f, 0.20f, Math.Min(cx, cy));
                float f2 = Math.Abs(Fbm(u / 30f, v / 30f, 8) - 0.5f);
                float crack2 = SmoothStep(0.0f, 0.035f, f2);
                float ash = HashV(x, y) - 0.5f;
                ruins[x, y] = (0.80f + 0.20f * Math.Min(seam, crack2)) + 0.05f * ash;
            }
        }

        Save(sand, Path.Combine(dir, "sand_v2.png"));
        Save(rock, Path.Combine(dir, "rock_v2.png"));
        Save(grass, Path.Combine(dir, "grass_v2.png"));
        Save(mud, Path.Combine(dir, "mud_v2.png"));
        Save(ruins, Path.Combine(dir, "ruins_v2.png"));

        SaveNormal(sand, Path.Combine(dir, "sand_v2_n.png"), 1.2f);
        SaveNormal(rock, Path.Combine(dir, "rock_v2_n.png"), 2.0f);
        SaveNormal(grass, Path.Combine(dir, "grass_v2_n.png"), 1.5f);
        SaveNormal(mud, Path.Combine(dir, "mud_v2_n.png"), 1.2f);
        SaveNormal(ruins, Path.Combine(dir, "ruins_v2_n.png"), 1.8f);

        SavePacked(sand, Path.Combine(dir, "sand_v2_p.png"), 0.86f, false);
        SavePacked(rock, Path.Combine(dir, "rock_v2_p.png"), 0.70f, false);
        SavePacked(grass, Path.Combine(dir, "grass_v2_p.png"), 0.80f, false);
        SavePacked(mud, Path.Combine(dir, "mud_v2_p.png"), 0.55f, false);
        SavePacked(ruins, Path.Combine(dir, "ruins_v2_p.png"), 0.82f, false);
    }
}
'@

Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing
$target = Join-Path $PSScriptRoot '..\Assets\Resources\Textures\Terrain'
[TerrainTexGen]::Generate((Resolve-Path (New-Item -ItemType Directory -Force -Path $target)).Path)
Get-ChildItem $target -Filter *.png | ForEach-Object { "$($_.Name) $([math]::Round($_.Length/1kb,1))kb" }