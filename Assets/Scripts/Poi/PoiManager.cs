using UnityEngine;

namespace Poi
{
    /// <summary>
    /// Менеджер достопримечательностей: регистрирует построенные POI, ведёт счётчики,
    /// стриминг по мере движения героя (C-7).
    /// </summary>
    public class PoiManager : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<PoiInfo> _all = new System.Collections.Generic.List<PoiInfo>();
        private static readonly System.Collections.Generic.HashSet<long> _builtCells = new System.Collections.Generic.HashSet<long>();
        private static Transform _player;
        private static float _streamingTimer;
        private const float StreamingInterval = 4f; // пересчёт раз в 4 секунды
        private const float CellSize = 220f; // шаг сетки ячеек POI
        private const float MinDistance = 150f; // минимальная дистанция до героя
        private const float MaxDistance = 350f; // максимальная дистанция до героя

        /// <summary>Все построенные POI (публичный API для Agent A).</summary>
        public static System.Collections.Generic.IReadOnlyList<PoiInfo> All => _all;

        /// <summary>Счётчик POI по типу (публичный API для Agent A).</summary>
        public static int Count(PoiKind kind)
        {
            int n = 0;
            foreach (var info in _all)
                if (info.Kind == kind) n++;
            return n;
        }

        /// <summary>Проверить, занята ли ячейка сетки.</summary>
        public static bool IsCellBuilt(long cellKey) => _builtCells.Contains(cellKey);

        /// <summary>Отметить ячейку как занятую.</summary>
        public static void MarkCellBuilt(long cellKey) => _builtCells.Add(cellKey);

        /// <summary>Зарегистрировать построенный POI.</summary>
        public static void Register(PoiInfo info) => _all.Add(info);

        /// <summary>Детерминированный хэш ячейки по координатам сетки.</summary>
        public static long CellKey(int cx, int cz)
        {
            unchecked
            {
                return ((long)cx << 32) | (uint)(cz & 0xFFFFFFFF);
            }
        }

        private void Start()
        {
            // Найти игрока один раз при старте
            var playerGo = GameObject.Find("Player");
            if (playerGo != null) _player = playerGo.transform;

            // Инициализировать миры для всех типов POI (C-7: стриминг вместо стартовой постройки)
            var world = WorldGenerator.Instance;
            if (world != null)
            {
                int seed = world.Seed;
                Arena.Initialize(world, seed);
                RuinFort.Initialize(world, seed);
                Shrine.Initialize(world, seed);
                TollBridge.Initialize(world, seed);
                CaravanStop.Initialize(world, seed);
            }
        }

        private void Update()
        {
            if (_player == null) return;

            _streamingTimer -= Time.deltaTime;
            if (_streamingTimer <= 0f)
            {
                _streamingTimer = StreamingInterval;
                StreamNearbyPOI();
            }
        }

