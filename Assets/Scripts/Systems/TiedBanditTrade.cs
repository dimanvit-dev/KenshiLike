using UnityEngine;

/// <summary>
/// T-006: сдача связанных бандитов за награду — раненый бандит сдаётся (HP &lt; 12%),
/// герой связывает его (G в 3 м) и сдаёт страже/горожанину (диалог E) или торговцу
/// (кнопка в меню) за золото и репутацию Нейтралов.
/// </summary>
public static class TiedBanditTrade
{
    public const string ItemName = "связанный бандит";
    public const int GoldReward = 40;
    public const int RepReward = 2;

    public static string MenuLabel => $"Сдать связанного бандита — {GoldReward} золота, +{RepReward} репутации Нейтралов";
    public static string DialogueText => $"Сдать связанного бандита властям — {GoldReward} золота, +{RepReward} репутации Нейтралов";

    /// <summary>Сколько связанных бандитов в рюкзаке.</summary>
    public static int Count => Inventory.Get(ItemName);

    /// <summary>Сдать связанного бандита: +40 золота, +2 репутации Нейтралов. false — сдавать нечего.</summary>
    public static bool HandIn()
    {
        if (Inventory.Get(ItemName) <= 0) return false;

        Inventory.Remove(ItemName, 1);
        Inventory.Add("золото", GoldReward);
        Reputation.Add(Faction.Neutral, RepReward);

        ControlsHint.Notice($"Сдали связанного бандита: +{GoldReward} золота, +{RepReward} репутации Нейтралов");
        Debug.Log($"[T-006] сдача: +{GoldReward} зол., +{RepReward} реп. Нейтралов, осталось={Inventory.Get(ItemName)}");
        return true;
    }
}
