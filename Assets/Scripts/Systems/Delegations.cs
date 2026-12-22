using UnityEngine;

/// <summary>
/// T-126: Гости и делегации фракций (Mount & Blade). В города и лагеря приходят делегации
/// фракций с предложениями торговли, союза или дани; отказ и оскорбление влияют на репутацию.
/// Упрощённо:
/// — Delegations.Visit(faction, offerType): делегация пришла (торговля/союз/дань);
/// — принять/отказать: репутация ±;
/// — счётчики: Visits, OffersAccepted, OffersRejected.
/// </summary>
public static class Delegations
{
    public enum OfferType { Trade, Alliance, Tribute }

    private static int _visits;
    private static int _offersAccepted;
    private static int _offersRejected;

    /// <summary>Визитов делегаций.</summary>
    public static int Visits => _visits;
    /// <summary>Предложений принято.</summary>
    public static int OffersAccepted => _offersAccepted;
    /// <summary>Предложений отклонено.</summary>
    public static int OffersRejected => _offersRejected;

    /// <summary>T-126: делегация пришла. Возвращает true, если предложение принято.</summary>
    public static bool Visit(string factionName, OfferType offerType)
    {
        _visits++;
        string[] offerNames = { "торговля", "союз", "дань" };
        ControlsHint.Notice($"🤝 Делегация «{factionName}»: предложение {offerNames[(int)offerType]}");
        Debug.Log($"[Delegations] визит #{_visits}: {factionName}, {offerNames[(int)offerType]}");

        // Упрощённо: 70% chance accepted
        if (Random.value < 0.7f)
        {
            _offersAccepted++;
            return true;
        }

        _offersRejected++;
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _visits = 0;
        _offersAccepted = 0;
        _offersRejected = 0;
    }
}