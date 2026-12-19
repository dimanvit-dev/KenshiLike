using UnityEngine;

namespace Poi
{
    /// <summary>
    /// C-5: Караванная стоянка — навес, костёр, вьючные животные, тюки; отдых у костра ускоряет лечение.
    /// </summary>
    public class CaravanStop : MonoBehaviour
    {
        private static bool _initialized;
        private static WorldGenerator _world;
        private static int _seed;

        /// <summary>
        /// Инициализировать стоянку: сохранить world/seed (C-7: постройка происходит через стриминг).
        /// </summary>
        public static void Initialize(WorldGenerator world, int seed)
        {
            if (_initialized) return;
            _initialized = true;
            _world = world;
            _seed = seed;
            // Стартовая постройка отключена — стриминг в PoiManager.Update
        }

        /// <summary>
        /// C-7: Построить караванную стоянку в данной позиции (вызывается из PoiManager при стриминге).
        /// B-22: всё содержимое — под корневым объектом ячейки (root).
        /// B-47: стационарный торговец у навеса/костра.
        /// </summary>
        public static void BuildAt(Vector3 center, long cellKey, Transform root)
        {
            if (_world == null) return;

            // Построить геометрию стоянки
            BuildStopGeometry(center, root);

            // B-47: стационарный торговец (Food/General, Neutral, без охраны)
            SpawnTrader(center, root);

            // Зарегистрировать POI
            PoiInfo info = new PoiInfo
            {
                Pos = center,
                Name = "Караванная стоянка",
                Kind = PoiKind.CaravanStop,
                CellKey = cellKey,
                Root = root.gameObject
            };
            PoiManager.Register(info);

            Debug.Log($"[Poi] караванная стоянка построена ({center.x:0},{center.z:0})");
        }

        private static void BuildStopGeometry(Vector3 center, Transform root)
        {
            float groundY = _world.MinHeightAround(center.x, center.z, 6f);
            center = new Vector3(center.x, groundY, center.z);

            var batch = new ProceduralMesh.Batch();
            var woodMat = GameShaders.CreateMaterial(new Color(0.42f, 0.30f, 0.18f));
            var clothMat = GameShaders.CreateMaterial(new Color(0.68f, 0.55f, 0.38f));
            var fireMat = GameShaders.CreateMaterial(new Color(0.95f, 0.45f, 0.15f));

            // Навес на 4 столбах
            const float canopySize = 6f;
            const float canopyHeight = 2.5f;
            const float postRadius = 0.15f;
            var postMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            var canopyMesh = ProceduralMesh.Prim(PrimitiveType.Cube);

            Vector3[] postPositions = new Vector3[]
            {
                center + new Vector3(-canopySize * 0.5f, canopyHeight * 0.5f, -canopySize * 0.5f),
                center + new Vector3(canopySize * 0.5f, canopyHeight * 0.5f, -canopySize * 0.5f),
                center + new Vector3(-canopySize * 0.5f, canopyHeight * 0.5f, canopySize * 0.5f),
                center + new Vector3(canopySize * 0.5f, canopyHeight * 0.5f, canopySize * 0.5f)
            };
            foreach (var postPos in postPositions)
            {
                Matrix4x4 postTrs = ProceduralMesh.TRS(postPos, Quaternion.identity, new Vector3(postRadius, canopyHeight, postRadius));
                batch.Add(postMesh, postTrs, woodMat.color, SurfaceCodes.Wood);
            }

            // Навес (крыша)
            Matrix4x4 canopyTrs = ProceduralMesh.TRS(center + Vector3.up * canopyHeight, Quaternion.identity, new Vector3(canopySize, 0.1f, canopySize));
            batch.Add(canopyMesh, canopyTrs, clothMat.color, SurfaceCodes.Flat);

            // Костёр (чаша + оранжевые язычки)
            const float fireBowlRadius = 0.5f;
            const float fireBowlHeight = 0.3f;
            var bowlMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            Matrix4x4 bowlTrs = ProceduralMesh.TRS(center + Vector3.up * (fireBowlHeight * 0.5f), Quaternion.identity, new Vector3(fireBowlRadius, fireBowlHeight, fireBowlRadius));
            batch.Add(bowlMesh, bowlTrs, woodMat.color, SurfaceCodes.Flat);

            // Огненные язычки (несколько конусов)
            var flameMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            for (int i = 0; i < 5; i++)
            {
                float angle = i / 5f * Mathf.PI * 2f;
                float radius = 0.2f;
                Vector3 flamePos = center + new Vector3(Mathf.Cos(angle) * radius, fireBowlHeight + 0.3f, Mathf.Sin(angle) * radius);
                Matrix4x4 flameTrs = ProceduralMesh.TRS(flamePos, Quaternion.identity, new Vector3(0.15f, 0.6f, 0.15f));
                batch.Add(flameMesh, flameTrs, fireMat.color, SurfaceCodes.Flat);
            }

            // Вьючные животные (2-3 «верблюда» из призм)
            const int animalCount = 3;
            for (int i = 0; i < animalCount; i++)
            {
                float x = center.x + Random.Range(-8f, 8f);
                float z = center.z + Random.Range(-6f, 6f);
                Vector3 animalPos = new Vector3(x, _world.GetHeight(x, z), z);
                BuildCamelProp(batch, animalPos, woodMat);
            }

            // Тюки (коробки рядом с навесом)
            var crateMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            for (int i = 0; i < 4; i++)
            {
                float x = center.x + Random.Range(-2f, 2f);
                float z = center.z + canopySize * 0.5f + 1f + i * 0.8f;
                Vector3 cratePos = new Vector3(x, _world.GetHeight(x, z) + 0.3f, z);
                Matrix4x4 crateTrs = ProceduralMesh.TRS(cratePos, Quaternion.identity, new Vector3(0.6f, 0.6f, 0.6f));
                batch.Add(crateMesh, crateTrs, woodMat.color, SurfaceCodes.Wood);
            }

            // Поилка (небольшой цилиндр)
            var troughMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            Vector3 troughPos = center + new Vector3(3f, 0.15f, -2f);
            Matrix4x4 troughTrs = ProceduralMesh.TRS(troughPos, Quaternion.identity, new Vector3(0.4f, 0.3f, 0.4f));
            batch.Add(troughMesh, troughTrs, woodMat.color, SurfaceCodes.Wood);

            // Собрать меш
            Mesh stopMesh = batch.Build("CaravanStop");
            var stopGo = new GameObject("CaravanStop");
            // Меш уже собран в мировых координатах (Batch.Add) — объект остаётся в нуле.
            // stopGo.transform.position = center;
            stopGo.transform.SetParent(root, false);
            stopGo.AddComponent<MeshFilter>().mesh = stopMesh;
            stopGo.AddComponent<MeshRenderer>().sharedMaterial = woodMat;

            // Компонент отдыха у костра
            stopGo.AddComponent<RestAtFire>();

            Debug.Log($"[Poi] караванная стоянка: навес={canopySize:0}×{canopySize:0} м, животных={animalCount}, тюков=4");
        }

