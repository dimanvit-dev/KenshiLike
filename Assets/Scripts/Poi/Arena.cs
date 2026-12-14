using UnityEngine;

namespace Poi
{
    /// <summary>
    /// C-1: Арена пустоши — круглая арена с трибунами, воротами, гладиаторами и сундуком.
    /// </summary>
    public class Arena : MonoBehaviour
    {
        private static bool _initialized;
        private static WorldGenerator _world;
        private static int _seed;
        private static System.Collections.Generic.HashSet<long> _builtCells = new System.Collections.Generic.HashSet<long>();

        /// <summary>
        /// Инициализировать арену: проверить ячейки вокруг игрока и построить, если можно.
        /// </summary>
        public static void Initialize(WorldGenerator world, int seed)
        {
            if (_initialized) return;
            _initialized = true;
            _world = world;
            _seed = seed;

            // Построить арену рядом с точкой появления игрока
            for (int cx = -2; cx <= 2; cx++)
            {
                for (int cz = -2; cz <= 2; cz++)
                {
                    long cellKey = PoiManager.CellKey(cx, cz);
                    if (PoiManager.IsCellBuilt(cellKey)) continue;

                    Vector3 center = new Vector3(cx * 220f, 0f, cz * 220f);
                    TryBuildArena(center);
                }
            }
        }

        private static void TryBuildArena(Vector3 center)
        {
            if (_world == null) return;

            // Ограничение Agent A: одна арена рядом — иначе старт карты переполняется NPC.
            // Стриминг по мере движения — задача C-7.
            if (PoiManager.Count(PoiKind.Arena) >= 1) return;

            // Проверка условий: суша, уклон, дистанция от городов/лагерей
            if (_world.WaterDepthAt(center.x, center.z) >= 0.2f) return;
            if (_world.GetSlope(center.x, center.z, 2f) > 0.5f) return;

            foreach (var city in Cities.All)
            {
                float dist = Vector3.Distance(new Vector3(center.x, 0f, center.z), city.Center);
                if (dist < 140f) return;
            }

            foreach (var camp in BanditCamp.Camps)
            {
                float dist = Vector3.Distance(new Vector3(center.x, 0f, center.z), camp.center);
                if (dist < 140f) return;
            }

            // Отметить ячейку как занятую
            int cx = Mathf.RoundToInt(center.x / 220f);
            int cz = Mathf.RoundToInt(center.z / 220f);
            long cellKey = PoiManager.CellKey(cx, cz);
            if (PoiManager.IsCellBuilt(cellKey)) return;
            PoiManager.MarkCellBuilt(cellKey);

            // Построить геометрию арены
            BuildArenaGeometry(center);

            // Спавн гладиаторов
            SpawnGladiators(center);

            // Спавн сундука
            SpawnChest(center);

            // Зарегистрировать POI
            PoiInfo info = new PoiInfo
            {
                Pos = center,
                Name = "Арена пустоши",
                Kind = PoiKind.Arena
            };
            PoiManager.Register(info);

            Debug.Log($"[Poi] арена построена ({center.x:0},{center.z:0})");
        }

        private static void BuildArenaGeometry(Vector3 center)
        {
            float groundY = _world.GetHeight(center.x, center.z);
            center = new Vector3(center.x, groundY, center.z);

            var batch = new ProceduralMesh.Batch();
            var stoneMat = GameShaders.CreateMaterial(new Color(0.55f, 0.52f, 0.48f));
            var floorMat = GameShaders.CreateMaterial(new Color(0.62f, 0.58f, 0.50f));

            // Кольцо стены: 10 сегментов
            const int segments = 10;
            const float wallHeight = 2.75f;
            const float radius = 12f;
            const float wallThickness = 0.8f;

            var wallMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            for (int i = 0; i < segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                float nextAngle = (i + 1) / (float)segments * Mathf.PI * 2f;

                // Пропуск для ворот (два проёма: север и юг)
                if (i == 0 || i == segments / 2) continue;

                Vector3 pos = center + new Vector3(Mathf.Cos(angle) * radius, wallHeight * 0.5f, Mathf.Sin(angle) * radius);
                Quaternion rot = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, 0f);
                Matrix4x4 trs = ProceduralMesh.TRS(pos, rot, new Vector3(radius * 0.7f, wallHeight, wallThickness));
                batch.Add(wallMesh, trs, stoneMat.color, SurfaceCodes.Stone);
            }

            // Трибуны: два ряда ступеней
            const float tierHeight = 0.6f;
            const float tierDepth = 1.2f;
            for (int tier = 0; tier < 2; tier++)
            {
                float tierRadius = radius + tierDepth * (tier + 1);
                for (int i = 0; i < segments; i++)
                {
                    if (i == 0 || i == segments / 2) continue;
                    float angle = i / (float)segments * Mathf.PI * 2f;
                    Vector3 pos = center + new Vector3(Mathf.Cos(angle) * tierRadius, tier * tierHeight + tierHeight * 0.5f, Mathf.Sin(angle) * tierRadius);
                    Quaternion rot = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, 0f);
                    Matrix4x4 trs = ProceduralMesh.TRS(pos, rot, new Vector3(tierRadius * 0.7f, tierHeight, tierDepth));
                    batch.Add(wallMesh, trs, stoneMat.color, SurfaceCodes.Stone);
                }
            }

