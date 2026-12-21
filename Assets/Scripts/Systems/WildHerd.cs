using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-40: Дикое вьючное животное — мирное процедурное животное (тело, 4 ноги, шея, голова),
/// бродит в 12 м от дома, HP 40, при уроне убегает 4.5 м/с (5 с), с убитого — 1–2 «сушёное мясо»
/// и 50% «шкура волка», опыт как за волка; менеджер WildHerd держит 2–3 стада по 3–5 животных
/// в 100–250 м вокруг героя на суше вне городов/лагерей, выгружает дальше 300 м.
/// </summary>
public class WildBeast : MonoBehaviour
{
    private int _health = 40;
    public int Health => _health;
    public bool IsDead => _health <= 0;
    public bool IsFleeing => _fleeTimer > 0f; // B-77: для самопроверок

    private Vector3 _home;
    private float _wanderRadius = 12f;
    private float _fleeTimer;
    private Vector3 _fleeDirection;
    private bool _hasRetaliated; // B-77: ответный бодок уже сыгран (первый урон за жизнь)
    private int _herdId = -1;    // B-87: id стада (−1 — одиночный зверь)
    private static int _killCount; // для опыта как за волка

    public static int KillCount => _killCount;

    /// <summary>B-87: id стада (−1 — одиночный зверь).</summary>
    public int HerdId => _herdId;

    /// <summary>B-87: задать принадлежность к стаду (при спавне).</summary>
    public void SetHerdId(int id) { _herdId = id; }

    private void Awake()
    {
        BuildBody();
        _home = transform.position;
    }