        private static void BuildCamelProp(ProceduralMesh.Batch batch, Vector3 pos, Material mat)
        {
            // Процедурный «верблюд» из призм: тело, горб, ноги, голова
            var bodyMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            var humpMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            var legMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            var headMesh = ProceduralMesh.Prim(PrimitiveType.Cube);

            // Тело
            Matrix4x4 bodyTrs = ProceduralMesh.TRS(pos + Vector3.up * 1f, Quaternion.identity, new Vector3(1.5f, 0.8f, 0.6f));
            batch.Add(bodyMesh, bodyTrs, mat.color, SurfaceCodes.Flat);

            // Горб
            Matrix4x4 humpTrs = ProceduralMesh.TRS(pos + Vector3.up * 1.6f, Quaternion.identity, new Vector3(0.5f, 0.4f, 0.5f));
            batch.Add(humpMesh, humpTrs, mat.color, SurfaceCodes.Flat);

            // Ноги (4 штуки)
            for (int i = 0; i < 4; i++)
            {
                float xOffset = i < 2 ? -0.5f : 0.5f;
                float zOffset = i % 2 == 0 ? -0.2f : 0.2f;
                Vector3 legPos = pos + new Vector3(xOffset, 0.4f, zOffset);
                Matrix4x4 legTrs = ProceduralMesh.TRS(legPos, Quaternion.identity, new Vector3(0.1f, 0.8f, 0.1f));
                batch.Add(legMesh, legTrs, mat.color, SurfaceCodes.Flat);
            }

            // Голова
            Matrix4x4 headTrs = ProceduralMesh.TRS(pos + new Vector3(0.9f, 1.4f, 0f), Quaternion.identity, new Vector3(0.3f, 0.3f, 0.3f));
            batch.Add(headMesh, headTrs, mat.color, SurfaceCodes.Flat);
        }

