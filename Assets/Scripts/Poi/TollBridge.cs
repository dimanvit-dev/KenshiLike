using UnityEngine;

namespace Poi
{
    /// <summary>
    /// C-4: Мост-застава через вади — деревянный мост, перила, опоры, шлагбаум; F за 15 золота поднимает шлагбаум.
    /// </summary>
    public class TollBridge : MonoBehaviour
    {
        private static bool _initialized;
        private static WorldGenerator _world;
        private static int _seed;

        /// <summary>
        /// Инициализировать мост-заставу: проверить ячейки и построить, если можно.
        /// </summary>
        public static void Initialize(WorldGenerator world, int seed)
        {
            if (_initialized) return;
            _initialized = true;
            _world = world;
            _seed = seed;

            // Мост строится там, где есть вади (глубина > 0.6 рядом)
            for (int cx = -2; cx <= 2; cx++)
            {
                for (int cz = -2; cz <= 2; cz++)
                {
                    long cellKey = PoiManager.CellKey(cx * 12345 + 67890, cz * 54321 + 13579); // свой хэш для мостов
                    if (PoiManager.IsCellBuilt(cellKey)) continue;

                    Vector3 center = new Vector3(cx * 240f, 0f, cz * 240f);
                    TryBuildBridge(center);
                }
            }
        }

        private static void TryBuildBridge(Vector3 center)
        {
            if (_world == null) return;

            // Ограничение Agent A: один мост рядом — иначе старт карты переполняется NPC.
            if (PoiManager.Count(PoiKind.TollBridge) >= 1) return;

            // Мост строится там, где есть вади: глубина рядом > 0.6, но не слишком глубокая сама по себе
            float depth = _world.WaterDepthAt(center.x, center.z);
            if (depth >= 0.2f) return; // не в воде

            // Проверить, есть ли вади рядом (в 10-30 м глубина > 0.6)
            bool hasWadi = false;
            for (int i = 0; i < 8; i++)
            {
                float angle = i / 8f * Mathf.PI * 2f;
                float dist = Random.Range(10f, 30f);
                float sampleX = center.x + Mathf.Cos(angle) * dist;
                float sampleZ = center.z + Mathf.Sin(angle) * dist;
                if (_world.WaterDepthAt(sampleX, sampleZ) > 0.6f)
                {
                    hasWadi = true;
                    break;
                }
            }
            if (!hasWadi) return;

            if (_world.GetSlope(center.x, center.z, 2f) > 0.5f) return;

            // Отметить ячейку как занятую
            int cx = Mathf.RoundToInt(center.x / 240f);
            int cz = Mathf.RoundToInt(center.z / 240f);
            long cellKey = PoiManager.CellKey(cx * 12345 + 67890, cz * 54321 + 13579);
            if (PoiManager.IsCellBuilt(cellKey)) return;
            PoiManager.MarkCellBuilt(cellKey);

            // Построить геометрию моста
            BuildBridgeGeometry(center);

            // Зарегистрировать POI
            PoiInfo info = new PoiInfo
            {
                Pos = center,
                Name = "Мост-застава",
                Kind = PoiKind.TollBridge
            };
            PoiManager.Register(info);

            Debug.Log($"[Poi] мост построен ({center.x:0},{center.z:0})");
        }

