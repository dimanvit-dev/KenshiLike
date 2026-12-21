using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Процедурные иконки предметов 64×64 — без внешних картинок. Рисуются кодом
/// в Color32-буфер: силуэты оружия, брони, бинта, золота, шкуры и т. п.
/// Иконки кешируются по ключу (id каталога Equipment или название расходника).
/// </summary>
public static class ItemIcons
{
    private const int S = 64;
    private static readonly Dictionary<string, Texture2D> _cache = new Dictionary<string, Texture2D>();

    private static readonly Color32 Bg = new Color32(28, 24, 20, 255);
    private static readonly Color32 Steel = new Color32(196, 200, 208, 255);
    private static readonly Color32 SteelDark = new Color32(120, 124, 134, 255);
    private static readonly Color32 Wood = new Color32(122, 84, 48, 255);
    private static readonly Color32 WoodDark = new Color32(84, 56, 30, 255);
    private static readonly Color32 Gold = new Color32(232, 190, 72, 255);
    private static readonly Color32 GoldDark = new Color32(168, 128, 30, 255);
    private static readonly Color32 Cloth = new Color32(122, 96, 64, 255);
    private static readonly Color32 White = new Color32(236, 236, 232, 255);
    private static readonly Color32 Red = new Color32(168, 48, 42, 255);
    private static readonly Color32 Green = new Color32(96, 150, 70, 255);

    public static Texture2D Get(string key)
    {
        if (string.IsNullOrEmpty(key)) key = "?";
        if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

        var px = NewBuffer();
        switch (key)
        {
            case "katana_rusty": DrawSword(px, 14, true); break;
            case "katana": DrawSword(px, 18, true); break;
            case "wakizashi": DrawSword(px, 12, true); break;
            case "spear": DrawSpear(px, false); break;
            case "staff": DrawStaff(px); break;
            case "naginata": DrawSpear(px, true); break;
            case "hammer": DrawHammer(px); break;
            case "sickle": DrawSickle(px); break;
            case "guardian_blade": DrawSword(px, 22, true); break;

            case "rags": DrawArmor(px, new Color32(120, 96, 68, 255)); break;
            case "leather": DrawArmor(px, new Color32(150, 104, 58, 255)); break;
            case "padded": DrawArmor(px, new Color32(122, 116, 92, 255)); break;
            case "chain": DrawArmor(px, new Color32(150, 156, 160, 255)); break;
            case "scale": DrawArmor(px, new Color32(120, 138, 128, 255)); break;
            case "lacquer": DrawArmor(px, new Color32(148, 52, 44, 255)); break;
            case "plate": DrawArmor(px, new Color32(92, 96, 128, 255)); break;

            case "бинт": DrawBandage(px); break;
            case "золото": DrawCoin(px); break;
            case "шкура волка": DrawPelt(px); break;
            case "сушёное мясо": DrawMeat(px); break;
            case "хлеб": DrawBread(px); break;
            case "целебное зелье": DrawFlask(px); break;
            case "аптечка": DrawMedkit(px); break;
            case "верёвка": DrawRope(px); break;
            case "факел": DrawTorch(px); break;
            case "железо": DrawIron(px); break;
            case "ткань": DrawCloth(px); break;
            case "кожа": DrawPelt(px); break; // T-025: выделанная кожа (используем иконку шкуры)
            case "железная пластина": DrawIron(px); break; // T-025: сплющенное железо (используем иконку железа)

            default: // неизвестный предмет — вопросительный силуэт
                Rect(px, 18, 14, 46, 22, SteelDark);
                Rect(px, 40, 22, 46, 40, SteelDark);
                Rect(px, 34, 40, 40, 50, SteelDark);
                break;
        }

        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        tex.SetPixels32(px);
        tex.Apply();
        _cache[key] = tex;
        return tex;
    }

    // ---------- предметы ----------

    /// <summary>Клинок по диагонали: сталь + гарда + рукоять.</summary>
    private static void DrawSword(Color32[] px, int bladeLen, bool katana)
    {
        Line(px, 16, 48, 16 + bladeLen + 14, 48 - bladeLen - 14, 3, Steel);
        Line(px, 16, 48, 16 + bladeLen + 14, 48 - bladeLen - 14, 1, SteelDark);
        // гарда
        Line(px, 20, 40, 30, 50, 3, Gold);
        // рукоять
        Line(px, 10, 54, 20, 44, 4, katana ? Red : Wood);
        Circle(px, 54, 14, 3, Gold); // навершие
    }