        /// <summary>
        /// C-7: Стриминг — искать ближайшую непостроенную ячейку в 150-350 м от героя.
        /// Строить не больше одной достопримечательности за тик, чтобы не спамить Population.
        /// </summary>
        private void StreamNearbyPOI()
        {
            if (_player == null) return;

            Vector3 playerPos = _player.position;
            Vector2 playerXZ = new Vector2(playerPos.x, playerPos.z);

            // Ячейки вокруг героя (Agent A): раньше перебирался квадрат вокруг мирового нуля,
            // поэтому POI строились только у точки старта и исчезали, стоило отойти
            int playerCellX = Mathf.RoundToInt(playerPos.x / CellSize);
            int playerCellZ = Mathf.RoundToInt(playerPos.z / CellSize);
            int radius = Mathf.CeilToInt(MaxDistance / CellSize);

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    int cx = playerCellX + dx;
                    int cz = playerCellZ + dz;
                    long cellKey = CellKey(cx, cz);
                    if (IsCellBuilt(cellKey)) continue;

                    Vector3 cellCenter = new Vector3(cx * CellSize, 0f, cz * CellSize);
                    float distance = Vector2.Distance(playerXZ, new Vector2(cellCenter.x, cellCenter.z));

                    // Строить только в диапазоне 150-350 м от героя
                    if (distance < MinDistance || distance > MaxDistance) continue;

                    // Попытка построить POI в этой ячейке (тип определяется детерминированно)
                    PoiKind kind = DeterminePOIType(cx, cz);

                    // Выгрузки POI ещё нет: без лимита население росло бы бесконечно, пока герой идёт
                    if (Count(kind) >= LimitFor(kind)) continue;

                    if (TryBuildPOI(kind, cellCenter))
                        return; // одна постройка за тик
                }
            }
        }

        /// <summary>Предел POI одного типа в мире (стриминг без выгрузки).</summary>
        private static int LimitFor(PoiKind kind) => kind switch
        {
            PoiKind.Arena => 2,
            PoiKind.RuinFort => 2,
            PoiKind.Shrine => 4,
            PoiKind.TollBridge => 3,
            _ => 3,
        };

        /// <summary>
        /// Детерминированно определить тип POI для ячейки (арена, форт, святилище и т. д.).
        /// </summary>
        private PoiKind DeterminePOIType(int cx, int cz)
        {
            // Пространственный хэш: uint-переполнение и положительный остаток дают ровное
            // распределение. Раньше long уходил в Mathf.Abs(float) и почти все ячейки
            // превращались в арены (Agent A).
            unchecked
            {
                uint hash = (uint)(cx * 73856093) ^ (uint)(cz * 19349663);
                return (PoiKind)(hash % 5);
            }
        }

        /// <summary>
        /// Попытка построить POI заданного типа в данной позиции.
        /// Возвращает true, если постройка удалась.
        /// </summary>
        private bool TryBuildPOI(PoiKind kind, Vector3 center)
        {
            // Проверка базовых условий: суша, уклон, дистанция от городов/лагерей
            var world = WorldGenerator.Instance;
            if (world == null) return false;

            if (world.WaterDepthAt(center.x, center.z) >= 0.2f) return false;
            if (world.GetSlope(center.x, center.z, 2f) > 0.5f) return false;

            // Дистанция от городов и лагерей
            foreach (var city in Cities.All)
            {
                float dist = Vector3.Distance(new Vector3(center.x, 0f, center.z), city.Center);
                if (dist < 140f) return false;
            }

            foreach (var camp in BanditCamp.Camps)
            {
                float dist = Vector3.Distance(new Vector3(center.x, 0f, center.z), camp.center);
                if (dist < 140f) return false;
            }

            // Отметить ячейку как занятую
            int cx = Mathf.RoundToInt(center.x / CellSize);
            int cz = Mathf.RoundToInt(center.z / CellSize);
            long cellKey = CellKey(cx, cz);
            if (IsCellBuilt(cellKey)) return false;
            MarkCellBuilt(cellKey);

            // Построить соответствующий тип POI
            switch (kind)
            {
                case PoiKind.Arena:
                    Arena.BuildAt(center);
                    break;
                case PoiKind.RuinFort:
                    RuinFort.BuildAt(center);
                    break;
                case PoiKind.Shrine:
                    Shrine.BuildAt(center);
                    break;
                case PoiKind.TollBridge:
                    TollBridge.BuildAt(center);
                    break;
                case PoiKind.CaravanStop:
                    CaravanStop.BuildAt(center);
                    break;
            }

            return true;
        }
    }

    /// <summary>Тип достопримечательности.</summary>
    public enum PoiKind { Arena, RuinFort, Shrine, TollBridge, CaravanStop }

    /// <summary>Информация о достопримечательности.</summary>
    public struct PoiInfo
    {
        public Vector3 Pos;
        public string Name;
        public PoiKind Kind;
    }
}