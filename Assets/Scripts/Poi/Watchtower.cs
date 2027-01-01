using UnityEngine;

namespace Poi
{
    /// <summary>
    /// B-26: Дозорная башня — боевой POI: каменное основание + вышка 5–6 м с площадкой,
    /// 2 лучника на вышке, сундук с лутом у подножия.
    /// </summary>
    public class Watchtower : MonoBehaviour
    {
        private static bool _initialized;
        private static WorldGenerator _world;
        private static int _seed;

        /// <summary>Инициализировать башню: сохранить world/seed (C-7: постройка происходит через стриминг).</summary>
        public static void Initialize(WorldGenerator world, int seed)
        {
            if (_initialized) return;
            _initialized = true;
            _world = world;
            _seed = seed;
            // Стартовая постройка отключена — стриминг в PoiManager.Update
        }

        /// <summary>
        /// C-7: Построить башню в данной позиции (вызывается из PoiManager при стриминге).
        /// B-22: всё содержимое — под корневым объектом ячейки (root).
        /// </summary>
        public static void BuildAt(Vector3 center, long cellKey, Transform root)
        {
            if (_world == null) return;

            // M27: башня садится на землю (раньше center.y был 0 — вышка висела в воздухе)
            center.y = _world.MinHeightAround(center.x, center.z, 6f);

            // Построить геометрию башни
            BuildTowerGeometry(center, root);

            // Спавн лучников на вышке
            SpawnArchers(center, root);

            // Спавн сундука с лутом у подножия
            SpawnLootChest(center, root);

            // B-26: детект зачистки башни
            var clearedDetector = root.gameObject.AddComponent<WatchtowerClearedDetector>();
            clearedDetector.Center = center;
            clearedDetector.CellKey = cellKey;

            // Зарегистрировать POI
            PoiInfo info = new PoiInfo
            {
                Pos = center,
                Name = "Дозорная башня",
                Kind = PoiKind.Watchtower,
                CellKey = cellKey,
                Root = root.gameObject
            };
            PoiManager.Register(info);

            Debug.Log($"[Poi] башня построена ({center.x:0},{center.z:0})");
        }

        private static void BuildTowerGeometry(Vector3 center, Transform root)
        {
            var batch = new ProceduralMesh.Batch();

            // Основание: каменный куб 4×4 м, высота 1 м
            const float baseSize = 4f;
            const float baseHeight = 1f;
            var baseMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            Matrix4x4 baseTrs = ProceduralMesh.TRS(center + Vector3.up * (baseHeight * 0.5f), Quaternion.identity, new Vector3(baseSize, baseHeight, baseSize));
            var stoneMat = GameShaders.CreateMaterial(new Color(0.6f, 0.6f, 0.6f));
            batch.Add(baseMesh, baseTrs, stoneMat.color, SurfaceCodes.Flat);

            // Вышка: цилиндр 2×2 м, высота 5 м
            const float towerRadius = 1f;
            const float towerHeight = 5f;
            var towerMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            Matrix4x4 towerTrs = ProceduralMesh.TRS(center + Vector3.up * (baseHeight + towerHeight * 0.5f), Quaternion.identity, new Vector3(towerRadius, towerHeight, towerRadius));
            batch.Add(towerMesh, towerTrs, stoneMat.color, SurfaceCodes.Flat);

            // Площадка наверху: куб 3×3 м, высота 0.3 м
            const float platformSize = 3f;
            const float platformHeight = 0.3f;
            var platformMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            Matrix4x4 platformTrs = ProceduralMesh.TRS(center + Vector3.up * (baseHeight + towerHeight + platformHeight * 0.5f), Quaternion.identity, new Vector3(platformSize, platformHeight, platformSize));
            var woodMat = GameShaders.CreateMaterial(new Color(0.5f, 0.35f, 0.2f));
            batch.Add(platformMesh, platformTrs, woodMat.color, SurfaceCodes.Flat);

            // Собрать меш
            Mesh towerMeshFinal = batch.Build("Watchtower");
            var towerGo = new GameObject("Watchtower");
            // Меш уже собран в мировых координатах (Batch.Add) — объект остаётся в нуле.
            towerGo.transform.SetParent(root, false);
            towerGo.AddComponent<MeshFilter>().mesh = towerMeshFinal;
            towerGo.AddComponent<MeshRenderer>().sharedMaterial = stoneMat;
        }