    private static void DrawSpear(Color32[] px, bool naginata)
    {
        Line(px, 10, 54, 50, 14, 3, Wood);
        Line(px, 10, 54, 50, 14, 1, WoodDark);
        if (naginata) // изогнутое лезвие
        {
            Line(px, 50, 14, 58, 6, 3, Steel);
            Line(px, 50, 14, 40, 8, 3, Steel);
        }
        else
        {
            Triangle(px, 50, 6, 60, 14, 44, 20, Steel);
        }
    }

    private static void DrawStaff(Color32[] px)
    {
        Line(px, 12, 52, 52, 12, 4, Wood);
        Circle(px, 12, 52, 4, WoodDark);
        Circle(px, 52, 12, 4, WoodDark);
        Line(px, 20, 44, 44, 20, 1, Cloth);
    }

    private static void DrawSickle(Color32[] px)
    {
        Line(px, 14, 52, 30, 36, 4, Wood);
        // серп: дуга из коротких отрезков
        Line(px, 30, 36, 40, 26, 3, Steel);
        Line(px, 40, 26, 50, 24, 3, Steel);
        Line(px, 50, 24, 56, 30, 3, Steel);
    }

    /// <summary>Кувалда: рукоять и массивная стальная голова.</summary>
    private static void DrawHammer(Color32[] px)
    {
        Line(px, 14, 52, 42, 28, 5, Wood);
        Line(px, 14, 52, 42, 28, 2, WoodDark);
        Rect(px, 30, 12, 54, 28, Steel);
        Rect(px, 30, 12, 54, 16, SteelDark);
        Rect(px, 34, 24, 50, 30, SteelDark);
    }

    /// <summary>Торс с наплечниками: цвет зависит от брони.</summary>
    private static void DrawArmor(Color32[] px, Color32 color)
    {
        Rect(px, 22, 16, 42, 50, color);           // корпус
        Rect(px, 16, 18, 22, 28, color);           // плечо L
        Rect(px, 42, 18, 48, 28, color);           // плечо R
        Rect(px, 26, 22, 38, 24, Lighten(color));  // ворот
        Rect(px, 24, 40, 40, 44, Darken(color));   // пояс
        Line(px, 32, 24, 32, 40, 1, Darken(color));// застёжка
    }

    private static void DrawBandage(Color32[] px)
    {
        Circle(px, 32, 32, 18, White);
        Circle(px, 32, 32, 12, new Color32(214, 210, 200, 255));
        Rect(px, 30, 16, 34, 48, new Color32(198, 194, 184, 255));
        Rect(px, 18, 30, 46, 34, Red);
    }

    private static void DrawCoin(Color32[] px)
    {
        Circle(px, 32, 32, 20, GoldDark);
        Circle(px, 32, 32, 17, Gold);
        Rect(px, 28, 24, 36, 40, GoldDark);
        Rect(px, 24, 30, 40, 34, GoldDark);
    }

    private static void DrawPelt(Color32[] px)
    {
        var fur = new Color32(150, 132, 112, 255);
        Rect(px, 16, 20, 48, 46, fur);
        Rect(px, 12, 22, 20, 30, fur);
        Rect(px, 44, 22, 52, 30, fur);
        Rect(px, 24, 16, 40, 22, fur);
        Line(px, 20, 24, 44, 44, 1, new Color32(110, 96, 80, 255));
    }

    private static void DrawMeat(Color32[] px)
    {
        Circle(px, 40, 26, 14, new Color32(140, 78, 54, 255));
        Line(px, 30, 34, 14, 52, 5, White);
        Circle(px, 40, 26, 5, new Color32(180, 110, 80, 255));
    }

    private static void DrawBread(Color32[] px)
    {
        Circle(px, 32, 34, 18, new Color32(190, 148, 84, 255));
        Rect(px, 14, 34, 50, 46, new Color32(190, 148, 84, 255));
        Line(px, 24, 26, 30, 40, 1, new Color32(150, 112, 58, 255));
        Line(px, 36, 24, 42, 38, 1, new Color32(150, 112, 58, 255));
    }

    private static void DrawFlask(Color32[] px)
    {
        Rect(px, 28, 12, 36, 24, WoodDark);      // горлышко
        Triangle(px, 20, 52, 44, 52, 32, 20, new Color32(80, 150, 120, 255));
        Rect(px, 22, 44, 42, 50, new Color32(120, 210, 170, 255));
    }

    private static void DrawMedkit(Color32[] px)
    {
        Rect(px, 14, 20, 50, 52, White);
        Rect(px, 30, 24, 34, 48, Red);
        Rect(px, 20, 32, 44, 36, Red);
    }