        private static void BuildBridgeGeometry(Vector3 center)
        {
            float groundY = _world.GetHeight(center.x, center.z);
            center = new Vector3(center.x, groundY + 1.5f, center.z); // мост приподнят над землёй

            var batch = new ProceduralMesh.Batch();
            var woodMat = GameShaders.CreateMaterial(new Color(0.48f, 0.36f, 0.24f));

            // Деревянный мост 12 м длиной, 3 м шириной
            const float bridgeLength = 12f;
            const float bridgeWidth = 3f;
            const float bridgeHeight = 0.2f;

            var plankMesh = ProceduralMesh.Prim(PrimitiveType.Cube);

            // Настил
            Matrix4x4 deckTrs = ProceduralMesh.TRS(center, Quaternion.identity, new Vector3(bridgeLength, bridgeHeight, bridgeWidth));
            batch.Add(plankMesh, deckTrs, woodMat.color, SurfaceCodes.Wood);

            // Перила (две балки по бокам)
            const float railHeight = 1f;
            const float railThickness = 0.1f;
            Vector3[] railPositions = new Vector3[]
            {
                center + new Vector3(0f, railHeight * 0.5f, -bridgeWidth * 0.5f),
                center + new Vector3(0f, railHeight * 0.5f, bridgeWidth * 0.5f)
            };
            foreach (var railPos in railPositions)
            {
                Matrix4x4 railTrs = ProceduralMesh.TRS(railPos, Quaternion.identity, new Vector3(bridgeLength, railHeight, railThickness));
                batch.Add(plankMesh, railTrs, woodMat.color, SurfaceCodes.Wood);
            }

            // Две опоры (цилиндры по бокам)
            const float supportHeight = 2f;
            const float supportRadius = 0.2f;
            var supportMesh = ProceduralMesh.Prim(PrimitiveType.Cylinder);
            Vector3[] supportPositions = new Vector3[]
            {
                center + new Vector3(-bridgeLength * 0.4f, -supportHeight * 0.5f, 0f),
                center + new Vector3(bridgeLength * 0.4f, -supportHeight * 0.5f, 0f)
            };
            foreach (var suppPos in supportPositions)
            {
                Matrix4x4 suppTrs = ProceduralMesh.TRS(suppPos, Quaternion.identity, new Vector3(supportRadius, supportHeight, supportRadius));
                batch.Add(supportMesh, suppTrs, woodMat.color, SurfaceCodes.Wood);
            }

            // Собрать меш
            Mesh bridgeMesh = batch.Build("TollBridge");
            var bridgeGo = new GameObject("TollBridge");
            // Меш уже собран в мировых координатах (Batch.Add) — объект остаётся в нуле.
            // bridgeGo.transform.position = center;
            bridgeGo.AddComponent<MeshFilter>().mesh = bridgeMesh;
            bridgeGo.AddComponent<MeshRenderer>().sharedMaterial = woodMat;

            // Шлагбаум у въезда
            var barrierGo = new GameObject("BridgeBarrier");
            barrierGo.transform.position = center + new Vector3(-bridgeLength * 0.5f - 2f, 0f, 0f);
            barrierGo.AddComponent<BarrierGate>();

            Debug.Log($"[Poi] мост: длина={bridgeLength:0} м, ширина={bridgeWidth:0} м, шлагбаум у въезда");
        }
    }

    /// <summary>
    /// Шлагбаум моста: F за 15 золота поднимает перекладину на 8 секунд.
    /// </summary>
    public class BarrierGate : MonoBehaviour
    {
        private bool _isOpen;
        private float _openTimer;
        private Transform _player;
        private Transform _barrier;

        private void Start()
        {
            // Визуализация шлагбаума: поворотная перекладина
            var barrierGo = new GameObject("BarrierArm");
            barrierGo.transform.position = transform.position + Vector3.up * 1.2f;
            barrierGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); // горизонтально

            var batch = new ProceduralMesh.Batch();
            var woodMat = GameShaders.CreateMaterial(new Color(0.65f, 0.15f, 0.15f));
            var armMesh = ProceduralMesh.Prim(PrimitiveType.Cube);
            Matrix4x4 armTrs = ProceduralMesh.TRS(Vector3.zero, Quaternion.identity, new Vector3(2.5f, 0.1f, 0.1f));
            batch.Add(armMesh, armTrs, woodMat.color, SurfaceCodes.Flat);

            Mesh armMeshBuilt = batch.Build("BarrierArm");
            barrierGo.AddComponent<MeshFilter>().mesh = armMeshBuilt;
            barrierGo.AddComponent<MeshRenderer>().sharedMaterial = woodMat;
            _barrier = barrierGo.transform;
        }

        private void Update()
        {
            if (_isOpen)
            {
                _openTimer -= Time.deltaTime;
                if (_openTimer <= 0f)
                {
                    CloseBarrier();
                }
                return;
            }

            if (_player == null)
            {
                var p = GameObject.Find("Player");
                if (p != null) _player = p.transform;
                else return;
            }

            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist < 3f && Input.GetKeyDown(KeyCode.F))
            {
                TryOpen();
            }
        }

        private void TryOpen()
        {
            int gold = Inventory.Get("золото");
            if (gold < 15)
            {
                ControlsHint.Notice("Пошлина 15 золота");
                return;
            }

            // Списать золото
            Inventory.Remove("золото", 15);

            ControlsHint.Notice("Пошлина уплачена");
            GameAudio.PlayAt(transform.position, GameAudio.Hit, 0.5f, 1.1f);

            OpenBarrier();
            _openTimer = 8f; // шлагбаум поднят на 8 секунд
            _isOpen = true;
        }

        private void OpenBarrier()
        {
            if (_barrier != null)
            {
                _barrier.localRotation = Quaternion.Euler(0f, 0f, 0f); // вертикально (поднят)
            }
        }

        private void CloseBarrier()
        {
            if (_barrier != null)
            {
                _barrier.localRotation = Quaternion.Euler(0f, 0f, 90f); // горизонтально (опущен)
            }
            _isOpen = false;
        }
    }
}