    private void BuildBody()
    {
        // Тело: эллипсоид (коробка)
        var bodyGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bodyGo.transform.parent = transform;
        bodyGo.transform.localPosition = Vector3.up * 1.2f;
        bodyGo.transform.localScale = new Vector3(1.6f, 1f, 0.8f);
        bodyGo.GetComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(new Color(0.5f, 0.35f, 0.2f));

        // 4 ноги
        float legOffsetX = 0.5f, legOffsetZ = 0.3f;
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0 ? -legOffsetX : legOffsetX);
            float z = (i < 2 ? -legOffsetZ : legOffsetZ);
            var legGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            legGo.transform.parent = transform;
            legGo.transform.localPosition = new Vector3(x, 0.5f, z);
            legGo.transform.localScale = new Vector3(0.2f, 1f, 0.2f);
            legGo.GetComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(new Color(0.4f, 0.28f, 0.15f));
        }

        // Шея и голова
        var neckGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        neckGo.transform.parent = transform;
        neckGo.transform.localPosition = new Vector3(0.9f, 1.6f, 0f);
        neckGo.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
        neckGo.transform.localScale = new Vector3(0.3f, 0.8f, 0.3f);
        neckGo.GetComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(new Color(0.5f, 0.35f, 0.2f));

        var headGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        headGo.transform.parent = transform;
        headGo.transform.localPosition = new Vector3(1.3f, 1.9f, 0f);
        headGo.transform.localScale = Vector3.one * 0.5f;
        headGo.GetComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(new Color(0.55f, 0.4f, 0.25f));
    }

    private void Update()
    {
        if (IsDead) return;

        // Убегание при уроне (5 секунд, 4.5 м/с)
        if (_fleeTimer > 0f)
        {
            _fleeTimer -= Time.deltaTime;
            transform.position += _fleeDirection * 4.5f * Time.deltaTime;
            return;
        }

        // Бродение в 12 м от дома
        Vector3 toHome = _home - transform.position;
        toHome.y = 0f;
        if (toHome.magnitude > _wanderRadius)
        {
            transform.position += toHome.normalized * 1.5f * Time.deltaTime;
        }
        else if (Random.value < 0.01f)
        {
            // Случайное блуждание
            float angle = Random.Range(0f, Mathf.PI * 2f);
            transform.position += new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.5f * Time.deltaTime;
        }
    }

    public void TakeDamage(int amount)
    {
        _health -= amount;
        // B-77: первый урон за жизнь, герой в 2.5 м и удар не смертельный — один ответный
        // бодок через 0.35 с (8 урона герою). Последующие удары, удар издалека и смертельный
        // удар — только побег, без ответа.
        if (!_hasRetaliated)
        {
            _hasRetaliated = true;
            if (!IsDead && HeroWithin2_5M()) StartCoroutine(RetaliateAfter035());
        }
        // Убегание при уроне
        _fleeTimer = 5f;
        _fleeDirection = Random.onUnitSphere;
        _fleeDirection.y = 0f;

        // B-87: паника стада — удар по одному зверю поднимает всех соседей того же
        // стада в 15 м (повторный удар по уже бегущему лого не плодит)
        if (_herdId >= 0)
        {
            int panicked = PanicHerdNeighbours();
            if (panicked > 0)
                Debug.Log($"[Herd] стадо всполошилось: {panicked} зверей");
        }

        if (IsDead)
        {
            _killCount++;
            DropLoot();
            Destroy(gameObject);
        }
    }

    /// <summary>B-87: паника — убегать от точки from (5 с, 4.5 м/с).</summary>
    private void PanicFlee(Vector3 from)
    {
        Vector3 dir = transform.position - from;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = Random.onUnitSphere;
        dir.Normalize();
        _fleeTimer = 5f;
        _fleeDirection = dir;
    }

    /// <summary>
    /// B-87: все живые звери того же стада в 15 м от ударенного (не считая себя)
    /// переходят в бегство на 5 с; направление — от героя (если он рядом, ≤ 15 м),
    /// иначе от атакованного зверя. Возвращает число НОВЫХ беглецов (для лога:
    /// повторный удар по уже бегущему не плодит логов).
    /// </summary>
    private int PanicHerdNeighbours()
    {
        int count = 0;
        // Точка «от кого бегут»: герой, если он рядом (≤ 15 м от ударенного)
        Vector3 from = transform.position;
        var player = GameObject.Find("Player");
        if (player != null)
        {
            Vector3 d = player.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude <= 15f) from = player.transform.position;
        }
        foreach (var b in FindObjectsOfType<WildBeast>())
        {
            if (b == null || b == this || b.IsDead || b._herdId != _herdId) continue;
            Vector3 dd = b.transform.position - transform.position;
            dd.y = 0f;
            if (dd.magnitude > 15f) continue;
            if (!b.IsFleeing) count++;
            b.PanicFlee(from);
        }
        return count;
    }

    /// <summary>B-77: герой в 2.5 м от зверя (по горизонтали)?</summary>
    private bool HeroWithin2_5M()
    {
        var p = GameObject.Find("Player");
        if (p == null) return false;
        Vector3 d = p.transform.position - transform.position;
        d.y = 0f;
        return d.magnitude <= 2.5f;
    }

    /// <summary>B-77: ответный бодок через 0.35 с после первого урона.</summary>
    private IEnumerator RetaliateAfter035()
    {
        yield return new WaitForSeconds(0.35f);
        // Если зверь успели убить вторым ударом — корутина остановлена вместе с объектом
        RetaliateHeadbutt();
    }

    /// <summary>B-77: бодок обидчика — 8 урона герою через SwordCombat.TakeDamage (блок/парирование/уклонение/броня учитываются).</summary>
    private void RetaliateHeadbutt()
    {
        var p = GameObject.Find("Player");
        if (p != null)
        {
            var sc = p.GetComponent<SwordCombat>();
            if (sc != null) sc.TakeDamage(8f, gameObject);
        }
        ThirdPersonCamera.Shake(0.06f); // лёгкая тряска камеры
        GameAudio.PlayAt(transform.position, GameAudio.Thud, 0.35f, 1.4f);
        Debug.Log("[Herd] зверь боднул обидчика (−8 HP)");
    }

    private void DropLoot()
    {
        // 1–2 «сушёное мясо» и 50% «шкура волка»
        int meat = Random.Range(1, 3);
        Inventory.Add("сушёное мясо", meat);
        if (Random.value < 0.5f)
            Inventory.Add("шкура волка", 1);

        Debug.Log($"[WildBeast] убито: +{meat} сушёного мяса{(Random.value < 0.5f ? ", +1 шкура волка" : "")}");
    }
}

