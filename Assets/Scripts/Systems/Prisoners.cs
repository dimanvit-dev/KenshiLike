using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-15: Пленные в лагерях — клетка у лагерей 2+ тира с 1-2 пленными (нейтральный Bandit).
/// Освобождение по F в 2.5 м от клетки: 20-40 золота и +3 репутации Нейтралов, охрана становится враждебной.
/// B-63: если вся охрана лагеря мертва (живых враждебных бандитов нет в 20 м от клетки) и герой в 40 м —
/// клетка открывается сама: та же награда (20-40 золота, +3 Нейтралов), но охрана НЕ становится враждебной.
/// </summary>
public class Prisoners : MonoBehaviour
{
    private static readonly List<Prisoners> _all = new List<Prisoners>();
    private List<Bandit> _prisoners = new List<Bandit>();
    private bool _cageBuilt;
    private int _tier; // B-31: тир лагеря для уровня освобождённого пленника
    private float _autoOpenT; // B-63: таймер автооткрытия (проверка каждые 1.5 с)
    private Vector3 _campCenter; // B-63: центр лагеря (для лога автооткрытия)

    /// <summary>Количество живых пленных (для DIAG).</summary>
    public static int AliveCount
    {
        get
        {
            int count = 0;
            foreach (var p in _all)
            {
                if (p == null) continue;
                foreach (var prisoner in p._prisoners)
                    if (prisoner != null && !prisoner.IsDead) count++;
            }
            return count;
        }
    }

    private void Awake()
    {
        _all.Add(this);
    }

    private void OnDestroy()
    {
        _all.Remove(this);
    }

    /// <summary>Построить клетку с пленными (вызывается из BanditCamp.Build для тиров 2+).</summary>
    public static void BuildCage(Vector3 center, WorldGenerator world, int tier, Faction faction)
    {
        if (tier < 2) return; // только для лагерей 2+ тира

        var go = new GameObject("PrisonCage");
        go.transform.position = center;
        var prisoners = go.AddComponent<Prisoners>();
        prisoners.BuildCageStructures(center, world, tier, faction);
    }

    private void BuildCageStructures(Vector3 center, WorldGenerator world, int tier, Faction faction)
    {
        _tier = tier; // B-31: сохранить тир для уровня освобождённого пленника
        _campCenter = center; // B-63: центр лагеря для лога автооткрытия
        // Клетка: 4 столба + прутья (без коллайдера, чтобы игрок не застревал)
        var batch = new ProceduralMesh.Batch();

        // Позиция клетки: 6-10 м от центра лагеря, случайный угол (не перекрывает наковальню/верстак)
        float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float rad = 6f + tier * 0.5f;
        Vector3 cagePos = new Vector3(center.x + Mathf.Cos(ang) * rad, 0f,
                                       center.z + Mathf.Sin(ang) * rad);
        cagePos.y = world.GetHeight(cagePos.x, cagePos.z); // M27: клетка — по земле, а не по высоте центра лагеря

        // 4 столба угла клетки
        float cageSize = 2f;
        for (int i = 0; i < 4; i++)
        {
            float px = cagePos.x + (i % 2 == 0 ? -cageSize : cageSize) * 0.5f;
            float pz = cagePos.z + (i < 2 ? -cageSize : cageSize) * 0.5f;
            batch.Add(ProceduralMesh.TaperedCylinder(5, 0.08f, 0.06f, 2.5f, 1),
                ProceduralMesh.TRS(new Vector3(px, 1.25f, pz), Quaternion.identity, Vector3.one),
                new Color(0.36f, 0.26f, 0.16f), SurfaceCodes.Wood);
        }

        // Прутья (вертикальные тонкие цилиндры)
        int bars = 6;
        for (int i = 0; i < bars; i++)
        {
            float t = (i + 0.5f) / bars;
            float bx = Mathf.Lerp(cagePos.x - cageSize * 0.5f, cagePos.x + cageSize * 0.5f, t);
            batch.Add(ProceduralMesh.TaperedCylinder(4, 0.03f, 0.03f, 2.2f, 1),
                ProceduralMesh.TRS(new Vector3(bx, 1.1f, cagePos.z - cageSize * 0.5f), Quaternion.identity, Vector3.one),
                new Color(0.4f, 0.4f, 0.42f), SurfaceCodes.Wood);
        }

        var mesh = batch.Build("CageMesh");
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(Color.white);

        // Пленные: 1-2 нейтральных Bandit с Hostile == false
        int prisonerCount = Random.Range(1, 3); // 1..2
        for (int i = 0; i < prisonerCount; i++)
        {
            var prisonerGo = new GameObject("Prisoner");
            prisonerGo.transform.position = cagePos + new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.5f, 0.5f));
            prisonerGo.transform.localScale = Vector3.one * Random.Range(0.95f, 1.1f);

