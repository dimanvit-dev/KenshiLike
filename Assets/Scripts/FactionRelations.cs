/// <summary>
/// Отношения фракций пустоши. Три бандитские фракции (пустынники, Шек, хиверы) враждуют
/// между собой и с игроком — в духе Kenshi, где пустошь живёт своими войнами.
/// Нейтралы (охрана торговцев) ни с кем не дерутся.
/// Матрица вынесена из Bandit, чтобы правила менялись в одном месте.
/// </summary>
public static class FactionRelations
{
    /// <summary>Враждуют ли фракции между собой (нейтралы — ни с кем).</summary>
    public static bool AreHostile(Faction a, Faction b)
    {
        if (a == b) return false;
        if (a == Faction.Neutral || b == Faction.Neutral) return false;
        return true;
    }

    /// <summary>Фракция враждебна игроку.</summary>
    public static bool HostileToPlayer(Faction f) => f != Faction.Neutral;
}