        private static void SpawnArchers(Vector3 center, Transform root)
        {
            // 2 лучника на площадке вышки (высота baseHeight + towerHeight = 1 + 5 = 6 м)
            const int count = 1;   // M43: один лучник на башню (было 2) — NPC в мире реже
            float platformY = center.y + 6f;
            for (int i = 0; i < count; i++)
            {
                float angle = i / (float)count * Mathf.PI * 2f;
                float radius = 1f;
                Vector3 pos = new Vector3(center.x + Mathf.Cos(angle) * radius, platformY, center.z + Mathf.Sin(angle) * radius);

                var go = new GameObject("TowerArcher");
                go.transform.SetParent(root, false);
                go.transform.position = pos;
                Bandit.ForceNextLevel(Random.Range(4, 8));
                Bandit.ForceNextFaction(Factions.Random());
                Bandit.ForceNextArcher(); // B-26: новый статический метод
                var bandit = go.AddComponent<Bandit>();
                bandit.SetHostile(true);
                bandit.SetHome(center, 8f);
            }

            Debug.Log($"[Poi] башня: лучников заспавнено={count}");
        }

        private static void SpawnLootChest(Vector3 center, Transform root)
        {
            // Сундук у подножия башни: золото 40–90 + бинт/железо
            var chestGo = new GameObject("TowerChest");
            chestGo.transform.SetParent(root, false);
            Vector3 chestPos = center + new Vector3(2.5f, 0f, 0f);
            chestPos.y = _world.GetHeight(chestPos.x, chestPos.z);
            chestGo.transform.position = chestPos;

            var chest = chestGo.AddComponent<TowerLootChest>();
        }
    }

    /// <summary>
    /// B-26: сундук с лутом у подножия башни: золото 40–90 + бинт/железо.
    /// </summary>
    public class TowerLootChest : MonoBehaviour
    {
        private bool _opened;
        private Transform _player;

        private void Start()
        {
            var player = GameObject.Find("Player");
            if (player != null) _player = player.transform;
        }

        private void Update()
        {
            if (_opened || _player == null) return;
            if (Vector3.Distance(transform.position, _player.position) <= 2f && Input.GetKeyDown(KeyCode.F))
                Open();
        }

        private void Open()
        {
            _opened = true;

            // Золото: 40–90
            int gold = Random.Range(40, 91);
            Inventory.Add("золото", gold);

            // Бинт или железо
            if (Random.value < 0.5f)
                Inventory.Add("бинт", Random.Range(1, 4));
            else
                Inventory.Add("железо", Random.Range(1, 3));

            ControlsHint.Notice($"Сундук башни: +{gold} золота");
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// B-26: Детектор зачистки башни — уведомление и лог после уничтожения всех лучников.
    /// </summary>
    public class WatchtowerClearedDetector : MonoBehaviour
    {
        public Vector3 Center;
        public long CellKey;
        private int _archersAlive = 2;
        private bool _cleared = false;

        private void Start()
        {
            // Подписаться на смерть лучников через KillRegistry или Poll
            StartCoroutine(CheckCleared());
        }

        private System.Collections.IEnumerator CheckCleared()
        {
            while (!_cleared)
            {
                yield return new WaitForSeconds(1f);

                int alive = CountAliveArchers();
                if (alive == 0 && _archersAlive > 0)
                {
                    _archersAlive = 0;
                    _cleared = true;
                    GameProgress.WatchtowerCleared++; // B-29: счётчик для квестов poi
                    ControlsHint.Notice("Дозорная башня зачищена");
                    Debug.Log($"[Poi] башня зачищена ({Center.x:0},{Center.z:0})");
                    break;
                }
                _archersAlive = alive;
            }
        }

        private int CountAliveArchers()
        {
            int count = 0;
            foreach (var b in Bandit.All)
            {
                if (b != null && !b.IsDead && Vector3.Distance(b.transform.position, Center) <= 10f)
                    count++;
            }
            return count;
        }
    }
}
