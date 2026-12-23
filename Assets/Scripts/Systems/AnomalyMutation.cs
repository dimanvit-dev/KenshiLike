using UnityEngine;

/// <summary>
/// T-234: Мутация аномалий после выбросов (S.T.A.L.K.E.R./Kenshi). После выброса
/// аномалии меняют расположение и тип, открываются новые артефакты; старые карты
/// и маршруты становятся опасными. Упрощённо:
/// — AnomalyMutation.Mutate(): запустить мутацию аномалий;
/// — счётчики: Mutations.
/// </summary>
public static class AnomalyMutation
{
    private static int _mutations;

    /// <summary>Мутаций аномалий.</summary>
    public static int Mutations => _mutations;

    /// <summary>T-234: мутация аномалий после выброса.</summary>
    public static void Mutate()
    {
        _mutations++;
        ControlsHint.Notice("☢️ Выброс: аномалии мутируют, старые карты опасны");
        Debug.Log($"[AnomalyMutation] мутация #{_mutations}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _mutations = 0;
    }
}