    private static void DrawRope(Color32[] px)
    {
        Circle(px, 32, 32, 18, Wood);
        Circle(px, 32, 32, 14, Bg);
        Circle(px, 32, 32, 10, Wood);
        Circle(px, 32, 32, 6, Bg);
    }

    private static void DrawTorch(Color32[] px)
    {
        Line(px, 26, 54, 34, 30, 5, Wood);
        Circle(px, 36, 22, 10, new Color32(230, 140, 40, 255));
        Circle(px, 36, 20, 6, new Color32(250, 210, 90, 255));
    }

    /// <summary>Слитки железа: два ряда металла со тёмными гранями.</summary>
    private static void DrawIron(Color32[] px)
    {
        var metal = new Color32(122, 128, 136, 255);
        var dark = new Color32(74, 80, 88, 255);
        Rect(px, 14, 36, 50, 48, metal);
        Rect(px, 14, 36, 50, 40, dark);
        Rect(px, 20, 22, 56, 36, metal);
        Rect(px, 20, 22, 56, 26, dark);
        Line(px, 18, 44, 46, 44, 1, dark);
    }

    /// <summary>Сложенная ткань: два слоя с тёмными швами.</summary>
    private static void DrawCloth(Color32[] px)
    {
        var cloth = new Color32(170, 150, 114, 255);
        var shade = new Color32(126, 108, 78, 255);
        Rect(px, 14, 20, 50, 31, cloth);
        Rect(px, 18, 31, 54, 42, shade);
        Rect(px, 14, 42, 50, 53, cloth);
        Line(px, 20, 27, 44, 27, 1, shade);
        Line(px, 20, 47, 44, 47, 1, shade);
    }

    // ---------- примитивы ----------

    private static Color32[] NewBuffer()
    {
        var px = new Color32[S * S];
        for (int i = 0; i < px.Length; i++) px[i] = Bg;
        return px;
    }

    private static void Rect(Color32[] px, int x0, int y0, int x1, int y1, Color32 c)
    {
        for (int y = Mathf.Max(0, y0); y < Mathf.Min(S, y1); y++)
            for (int x = Mathf.Max(0, x0); x < Mathf.Min(S, x1); x++)
                px[y * S + x] = c;
    }

    private static void Circle(Color32[] px, int cx, int cy, int r, Color32 c)
    {
        int r2 = r * r;
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
                if (x * x + y * y <= r2)
                {
                    int ix = cx + x, iy = cy + y;
                    if (ix >= 0 && ix < S && iy >= 0 && iy < S) px[iy * S + ix] = c;
                }
    }

    private static void Line(Color32[] px, int x0, int y0, int x1, int y1, int thickness, Color32 c)
    {
        int dx = Mathf.Abs(x1 - x0), dy = Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
        int err = dx - dy, half = thickness / 2;

        while (true)
        {
            for (int oy = -half; oy <= half; oy++)
                for (int ox = -half; ox <= half; ox++)
                {
                    int ix = x0 + ox, iy = y0 + oy;
                    if (ix >= 0 && ix < S && iy >= 0 && iy < S) px[iy * S + ix] = c;
                }

            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 > -dy) { err -= dy; x0 += sx; }
            if (e2 < dx) { err += dx; y0 += sy; }
        }
    }

    private static void Triangle(Color32[] px, int ax, int ay, int bx, int by, int cx, int cy, Color32 c)
    {
        int minX = Mathf.Max(0, Mathf.Min(ax, Mathf.Min(bx, cx)));
        int maxX = Mathf.Min(S - 1, Mathf.Max(ax, Mathf.Max(bx, cx)));
        int minY = Mathf.Max(0, Mathf.Min(ay, Mathf.Min(by, cy)));
        int maxY = Mathf.Min(S - 1, Mathf.Max(ay, Mathf.Max(by, cy)));

        float d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy);
        if (Mathf.Abs(d) < 0.001f) return;

        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                float a = ((by - cy) * (x - cx) + (cx - bx) * (y - cy)) / d;
                float b = ((cy - ay) * (x - cx) + (ax - cx) * (y - cy)) / d;
                float cc = 1f - a - b;
                if (a >= 0f && b >= 0f && cc >= 0f) px[y * S + x] = c;
            }
    }

    private static Color32 Lighten(Color32 c) =>
        new Color32((byte)Mathf.Min(255, c.r + 40), (byte)Mathf.Min(255, c.g + 40), (byte)Mathf.Min(255, c.b + 40), 255);

    private static Color32 Darken(Color32 c) =>
        new Color32((byte)(c.r * 0.6f), (byte)(c.g * 0.6f), (byte)(c.b * 0.6f), 255);
}
