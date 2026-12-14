using UnityEngine;

namespace Poi
{
    /// <summary>
    /// C-2: Форт-руина — прямоугольная крепость с зубцами, башнями, воротами, роботами и лутом.
    /// </summary>
    public class RuinFort : MonoBehaviour
    {
        private static bool _initialized;
        private static WorldGenerator _world;
        private static int _seed;

        /// <summary>
        /// Инициализировать форт-руину: проверить ячейки и построить, если можно.
        /// </summary>
        public static void Initialize(WorldGenerator world, int seed)
        {
            if (_initialized) return;
            _initialized = true;
            _world = world;
            _seed = seed;

            // Форт-руина строится по сетке 260 м
            for (int cx = -2; cx <= 2; cx++)
            {
                for (int cz = -2; cz <= 2; cz++)
                {
                    long cellKey = PoiManager.CellKey(cx, cz);
                    if (PoiManager.IsCellBuilt(cellKey)) continue;

                    Vector3 center = new Vector3(cx * 260f, 0f, cz * 260f);
                    TryBuildFort(center);
                }
            }
        }

        private static void TryBuildFort(Vector3 center)
        {
            if (_world == null) return;

            // Ограничение Agent A: один форт рядом — иначе старт карты переполняется NPC.
            if (PoiManager.Count(PoiKind.RuinFort) >= 1) return;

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
            int cx = Mathf.RoundToInt(center.x / 260f);
            int cz = Mathf.RoundToInt(center.z / 260f);
            long cellKey = PoiManager.CellKey(cx, cz);
            if (PoiManager.IsCellBuilt(cellKey)) return;
            PoiManager.MarkCellBuilt(cellKey);

            // Построить геометрию форта
            BuildFortGeometry(center);

            // Спавн роботов
            SpawnRobots(center);

            // Спавн ящиков с лутом
            SpawnLootCrates(center);

            // Зарегистрировать POI
            PoiInfo info = new PoiInfo
            {
                Pos = center,
                Name = "Форт-руина",
                Kind = PoiKind.RuinFort
            };
            PoiManager.Register(info);

            Debug.Log($"[Poi] форт построен ({center.x:0},{center.z:0})");
        }