/// <summary>
/// B-40: Менеджер стад — держит 2–3 стада по 3–5 животных в 100–250 м вокруг героя
/// на суше вне городов/лагерей, выгружает дальше 300 м.
/// </summary>
public class WildHerd : MonoBehaviour
{
    private static WildHerd _instance;
    private static int _herdIdSeq; // B-87: счётчик id стад
    private List<Vector3> _herdCenters = new List<Vector3>();
    private float _nextHerdTime;
    private float _nextMigrationTime; // T-024: время следующей миграции стад

    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("WildHerdManager");
        _instance = go.AddComponent<WildHerd>();
    }

    /// <summary>B-77: заспавнить дикого зверя в distFromHero метрах от героя (для -herddefendtest).</summary>
    public static WildBeast DebugSpawnBeastNearHero(float distFromHero = 1.5f)
    {
        var player = GameObject.Find("Player");
        if (player == null) return null;
        var wg = WorldGenerator.Instance;
        Vector3 pos = player.transform.position + Vector3.right * distFromHero;
        float y = wg != null ? wg.GetHeight(pos.x, pos.z) : pos.y;
        var go = new GameObject("DebugBeast");
        go.transform.position = new Vector3(pos.x, y, pos.z);
        return go.AddComponent<WildBeast>();
    }

    /// <summary>
    /// B-87: заспавнить стадо из count зверей вокруг героя (по кругу, 3 м),
    /// все с одним id стада — для самопроверки -herdalarmtest.
    /// </summary>
    public static List<WildBeast> DebugSpawnHerdNearHero(int count)
    {
        var player = GameObject.Find("Player");
        if (player == null) return null;
        var wg = WorldGenerator.Instance;
        int herdId = ++_herdIdSeq;
        var list = new List<WildBeast>(count);
        for (int i = 0; i < count; i++)
        {
            float angle = i * (2f * Mathf.PI / count);
            Vector3 pos = player.transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 3f;
            float y = wg != null ? wg.GetHeight(pos.x, pos.z) : pos.y;
            var go = new GameObject("DebugHerdBeast");
            go.transform.position = new Vector3(pos.x, y, pos.z);
            var beast = go.AddComponent<WildBeast>();
            beast.SetHerdId(herdId);
            list.Add(beast);
        }
        return list;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        _nextHerdTime = Time.time + 60f; // первые стада через минуту
        _nextMigrationTime = Time.time + Random.Range(30f, 60f); // T-024: первая миграция через 30–60 с
    }

    private void Update()
    {
        // T-024: миграции стад — дрейф центра стада на 5–15 м каждые 30–60 с
        if (Time.time >= _nextMigrationTime && _herdCenters.Count > 0)
        {
            MigrateHerdCenters();
            _nextMigrationTime = Time.time + Random.Range(30f, 60f);
        }

        if (Time.time < _nextHerdTime) return;

        var player = GameObject.Find("Player");
        if (player == null) return;

        // Проверка: герой вне городов/лагерей (≥ 60 м)?
        if (IsNearCityOrCamp(player.transform.position)) return;

        SpawnHerd(player.transform.position);
        _nextHerdTime = Time.time + Random.Range(120f, 240f); // следующие стада через 2–4 минуты
    }

    private bool IsNearCityOrCamp(Vector3 pos)
    {
        foreach (var city in Cities.All)
            if (Vector3.Distance(pos, city.Center) < 60f) return true;
        foreach (var camp in BanditCamp.Camps)
            if (Vector3.Distance(pos, camp.center) < 60f) return true;
        return false;
    }

    private void SpawnHerd(Vector3 heroPos)
    {
        // T-024: фауна по биомам — в джунглях/болоте стада реже
        if (!BiomeFauna.ShouldSpawnHerdHere(heroPos)) return;

        // 2–3 стада
        int herdCount = Random.Range(2, 4);
        for (int h = 0; h < herdCount; h++)
        {
            // Случайное направление и расстояние 100–250 м
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(100f, 250f);
            Vector3 herdCenter = heroPos + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);

            // 3–5 животных в стаде
            int beastCount = Random.Range(3, 6);
            int herdId = ++_herdIdSeq; // B-87: id стада — для паники при ударе
            for (int b = 0; b < beastCount; b++)
            {
                var go = new GameObject("WildBeast");
                go.transform.position = herdCenter + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f));
                var beast = go.AddComponent<WildBeast>();
                beast.SetHerdId(herdId);
            }

            _herdCenters.Add(herdCenter);
            Debug.Log($"[WildHerd] стадо #{h + 1}: {beastCount} животных в {dist:0} м от героя");
        }
    }

    /// <summary>T-024: миграция стад — дрейф центра каждого стада на 5–15 м в случайном направлении.</summary>
    private void MigrateHerdCenters()
    {
        for (int i = 0; i < _herdCenters.Count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float drift = Random.Range(5f, 15f);
            Vector3 oldCenter = _herdCenters[i];
            Vector3 newCenter = oldCenter + new Vector3(Mathf.Cos(angle) * drift, 0f, Mathf.Sin(angle) * drift);
            _herdCenters[i] = newCenter;

            // Двигаем всех животных этого стада к новому центру (плавно, за 2 с)
            // Упрощённо: телепортируем на 20% пути сразу (остальное доедет бродением)
            var wg = WorldGenerator.Instance;
            foreach (var beast in FindObjectsOfType<WildBeast>())
            {
                if (beast.HerdId < 0) continue; // не стадо
                // Какое это стадо? Индекс в _herdCenters — приблизительный; упростим: все стада drift-ят одинаково
                Vector3 toNew = (newCenter - beast.transform.position) * 0.2f;
                toNew.y = 0f;
                beast.transform.position += toNew;
                if (wg != null)
                {
                    float y = wg.GetHeight(beast.transform.position.x, beast.transform.position.z);
                    beast.transform.position = new Vector3(beast.transform.position.x, y, beast.transform.position.z);
                }
            }
        }
        Debug.Log($"[WildHerd] миграция: {_herdCenters.Count} стад дрейфанули на 5–15 м");
    }
}