/// <summary>
/// Коды поверхностей для пропов и построек. Кодируются в альфе вершинного цвета
/// (alpha = код/5), чтобы один материал и один меш могли нести разные текстуры:
/// дерево, камень, крыша, штукатурка. 1.0 — без текстуры (плоский цвет).
/// </summary>
public static class SurfaceCodes
{
    public const float Wood = 0.92f;     // код 4.6 — доски, брёвна, балки
    public const float Stone = 0.94f;    // код 4.7 — кладка, валуны, колонны
    public const float Roof = 0.96f;     // код 4.8 — солома/камыш
    public const float Plaster = 0.98f;  // код 4.9 — стены домов
    public const float Flat = 1.0f;      // код 5.0 — без текстуры
}