            // Площадка в центре
            var floorMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            Matrix4x4 floorTrs = ProceduralMesh.TRS(center + Vector3.up * 0.05f, Quaternion.identity, new Vector3(radius * 0.8f, 0.1f, radius * 0.8f));
            batch.Add(floorMesh, floorTrs, floorMat.color, SurfaceCodes.Flat);

            // Пара чаш с огнём у входа (яркий оранжевый, без эмиссии)
            var fireMat = GameShaders.CreateMaterial(new Color(0.95f, 0.45f, 0.12f));
            var fireBatch = new ProceduralMesh.Batch();
            var bowlTpl = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            var flameTpl = ProceduralMesh.Prim(PrimitiveType.Cube);
            Vector3[] firePositions = new Vector3[]
            {
                center + new Vector3(-2f, 0f, -radius + 2f),
                center + new Vector3(2f, 0f, -radius + 2f)
            };
            foreach (var firePos in firePositions)
            {
                // Чаша
                Matrix4x4 bowlTrs = ProceduralMesh.TRS(firePos + Vector3.up * 0.5f, Quaternion.identity, new Vector3(0.35f, 0.5f, 0.35f));
                fireBatch.Add(bowlTpl, bowlTrs, new Color(0.3f, 0.22f, 0.15f), SurfaceCodes.Flat);
                // Огненный язычок
                Matrix4x4 flameTrs = ProceduralMesh.TRS(firePos + Vector3.up * 1.1f, Quaternion.identity, new Vector3(0.22f, 0.7f, 0.22f));
                fireBatch.Add(flameTpl, flameTrs, fireMat.color, SurfaceCodes.Flat);
            }
            Mesh fireMesh = fireBatch.Build("ArenaFires");
            var fireGo = new GameObject("ArenaFires");
            fireGo.AddComponent<MeshFilter>().mesh = fireMesh;
            fireGo.AddComponent<MeshRenderer>().sharedMaterial = fireMat;

            // Собрать меш
            Mesh arenaMesh = batch.Build("Arena");
            var arenaGo = new GameObject("Arena");
            // Меш уже собран в мировых координатах (Batch.Add) — объект остаётся в нуле.
            // arenaGo.transform.position = center;
            arenaGo.AddComponent<MeshFilter>().mesh = arenaMesh;
            arenaGo.AddComponent<MeshRenderer>().sharedMaterial = stoneMat;

            Debug.Log($"[Poi] арена: сегментов={segments}, высота стен={wallHeight:0.0} м");
        }

        private static void SpawnGladiators(Vector3 center)
        {
            // 3 бандита-гладиатора уровня 4-8
            const int count = 3;
            for (int i = 0; i < count; i++)
            {
                float angle = i / (float)count * Mathf.PI * 2f;
                float radius = 4f;
                Vector3 pos = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                pos.y = _world.GetHeight(pos.x, pos.z);

                var go = new GameObject("Gladiator");
                go.transform.position = pos;
                Bandit.ForceNextLevel(Random.Range(4, 9));
                Bandit.ForceNextFaction(Faction.Dustmen);
                var bandit = go.AddComponent<Bandit>();
                bandit.SetHostile(true);
                bandit.SetHome(center, 6f);
            }

            Debug.Log($"[Poi] арена: гладиаторов заспавнено={count}");
        }

        private static void SpawnChest(Vector3 center)
        {
            // Сундук у входа: 60-120 золота + 40% шанс оружие
            var chestGo = new GameObject("ArenaChest");
            Vector3 chestPos = center + new Vector3(0f, 0f, -14f);
            chestPos.y = _world.GetHeight(chestPos.x, chestPos.z);
            chestGo.transform.position = chestPos;

            var chest = chestGo.AddComponent<ArenaChest>();
        }
    }

    /// <summary>
    /// Сундук арены: выдаёт награду один раз при подходе.
    /// </summary>
    public class ArenaChest : MonoBehaviour
    {
        private bool _opened;
        private Transform _player;

        private void Update()
        {
            if (_opened) return;

            if (_player == null)
            {
                var p = GameObject.Find("Player");
                if (p != null) _player = p.transform;
                else return;
            }

            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist < 2f)
            {
                Open();
            }
        }

        private void Open()
        {
            _opened = true;

            // 60-120 золота
            int gold = Random.Range(60, 121);
            Inventory.Add("золото", gold);

            // 40% шанс оружие
            string weapon = null;
            if (Random.value < 0.4f)
            {
                weapon = Random.value < 0.5f ? "katana" : "spear";
                Equipment.UnlockWeapon(weapon);
            }

            string msg = $"Награда арены: +{gold} золота";
            if (weapon != null)
                msg += $", +{weapon}";
            ControlsHint.Notice(msg);

            GameAudio.PlayAt(transform.position, GameAudio.Hit, 0.6f, 1.2f);

            // Уведомление о зачистке арены (первый сундук = арена зачищена)
            Debug.Log("[Poi] арена зачищена");

            Destroy(gameObject);
        }
    }
}