            Bandit.ForceNextFaction(Faction.Neutral);
            var prisoner = prisonerGo.AddComponent<Bandit>();
            prisoner.SetHostile(false);
            prisoner.SetHome(cagePos, 0.5f); // сидит в клетке

            _prisoners.Add(prisoner);
        }

        _cageBuilt = true;
        Debug.Log($"[Prisoners] клетка построена: {prisonerCount} пленных @ {cagePos}");
    }

    private void Update()
    {
        if (!_cageBuilt || _prisoners.Count == 0) return;

        // Проверить, рядом ли игрок и нажал ли F
        var player = GameObject.Find("Player");
        if (player == null) return;

        // B-63: автооткрытие при мёртвой охране (раз в 1.5 с) — герой в 40 м, живых враждебных охранников в 20 м от клетки нет
        _autoOpenT += Time.deltaTime;
        if (_autoOpenT >= 1.5f)
        {
            _autoOpenT = 0f;
            if (TryAutoOpenIfGuardsDead(player.transform.position)) return;
        }

        float distToPlayer = Vector3.Distance(transform.position, player.transform.position);
        if (distToPlayer > 2.5f) return;

        // B-37: выкуп пленников по G — 100 золота, охрана остаётся нейтральной
        if (Input.GetKeyDown(KeyCode.G))
        {
            BuyPrisoners();
            return;
        }

        // B-17: у обыскиваемого трупа клавиша F принадлежит обыску
        if (Input.GetKeyDown(KeyCode.F) && !CorpseLoot.LootableWithin(player.transform.position, CorpseLoot.LootRadius))
        {
            FreePrisoners();
        }
    }

    /// <summary>B-37: выкупить пленников — 100 золота; охрана остаётся нейтральной, награда не выдаётся;
    /// один выкупленный остаётся рядом и доступен для найма по G (уровень = тир + 1), как в B-30.</summary>
    private void BuyPrisoners()
    {
        if (Inventory.Get("золото") < 100)
        {
            ControlsHint.Notice("Нужно 100 золота для выкупа пленников");
            return;
        }
        if (!Inventory.Remove("золото", 100)) return;

        int freed = 0;
        Bandit firstFreed = null;
        foreach (var prisoner in _prisoners)
        {
            if (prisoner == null || prisoner.IsDead) continue;

            prisoner.SetHostile(false);
            prisoner.SetHome(Vector3.zero, 0f); // свободен, убран привязки к лагерю

            // B-30/B-37: первый выкупленный — бывший пленник (бесплатный найм, уровень = тир + 1)
            if (firstFreed == null)
            {
                firstFreed = prisoner;
                prisoner.SetExPrisoner(true);
                prisoner.SetLevel(_tier + 1);
            }
            freed++;
        }

        if (freed > 0)
        {
            ControlsHint.Notice("Пленники выкуплены: −100 золота, охрана спокойна");
            GameAudio.PlayAt(transform.position, GameAudio.Hit, 0.6f, 1.0f);
            Debug.Log("[Prisoners] выкуп: 100 золота, охрана спокойна");

            // B-30/B-37: первый выкупленный остаётся рядом с клеткой (можно нанять через G)
            if (firstFreed != null)
            {
                firstFreed.transform.position = transform.position + Vector3.right * 2f;
                Debug.Log($"[Prisoner] выкупленный пленник остался рядом с клеткой, уровень={firstFreed.Level}");
            }

            // Уничтожить клетку и остальных пленных
            Destroy(gameObject);
        }
        else
        {
            // Пленных нет — вернуть золото (клетка пуста)
            Inventory.Add("золото", 100);
        }
    }

    private void FreePrisoners(bool makeGuardsHostile = true)
    {
        int freed = 0;
        Bandit firstFreed = null; // B-30: первый освобождённый останется рядом с клеткой
        foreach (var prisoner in _prisoners)
        {
            if (prisoner == null || prisoner.IsDead) continue;

            // Освобождённый уходит к ближайшему городу (или исчезает через 40 м/60 с)
            prisoner.SetHostile(false);
            prisoner.SetHome(Vector3.zero, 0f); // свободен, убран привязки к лагерю

            // B-30: отметить первого освобождённого как бывшего пленника (бесплатный найм, уровень = тир + 1)
            if (firstFreed == null)
            {
                firstFreed = prisoner;
                prisoner.SetExPrisoner(true);
                // B-31: уровень = тир лагеря + 1
                prisoner.SetLevel(_tier + 1);
            }
            freed++;
        }

        if (freed > 0)
        {
            // Награда: 20-40 золота и +3 репутации Нейтралов
            int gold = Random.Range(20, 41);
            Inventory.Add("золото", gold);
            Reputation.Add(Faction.Neutral, 3);
            GameProgress.PrisonersFreed++; // B-34: счётчик для квестов prisoner

            ControlsHint.Notice($"Пленные освобождены: +{gold} золота, +3 репутации Нейтралов");
            GameAudio.PlayAt(transform.position, GameAudio.Hit, 0.6f, 1.0f);

            // Охрана лагеря становится враждебной (если в 12 м есть живые охранники);
            // B-63: при автооткрытии (охрана мертва) охрана НЕ становится враждебной
            if (makeGuardsHostile) MakeGuardsHostile();

            // B-30: первый освобождённый остаётся рядом с клеткой (нейтральный союзник, можно нанять через G)
            if (firstFreed != null)
            {
                firstFreed.transform.position = transform.position + Vector3.right * 2f;
                Debug.Log($"[Prisoner] освобождённый пленник остался рядом с клеткой, уровень={firstFreed.Level}");
            }

            // Уничтожить клетку и остальных пленных
            Destroy(gameObject);
        }
    }

    /// <summary>B-63: если у клетки есть живые пленные, живых враждебных охранников в 20 м от клетки нет,
    /// а герой в 40 м — клетка открывается сама: те же последствия, что при F-освобождении, но без MakeGuardsHostile.
    /// Возвращает true, если клетка открыта (Update выходит).</summary>
    private bool TryAutoOpenIfGuardsDead(Vector3 heroPos)
    {
        // Есть живые пленные?
        bool anyAlive = false;
        foreach (var prisoner in _prisoners)
            if (prisoner != null && !prisoner.IsDead) { anyAlive = true; break; }
        if (!anyAlive) return false;

        // Герой в 40 м от клетки?
        if (Vector3.Distance(heroPos, transform.position) > 40f) return false;

        // В 20 м от клетки нет живых охранников (враждебных бандитов)?
        int guards = 0;
        foreach (var b in Bandit.All)
        {
            if (b == null || b.IsDead || !b.Hostile) continue;
            if (Vector3.Distance(b.transform.position, transform.position) <= 20f) { guards++; break; }
        }
        if (guards > 0) return false;

        // Открыть: те же последствия, что при F-освобождении, но охрана не становится враждебной
        FreePrisoners(false);
        Debug.Log($"[Prisoners] охрана мертва — пленники освобождены (лагерь {_campCenter.x:0},{_campCenter.z:0})");
        return true;
    }

    private void MakeGuardsHostile()
    {
        // Найти живых бандитов в 12 м и сделать их враждебными игроку
        var nearbyBandits = FindObjectsOfType<Bandit>();
        int madeHostile = 0;
        foreach (var b in nearbyBandits)
        {
            if (b == null || b.IsDead) continue;
            float dist = Vector3.Distance(transform.position, b.transform.position);
            if (dist <= 12f && !b.Hostile)
            {
                b.SetHostile(true);
                madeHostile++;
            }
        }
        if (madeHostile > 0)
            Debug.Log($"[Prisoners] охрана враждебна: {madeHostile} бандитов");
    }
}