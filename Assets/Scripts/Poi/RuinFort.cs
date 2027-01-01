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
        /// Инициализировать форт: сохранить world/seed (C-7: постройка происходит через стриминг).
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
        /// C-7: Построить форт в данной позиции (вызывается из PoiManager при стриминге).
        /// B-22: всё содержимое — под корневым объектом ячейки (root).
        /// </summary>
        public static void BuildAt(Vector3 center, long cellKey, Transform root)
        {
            if (_world == null) return;

            // Построить геометрию форта
            BuildFortGeometry(center, root);

            // Спавн роботов
            SpawnRobots(center, root);

            // Спавн ящиков с лутом (B-22: одноразовые по ячейке)
            SpawnLootCrates(center, cellKey, root);

            // Зарегистрировать POI
            PoiInfo info = new PoiInfo
            {
                Pos = center,
                Name = "Форт-руина",
                Kind = PoiKind.RuinFort,
                CellKey = cellKey,
                Root = root.gameObject
            };
            PoiManager.Register(info);

            Debug.Log($"[Poi] форт построен ({center.x:0},{center.z:0})");
        }

        private static void BuildFortGeometry(Vector3 center, Transform root)
        {
            float groundY = _world.MinHeightAround(center.x, center.z, 12f);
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
            fortGo.transform.SetParent(root, false);
            fortGo.AddComponent<MeshFilter>().mesh = fortMesh;
            fortGo.AddComponent<MeshRenderer>().sharedMaterial = stoneMat;

            Debug.Log($"[Poi] форт: {width:0}×{depth:0} м, башен=4, высота стен={wallHeight:0.0} м");
        }

        private static void SpawnRobots(Vector3 center, Transform root)
        {
            // 1-2 робота: стражник уровня 5-10
            int count = 1;   // M43: один робот на форт (было 1-2) — NPC в мире реже
            for (int i = 0; i < count; i++)
            {
                float x = center.x + Random.Range(-4f, 4f);
                float z = center.z + Random.Range(-3f, 3f);
                Vector3 pos = new Vector3(x, _world.GetHeight(x, z), z);

                var go = new GameObject("FortRobot");
                go.transform.SetParent(root, false);
                go.transform.position = pos;
                Robot.ForceNextLevel(Random.Range(5, 11));
                Robot.ForceNextKind(Robot.RobotKind.Soldier);
                var robot = go.AddComponent<Robot>();
                robot.SetHome(center, 10f);
            }

            Debug.Log($"[Poi] форт: роботов заспавнено={count}");
        }

        private static void SpawnLootCrates(Vector3 center, long cellKey, Transform root)
        {
            // B-22: ящики форта — одноразовые: после открытия ячейка помечена,
            // при перестройке ящики не появляются
            if (PoiManager.IsConsumed(cellKey)) return;

            // 2 ящика с лутом: золото + железо/бинт
            for (int i = 0; i < 2; i++)
            {
                float x = center.x + Random.Range(-5f, 5f);
                float z = center.z + Random.Range(-4f, 4f);
                Vector3 pos = new Vector3(x, _world.GetHeight(x, z), z);

                var crateGo = new GameObject("FortLootCrate");
                crateGo.transform.SetParent(root, false);
                crateGo.transform.position = pos;
                var crate = crateGo.AddComponent<FortLootCrate>();
                crate.CellKey = cellKey;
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
        public long CellKey;   // B-22: ячейка — одноразовая награда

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
            PoiManager.MarkConsumed(CellKey); // B-22: повторный проход через ячейку наград не даёт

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