        private static void BuildFortGeometry(Vector3 center)
        {
            float groundY = _world.GetHeight(center.x, center.z);
            center = new Vector3(center.x, groundY, center.z);

            var batch = new ProceduralMesh.Batch();
            var stoneMat = GameShaders.CreateMaterial(new Color(0.48f, 0.46f, 0.44f));
            var floorMat = GameShaders.CreateMaterial(new Color(0.55f, 0.52f, 0.48f));

            // Прямоугольный форт 18×14 м
            const float width = 18f;
            const float depth = 14f;
            const float wallHeight = 3f;
            const float wallThickness = 0.6f;

            var wallMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            var floorMesh = ProceduralMesh.Prim(PrimitiveType.Cube);

            // Стены по периметру с зубцами
            // Южная стена (с воротами)
            for (int i = 0; i < 6; i++)
            {
                if (i == 2 || i == 3) continue; // проём для ворот
                float x = -width * 0.5f + i * (width / 6f) + width / 12f;
                Vector3 pos = center + new Vector3(x, wallHeight * 0.5f, -depth * 0.5f);
                Matrix4x4 trs = ProceduralMesh.TRS(pos, Quaternion.identity, new Vector3(width / 6f - 0.1f, wallHeight, wallThickness));
                batch.Add(wallMesh, trs, stoneMat.color, SurfaceCodes.Stone);

                // Зубцы
                if (i % 2 == 0)
                {
                    Vector3 battlementPos = pos + Vector3.up * (wallHeight * 0.5f + 0.3f);
                    Matrix4x4 battlementTrs = ProceduralMesh.TRS(battlementPos, Quaternion.identity, new Vector3(width / 8f, 0.6f, wallThickness));
                    batch.Add(wallMesh, battlementTrs, stoneMat.color, SurfaceCodes.Stone);
                }
            }

            // Северная стена
            for (int i = 0; i < 6; i++)
            {
                float x = -width * 0.5f + i * (width / 6f) + width / 12f;
                Vector3 pos = center + new Vector3(x, wallHeight * 0.5f, depth * 0.5f);
                Matrix4x4 trs = ProceduralMesh.TRS(pos, Quaternion.identity, new Vector3(width / 6f - 0.1f, wallHeight, wallThickness));
                batch.Add(wallMesh, trs, stoneMat.color, SurfaceCodes.Stone);

                if (i % 2 == 0)
                {
                    Vector3 battlementPos = pos + Vector3.up * (wallHeight * 0.5f + 0.3f);
                    Matrix4x4 battlementTrs = ProceduralMesh.TRS(battlementPos, Quaternion.identity, new Vector3(width / 8f, 0.6f, wallThickness));
                    batch.Add(wallMesh, battlementTrs, stoneMat.color, SurfaceCodes.Stone);
                }
            }

            // Восточная и западная стены
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -width * 0.5f : width * 0.5f;
                for (int i = 0; i < 4; i++)
                {
                    float z = -depth * 0.5f + i * (depth / 4f) + depth / 8f;
                    Vector3 pos = center + new Vector3(x, wallHeight * 0.5f, z);
                    Matrix4x4 trs = ProceduralMesh.TRS(pos, Quaternion.Euler(0f, 90f, 0f), new Vector3(depth / 4f - 0.1f, wallHeight, wallThickness));
                    batch.Add(wallMesh, trs, stoneMat.color, SurfaceCodes.Stone);

                    if (i % 2 == 0)
                    {
                        Vector3 battlementPos = pos + Vector3.up * (wallHeight * 0.5f + 0.3f);
                        Matrix4x4 battlementTrs = ProceduralMesh.TRS(battlementPos, Quaternion.Euler(0f, 90f, 0f), new Vector3(depth / 6f, 0.6f, wallThickness));
                        batch.Add(wallMesh, battlementTrs, stoneMat.color, SurfaceCodes.Stone);
                    }
                }
            }

            // Угловые башни (6-7 м)
            const float towerHeight = 6.5f;
            const float towerRadius = 1.5f;
            var towerMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            Vector3[] towerPositions = new Vector3[]
            {
                center + new Vector3(-width * 0.5f, towerHeight * 0.5f, -depth * 0.5f),
                center + new Vector3(width * 0.5f, towerHeight * 0.5f, -depth * 0.5f),
                center + new Vector3(-width * 0.5f, towerHeight * 0.5f, depth * 0.5f),
                center + new Vector3(width * 0.5f, towerHeight * 0.5f, depth * 0.5f)
            };
            foreach (var towerPos in towerPositions)
            {
                Matrix4x4 towerTrs = ProceduralMesh.TRS(towerPos, Quaternion.identity, new Vector3(towerRadius, towerHeight, towerRadius));
                batch.Add(towerMesh, towerTrs, stoneMat.color, SurfaceCodes.Stone);
            }

            // Пол двора
            Matrix4x4 floorTrs = ProceduralMesh.TRS(center + Vector3.up * 0.05f, Quaternion.identity, new Vector3(width * 0.8f, 0.1f, depth * 0.8f));
            batch.Add(floorMesh, floorTrs, floorMat.color, SurfaceCodes.Flat);

