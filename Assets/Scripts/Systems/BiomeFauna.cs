using UnityEngine;

/// <summary>
/// T-024: фауна по биомам и миграции (RimWorld). Разные биомы дают разную фауну:
/// • Джунгли/болото — чаще волки (плотность ×1.5), реже стада (×0.5)
/// • Скалы/каньоны — чаще стада (×1.5), реже волки (×0.5)
/// • Пустыня/пепел/соль/руины — базовая частота (×1.0)
/// Миграции стад: центр стада дрейфует на 5–15 м каждые 30–60 с (пасётся).
/// </summary>
public static class BiomeFauna
{
    /// <summary>Множитель плотности волков в биоме (T-024).</summary>
    public static float WolfDensity(Biome b)
    {
        switch (b)
        {
            case Biome.Jungle:
            case Biome.Swamp: return 1.5f;   // в джунглях/болоте больше волков
            case Biome.Rocks:
            case Biome.Canyon: return 0.5f;  // в скалах/каньонах реже
            default: return 1.0f;
        }
    }

    /// <summary>Множитель плотности стад в биоме (T-024).</summary>
    public static float HerdDensity(Biome b)
    {
        switch (b)
        {
            case Biome.Rocks:
            case Biome.Canyon: return 1.5f;  // в скалах/каньонах больше стад
            case Biome.Jungle:
            case Biome.Swamp: return 0.5f;  // в джунглях/болоте реже
            default: return 1.0f;
        }
    }

    /// <summary>
    /// T-024: спавн волчьей стаи с учётом биома — если биом «не для волков»,
    /// с шансом 50% стаю не спавним (заменят стада, если они включены).
    /// Вызывается из SpawnDirector.SpawnWolfPack.
    /// </summary>
    public static bool ShouldSpawnWolvesHere(Vector3 pos)
    {
        var biome = BiomeMap.At(pos.x, pos.z);
        float density = WolfDensity(biome);
        // Базовая частота 1.0; если < 1.0 — с шансом (1 − density) стаю пропускаем
        if (density < 1.0f && Random.value > density)
        {
            Debug.Log($"[BiomeFauna] волки пропущены: биом {BiomeMap.Russian(biome)}, плотность {density:0.0}");
            return false;
        }
        return true;
    }

    /// <summary>
    /// T-024: спавн стада с учётом биома — если биом «не для стад»,
    /// с шансом 50% стадо не спавним.
    /// Вызывается из WildHerd.SpawnHerd.
    /// </summary>
    public static bool ShouldSpawnHerdHere(Vector3 pos)
    {
        var biome = BiomeMap.At(pos.x, pos.z);
        float density = HerdDensity(biome);
        if (density < 1.0f && Random.value > density)
        {
            Debug.Log($"[BiomeFauna] стадо пропущено: биом {BiomeMap.Russian(biome)}, плотность {density:0.0}");
            return false;
        }
        return true;
    }

    /// <summary>Сброс при новой игре (статических данных нет — заглушка).</summary>
    public static void ResetForNewGame() { }
}