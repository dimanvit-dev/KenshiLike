using System.Collections;
using UnityEngine;

/// <summary>
/// M28: самопроверка Долины новичка и обучения (флаг -tutorialtest).
/// Проверяет биом, Школу новичка (3 манекена, наставник, торговец, костёр), отсутствие врагов,
/// лагерей и городов в безопасном радиусе, шаги обучения, отдых у костра и завершение обучения.
/// </summary>
public class TutorialSelfTest : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(3f);

        var world = WorldGenerator.Instance;
        bool biomeOk = world != null
            && world.BiomeAt(0f, 0f) == Biome.Valley
            && world.BiomeAt(40f, 30f) == Biome.Valley
            && world.BiomeAt(220f, 220f) != Biome.Valley;

        int dummies = 0;
        foreach (var d in FindObjectsOfType<TrainingDummy>())
        {
            if (d == null) continue;
            Vector3 p = d.transform.position;
            if (p.x * p.x + p.z * p.z < 45f * 45f) dummies++;
        }

        var campCenter = new Vector3(TutorialCamp.CenterX, 0f, TutorialCamp.CenterZ);
        var mentor = FindObjectOfType<TutorialMentor>();
        bool mentorOk = mentor != null
            && Flat(mentor.transform.position, campCenter) < 15f
            && mentor.GetComponent<Bandit>() != null
            && !mentor.GetComponent<Bandit>().Hostile;

        bool traderOk = false;
        foreach (var t in FindObjectsOfType<Trader>())
            if (t != null && Flat(t.transform.position, campCenter) < 15f) { traderOk = true; break; }

        bool fireOk = FindObjectOfType<TutorialCampfire>() != null;

        int hostiles = 0;
        string hostileInfo = "";
        float safe = BiomeMap.ValleySafeRadius;
        foreach (var b in Bandit.All)
            if (b != null && !b.IsDead && b.Hostile && Flat(b.transform.position, Vector3.zero) < safe)
            {
                hostiles++;
                hostileInfo += $" {b.name}@{b.transform.position.x:0},{b.transform.position.z:0}";
            }
        foreach (var w in FindObjectsOfType<Wolf>())
            if (w != null && !w.IsDead && Flat(w.transform.position, Vector3.zero) < safe)
            {
                hostiles++;
                hostileInfo += $" Wolf@{w.transform.position.x:0},{w.transform.position.z:0}";
            }
        foreach (var r in FindObjectsOfType<Robot>())
            if (r != null && !r.IsDead && Flat(r.transform.position, Vector3.zero) < safe)
            {
                hostiles++;
                hostileInfo += $" {r.name}@{r.transform.position.x:0},{r.transform.position.z:0}";
            }

        int campsInside = 0;
        foreach (var c in BanditCamp.Camps)
            if (Flat(c.center, Vector3.zero) < safe) campsInside++;
        bool citiesInside = false;
        foreach (var c in Cities.All)
            if (Flat(c.Center, Vector3.zero) < safe) citiesInside = true;

        bool tutActive = Tutorial.Active && Tutorial.Mask == 0 && Tutorial.TotalSteps >= 15;

        // Отдых у костра: время → утро, шаг «Отдых у костра» засчитан
        bool restOk = TutorialCampfire.TryRestAtCampfire(TutorialCamp.FirePos);
        var dnc = FindObjectOfType<DayNightCycle>();
        float timeAfter = dnc != null ? dnc.TimeOfDay : -1f;
        bool restStep = Tutorial.Has(TutorialStep.Rest);
        restOk = restOk && Mathf.Abs(timeAfter - 7f) < 0.3f && restStep;

        // Завершение обучения: все шаги → Completed, затем возвращаем реальную маску
        int realMask = Tutorial.Mask;
        Tutorial.DebugCompleteAll();
        bool allOk = Tutorial.Completed && Tutorial.DoneCount == Tutorial.TotalSteps;
        Tutorial.DebugReset(realMask);

        bool ok = biomeOk && dummies >= 3 && mentorOk && traderOk && fireOk
                  && hostiles == 0 && campsInside == 0 && !citiesInside
                  && tutActive && restOk && allOk;

        Debug.Log($"[TutorialTest] биом={(biomeOk ? "Долина новичка" : "нет")}, манекенов={dummies}, " +
                  $"наставник={(mentorOk ? "да" : "нет")}, торговец={(traderOk ? "да" : "нет")}, костёр={(fireOk ? "да" : "нет")}, " +
                  $"врагов_в_долине={hostiles}{(hostileInfo.Length > 0 ? " [" + hostileInfo.Trim() + "]" : "")}, лагерей_в_долине={campsInside}, городов_в_долине={(citiesInside ? 1 : 0)}, " +
                  $"шагов={Tutorial.TotalSteps}, начало_обучения={(tutActive ? "ok" : "FAIL")}, " +
                  $"отдых_у_костра={(restOk ? "ok" : "FAIL")}, все_шаги={(allOk ? "ok" : "FAIL")}, ok={ok}");

        yield return new WaitForSeconds(0.5f);
        Application.Quit();
    }

    private static float Flat(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }
}
