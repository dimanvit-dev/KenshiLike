using UnityEngine;

namespace Poi
{
    /// <summary>
    /// B-26: Оазис — мирный POI: водоём, пальмы, камни. Бесплатное лечение и снятие ран по F/подходу,
    /// кулдаун 120 с на ячейку.
    /// </summary>
    public class Oasis : MonoBehaviour
    {
        private static bool _initialized;
        private static WorldGenerator _world;
        private static int _seed;

        /// <summary>Инициализировать оазис: сохранить world/seed (C-7: постройка происходит через стриминг).</summary>
        public static void Initialize(WorldGenerator world, int seed)
        {
            if (_initialized) return;
            _initialized = true;
            _world = world;
            _seed = seed;
            // Стартовая постройка отключена — стриминг в PoiManager.Update
        }

        /// <summary>
        /// C-7: Построить оазис в данной позиции (вызывается из PoiManager при стриминге).
        /// B-22: всё содержимое — под корневым объектом ячейки (root).
        /// </summary>
        public static void BuildAt(Vector3 center, long cellKey, Transform root)
        {
            if (_world == null) return;

            // M27: оазис садится на землю (раньше центр был y=0)
            center.y = _world.MinHeightAround(center.x, center.z, 4f);

            // Построить геометрию оазиса
            BuildOasisGeometry(center, root);

            // Зарегистрировать POI
            PoiInfo info = new PoiInfo
            {
                Pos = center,
                Name = "Оазис",
                Kind = PoiKind.Oasis,
                CellKey = cellKey,
                Root = root.gameObject
            };
            PoiManager.Register(info);

            Debug.Log($"[Poi] оазис построен ({center.x:0},{center.z:0})");
        }

        private static void BuildOasisGeometry(Vector3 center, Transform root)
        {
            var batch = new ProceduralMesh.Batch();

            // Водоём: чаша из цилиндра, синий полупрозрачный материал
            const float waterRadius = 3f;
            const float waterDepth = 0.3f;
            var waterMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            Matrix4x4 waterTrs = ProceduralMesh.TRS(center + Vector3.up * (waterDepth * 0.5f), Quaternion.identity, new Vector3(waterRadius, waterDepth, waterRadius));
            
            var waterMat = GameShaders.CreateMaterial(new Color(0.2f, 0.5f, 0.9f, 0.7f));
            batch.Add(waterMesh, waterTrs, waterMat.color, SurfaceCodes.Flat);

            // Пальмы: 2–3 штуки вокруг водоема (ствол + крона из конусов)
            int palmCount = Random.Range(2, 4);
            for (int i = 0; i < palmCount; i++)
            {
                float angle = i / (float)palmCount * Mathf.PI * 2f + Random.Range(-0.3f, 0.3f);
                float radius = waterRadius + 1.5f;
                Vector3 palmPos = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                palmPos.y = _world.GetHeight(palmPos.x, palmPos.z);

                // Ствол: цилиндр коричневый
                const float trunkHeight = 2.5f;
                const float trunkRadius = 0.15f;
                var trunkMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
                Matrix4x4 trunkTrs = ProceduralMesh.TRS(palmPos + Vector3.up * (trunkHeight * 0.5f), Quaternion.identity, new Vector3(trunkRadius, trunkHeight, trunkRadius));
                var trunkMat = GameShaders.CreateMaterial(new Color(0.4f, 0.25f, 0.1f));
                batch.Add(trunkMesh, trunkTrs, trunkMat.color, SurfaceCodes.Flat);

                // Крона: 3 сплюснутые сферы зелёные ( конуса в PrimitiveType нет)
                const float crownHeight = 1.2f;
                const float crownRadius = 0.8f;
                for (int layer = 0; layer < 3; layer++)
                {
                    float y = palmPos.y + trunkHeight + layer * (crownHeight * 0.6f);
                    float r = crownRadius * (1f - layer * 0.25f);
                    var crownMesh = ProceduralMesh.Prim(PrimitiveType.Sphere);
                    Matrix4x4 crownTrs = ProceduralMesh.TRS(new Vector3(palmPos.x, y, palmPos.z), Quaternion.identity, new Vector3(r, crownHeight * 0.5f, r));
                    var crownMat = GameShaders.CreateMaterial(new Color(0.2f, 0.6f, 0.2f));
                    batch.Add(crownMesh, crownTrs, crownMat.color, SurfaceCodes.Flat);
                }
            }

            // Камни: 4–6 штук вокруг водоема
            int rockCount = Random.Range(4, 7);
            for (int i = 0; i < rockCount; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float radius = waterRadius + Random.Range(0.5f, 2f);
                Vector3 rockPos = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                rockPos.y = _world.GetHeight(rockPos.x, rockPos.z);

                var rockMesh = ProceduralMesh.Prim(PrimitiveType.Sphere);
                float scale = Random.Range(0.2f, 0.5f);
                Matrix4x4 rockTrs = ProceduralMesh.TRS(rockPos + Vector3.up * (scale * 0.5f), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), new Vector3(scale, scale * 0.6f, scale));
                var rockMat = GameShaders.CreateMaterial(new Color(0.5f, 0.5f, 0.5f));
                batch.Add(rockMesh, rockTrs, rockMat.color, SurfaceCodes.Flat);
            }

            // Собрать меш
            Mesh oasisMesh = batch.Build("Oasis");
            var oasisGo = new GameObject("Oasis");
            oasisGo.AddComponent<OasisInteraction>(); // B-26: взаимодействие (лечение по F)
            // Меш уже собран в мировых координатах (Batch.Add) — объект остаётся в нуле.
            oasisGo.transform.SetParent(root, false);
            oasisGo.AddComponent<MeshFilter>().mesh = oasisMesh;
            oasisGo.AddComponent<MeshRenderer>().sharedMaterial = GameShaders.CreateMaterial(Color.white);
        }
    }

    /// <summary>
    /// B-26: Взаимодействие с оазисом — бесплатное лечение и снятие ран по F, кулдаун 120 с.
    /// </summary>
    public class OasisInteraction : MonoBehaviour
    {
        private Transform _player;
        private float _lastUseTime = -999f;
        private const float Cooldown = 120f;

        private void Start()
        {
            var player = GameObject.Find("Player");
            if (player != null) _player = player.transform;
        }

        private void Update()
        {
            if (_player == null) return;
            if (Time.time - _lastUseTime < Cooldown) return;

            float distance = Vector3.Distance(transform.position, _player.position);
            if (distance > 3f) return;

            if (Input.GetKeyDown(KeyCode.F))
            {
                UseOasis();
                _lastUseTime = Time.time;
            }
        }

        private void UseOasis()
        {
            var health = _player.GetComponent<SwordCombat>();
            if (health != null)
            {
                health.RefillHealth(); // Лечение до полного HP
                Wounds.Clear();        // Снятие всех ран
                GameProgress.OasisUsed++; // B-29: счётчик для квестов poi
                ControlsHint.Notice("Оазис: раны исцелены");
                Debug.Log("[Poi] оазис: лечение применено");
            }
        }
    }
}