            // Обрушенная крыша во дворе (наклонные плиты) и ящики
            var roofMat = GameShaders.CreateMaterial(new Color(0.55f, 0.42f, 0.28f));
            var roofMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            for (int i = 0; i < 4; i++)
            {
                float rx = center.x + Random.Range(-5f, 5f);
                float rz = center.z + Random.Range(-4f, 4f);
                Vector3 roofPos = new Vector3(rx, _world.GetHeight(rx, rz) + 0.3f, rz);
                Quaternion roofRot = Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f));
                Matrix4x4 roofTrs = ProceduralMesh.TRS(roofPos, roofRot, new Vector3(2f, 0.15f, 1.5f));
                batch.Add(roofMesh, roofTrs, roofMat.color, SurfaceCodes.Roof);
            }

            // Ящики во дворе
            var crateMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            for (int i = 0; i < 3; i++)
            {
                float cx2 = center.x + Random.Range(-6f, 6f);
                float cz2 = center.z + Random.Range(-5f, 5f);
                Vector3 cratePos = new Vector3(cx2, _world.GetHeight(cx2, cz2) + 0.35f, cz2);
                Matrix4x4 crateTrs = ProceduralMesh.TRS(cratePos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), new Vector3(0.7f, 0.7f, 0.7f));
                batch.Add(crateMesh, crateTrs, new Color(0.42f, 0.30f, 0.18f), SurfaceCodes.Wood);
            }

            // Столб с флагом фракции (серо-синий — роботы) во дворе
            var flagMat = GameShaders.CreateMaterial(new Color(0.35f, 0.40f, 0.50f));
            var poleMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            Matrix4x4 poleTrs = ProceduralMesh.TRS(center + Vector3.up * 2.5f, Quaternion.identity, new Vector3(0.08f, 5f, 0.08f));
            batch.Add(poleMesh, poleTrs, new Color(0.3f, 0.22f, 0.15f), SurfaceCodes.Wood);
            Matrix4x4 flagTrs = ProceduralMesh.TRS(center + new Vector3(0.6f, 4.5f, 0f), Quaternion.identity, new Vector3(1.2f, 0.8f, 0.05f));
            batch.Add(poleMesh, flagTrs, flagMat.color, SurfaceCodes.Flat);

            // Собрать меш
            Mesh fortMesh = batch.Build("RuinFort");
            var fortGo = new GameObject("RuinFort");
            // Меш уже собран в мировых координатах (Batch.Add) — объект остаётся в нуле.
            // fortGo.transform.position = center;
            fortGo.AddComponent<MeshFilter>().mesh = fortMesh;
            fortGo.AddComponent<MeshRenderer>().sharedMaterial = stoneMat;

            Debug.Log($"[Poi] форт: {width:0}×{depth:0} м, башен=4, высота стен={wallHeight:0.0} м");
        }

        private static void SpawnRobots(Vector3 center)
        {
            // 1-2 робота: стражник уровня 5-10
            int count = Random.Range(1, 3);
            for (int i = 0; i < count; i++)
            {
                float x = center.x + Random.Range(-4f, 4f);
                float z = center.z + Random.Range(-3f, 3f);
                Vector3 pos = new Vector3(x, _world.GetHeight(x, z), z);

                var go = new GameObject("FortRobot");
                go.transform.position = pos;
                Robot.ForceNextLevel(Random.Range(5, 11));
                Robot.ForceNextKind(Robot.RobotKind.Soldier);
                var robot = go.AddComponent<Robot>();
                robot.SetHome(center, 10f);
            }

            Debug.Log($"[Poi] форт: роботов заспавнено={count}");
        }

        private static void SpawnLootCrates(Vector3 center)
        {
            // 2 ящика с лутом: золото + железо/бинт
            for (int i = 0; i < 2; i++)
            {
                float x = center.x + Random.Range(-5f, 5f);
                float z = center.z + Random.Range(-4f, 4f);
                Vector3 pos = new Vector3(x, _world.GetHeight(x, z), z);

                var crateGo = new GameObject("FortLootCrate");
                crateGo.transform.position = pos;
                crateGo.AddComponent<FortLootCrate>();
            }
        }
    }

    /// <summary>
    /// Ящик с лутом в форте-руине: выдаёт золото и железо/бинт один раз.
    /// </summary>
    public class FortLootCrate : MonoBehaviour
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

            // Золото: 40-80
            int gold = Random.Range(40, 81);
            Inventory.Add("золото", gold);

            // Железо или бинт
            if (Random.value < 0.5f)
                Inventory.Add("железо", 1);
            else
                Inventory.Add(Healing.BandageItem, 1, false);

            ControlsHint.Notice($"Ящик форта: +{gold} золота");
            GameAudio.PlayAt(transform.position, GameAudio.Hit, 0.5f, 1.0f);

            // Уведомление о зачистке форта (первый ящик = форт зачищён)
            Debug.Log("[Poi] форт зачищен");

            Destroy(gameObject);
        }
    }
}