        /// <summary>B-47: стационарный торговец у навеса/костра (Food/General, Neutral, без охраны).</summary>
        private static void SpawnTrader(Vector3 center, Transform root)
        {
            var traderGo = new GameObject("CaravanStopTrader");
            traderGo.transform.SetParent(root, false);
            traderGo.transform.position = center + Vector3.up * 0.1f; // чуть выше земли, у костра

            var trader = traderGo.AddComponent<Trader>();
            trader.Init(Trader.TraderType.Food, Faction.Neutral);
            // Ассортимент Food: бинт, сушёное мясо, хлеб, целебное зелье (цены ×репутация, ×5/×10 и «Продать всё» как обычно)

            Debug.Log("[Poi] торговец на караванной стоянке заспавнен");
        }

        /// <summary>
        /// B-79: ночлег у костра караванной стоянки — F в 3 м от костра: отдых до утра
        /// (SkipToMorning, полное лечение, раны сняты, сытость −20). Отказ при враждебном враге
        /// в 20 м и у трупа (F у трупа принадлежит обыску — конвенция B-17).
        /// Возвращает true, если отдых состоялся.
        /// </summary>
        public static bool TryRestAtFire(Vector3 heroPos)
        {
            // Есть костёр стоянки в 3 м от героя (горизонтально, как B-77 — уклон не мешает)?
            bool hasFire = false;
            foreach (var f in FindObjectsOfType<RestAtFire>())
            {
                if (f == null) continue;
                Vector3 flat = f.transform.position - heroPos; flat.y = 0f;
                if (flat.magnitude <= 3f) { hasFire = true; break; }
            }
            if (!hasFire) return false; // героя рядом нет — F принадлежит другому обработчику

            // F у трупа принадлежит обыску (B-17: конвенция, как у каравана B-64)
            if (CorpseLoot.LootableWithin(heroPos, CorpseLoot.LootRadius)) return false;

            // Отказ: враждебный враг в 20 м (бандит/волк/робот)
            if (Caravan.HostileEnemyNear(heroPos, 20f))
            {
                ControlsHint.Notice("Рядом враги — не до сна");
                return false;
            }

            // Отдых до утра (как привал каравана B-64)
            var dnc = FindObjectOfType<DayNightCycle>();
            float timeBefore = dnc != null ? dnc.TimeOfDay : 0f;
            var player = GameObject.Find("Player");
            var combat = player != null ? player.GetComponent<SwordCombat>() : null;
            float hpBefore = combat != null ? combat.Health : 0f;
            float hungerBefore = Hunger.Value;

            DayNightCycle.SkipToMorning();
            if (combat != null) combat.RefillHealth();
            Wounds.CureAll();
            Hunger.Restore(Hunger.Value - 20f);

            ControlsHint.Notice("Вы отдохнули у костра стоянки: утро, лечение, сытость −20");
            float hpAfter = combat != null ? combat.Health : 0f;
            Debug.Log($"[StopRest] отдых у костра стоянки: время {timeBefore:0.0}->7.0, hp {hpBefore:0}->{hpAfter:0}, сытость {hungerBefore:0}->{Hunger.Value:0}");
            return true;
        }
    }

    /// <summary>Отдых у костра: стоя в 2.5 м от костра 5 секунд — HP восстанавливается в 2 раза быстрее.</summary>
    public class RestAtFire : MonoBehaviour
    {
        private float _restTimer;
        private float _notifyTimer;
        private Transform _player;
        private SwordCombat _combat;

        private void Update()
        {
            _notifyTimer -= Time.deltaTime;

            if (_player == null)
            {
                var p = GameObject.Find("Player");
                if (p != null)
                {
                    _player = p.transform;
                    _combat = p.GetComponent<SwordCombat>();
                }
                else return;
            }

            float dist = Vector3.Distance(transform.position, _player.position);

            // B-79: F в 3 м от костра — ночлег до утра (приоритет трупа B-17 и отказ при
            // врагах внутри TryRestAtFire); горизонтальная дистанция (уклон не мешает);
            // авто-лечение 2 HP/с ниже не тронуто
            Vector3 toFire = transform.position - _player.position; toFire.y = 0f;
            if (toFire.magnitude <= 3f && Input.GetKeyDown(KeyCode.F))
            {
                CaravanStop.TryRestAtFire(_player.position);
            }

            if (dist < 2.5f)
            {
                _restTimer += Time.deltaTime;
                if (_restTimer >= 5f)
                {
                    // Восстановить 2 HP/с (в 2 раза быстрее обычного)
                    if (_combat != null)
                    {
                        _combat.Heal(2f * Time.deltaTime);
                    }
                    _restTimer = 0f; // сброс, чтобы не спамить уведомлением

                    if (_notifyTimer <= 0f)
                    {
                        ControlsHint.Notice("Отдых у костра");
                        _notifyTimer = 10f; // уведомление не чаще раза в 10 секунд
                    }
                }
            }
            else
            {
                _restTimer = 0f;
            }
        }
    }
}