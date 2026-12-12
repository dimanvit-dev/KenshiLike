using UnityEngine;

/// <summary>
/// Фракции пустоши (в духе Kenshi) — разные народы со своими пропорциями,
/// одеждой и формой головы:
///  - Пустынники (Dustmen): люди пустыни, среднее телосложение, лохмотья, каса/капюшон.
///  - Шек (Shek): насекомые — коренастые, хитиновые пластины, мандибулы и усики.
///  - Хиверы (Hivers): высокие и худые, маски, обтягивающий тёмный костюм.
/// Пропорции задаются множителями роста/телосложения и применяются к телу бандита.
/// </summary>
public enum Faction { Dustmen, Shek, Hivers, Neutral }

public static class Factions
{
    /// <summary>Случайная фракция: пустынники чаще всего, Шек и Хиверы реже.</summary>
    public static Faction Random()
    {
        float v = UnityEngine.Random.value;
        if (v < 0.52f) return Faction.Dustmen;
        if (v < 0.80f) return Faction.Shek;
        return Faction.Hivers;
    }

    /// <summary>N-3: строковый id фракции для тегов квестов («зачисти лагерь Y»).</summary>
    public static string Id(Faction f) => f.ToString();

    public static string Russian(Faction f)
    {
        switch (f)
        {
            case Faction.Shek: return "Шек";
            case Faction.Hivers: return "Хивер";
            case Faction.Neutral: return "Нейтрал";
            default: return "Пустынник";
        }
    }

    /// <summary>Пропорции фракции: множитель роста и множитель телосложения (ширины).</summary>
    public static void Proportions(Faction f, out float heightMul, out float buildMul)
    {
        switch (f)
        {
            case Faction.Shek:   heightMul = 1.06f; buildMul = 1.18f; break; // коренастые насекомые
            case Faction.Hivers: heightMul = 1.20f; buildMul = 0.82f; break; // высокие и худые
            default:             heightMul = 1.00f; buildMul = 1.00f; break;
        }
    }

    /// <summary>Основной цвет одежды/хитина фракции.</summary>
    public static Color Cloth(Faction f)
    {
        switch (f)
        {
            case Faction.Shek:   return new Color(0.32f, 0.34f, 0.20f); // хитиновая олива
            case Faction.Hivers: return new Color(0.19f, 0.19f, 0.25f); // тёмно-синий обтягивающий
            case Faction.Neutral:return new Color(0.36f, 0.38f, 0.40f); // нейтральный серый
            default:             return new Color(0.42f, 0.30f, 0.18f); // лохмотья коричневого
        }
    }

    /// <summary>Тёмный оттенок одежды (пояс, капюшон, маска).</summary>
    public static Color ClothDark(Faction f) => Cloth(f) * 0.6f;

    /// <summary>Цвет «кожи»/хитина лица.</summary>
    public static Color Skin(Faction f)
    {
        switch (f)
        {
            case Faction.Shek:   return new Color(0.46f, 0.43f, 0.30f); // хитин
            case Faction.Hivers: return new Color(0.60f, 0.54f, 0.50f); // бледно-серый
            case Faction.Neutral:return new Color(0.80f, 0.62f, 0.48f); // нейтральный смуглый
            default:             return new Color(0.78f, 0.58f, 0.45f); // смуглый
        }
    }

    /// <summary>Акцентный цвет (наплечники, отвороты, свечение).</summary>
    public static Color Accent(Faction f)
    {
        switch (f)
        {
            case Faction.Shek:   return new Color(0.55f, 0.45f, 0.15f); // янтарь хитина
            case Faction.Hivers: return new Color(0.45f, 0.20f, 0.22f); // тёмно-красный
            case Faction.Neutral:return new Color(0.25f, 0.42f, 0.45f); // нейтральный сине-зелёный
            default:             return new Color(0.52f, 0.13f, 0.12f); // тёмно-красный
        }
    }
}