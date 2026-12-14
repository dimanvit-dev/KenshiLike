using UnityEngine;

namespace Poi
{
    /// <summary>
    /// Менеджер достопримечательностей: регистрирует построенные POI, ведёт счётчики.
    /// </summary>
    public class PoiManager : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<PoiInfo> _all = new System.Collections.Generic.List<PoiInfo>();
        private static readonly System.Collections.Generic.HashSet<long> _builtCells = new System.Collections.Generic.HashSet<long>();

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