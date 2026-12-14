using System.Collections.Generic;
using UnityEngine;

namespace Poi
{
    /// <summary>
    /// Базовый класс для построителей достопримечательностей.
    /// Обеспечивает детерминированную постановку по сетке, проверку условий (суша, уклон, дистанция).
    /// </summary>
    public abstract class PoiBuilder
    {
        protected WorldGenerator World { get; private set; }
        protected int WorldSeed { get; private set; }

        protected PoiBuilder(WorldGenerator world, int seed)
        {
            World = world;
            WorldSeed = seed;
        }

        /// <summary>
        /// Проверить, можно ли построить POI в этих координатах (суша, уклон, дистанция от городов/лагерей).
        /// </summary>
        protected virtual bool CanBuildAt(Vector3 pos, float minDistToCities, float minDistToCamps, float maxSlope)
        {
            if (World == null) return false;

            // Суша: вода не должна быть слишком глубокой
            if (World.WaterDepthAt(pos.x, pos.z) >= 0.2f) return false;

            // Уклон: не слишком крутой
            if (World.GetSlope(pos.x, pos.z, 2f) > maxSlope) return false;

            // Дистанция от городов
            foreach (var city in Cities.All)
            {
                float dist = Vector3.Distance(new Vector3(pos.x, 0f, pos.z), city.Center);
                if (dist < minDistToCities) return false;
            }

            // Дистанция от лагерей
            foreach (var camp in BanditCamp.Camps)
            {
                float dist = Vector3.Distance(new Vector3(pos.x, 0f, pos.z), camp.center);
                if (dist < minDistToCamps) return false;
            }

            return true;
        }

        /// <summary>
        /// Детерминированный хэш для ячейки сетки.
        /// </summary>
        protected long CellHash(int cx, int cz)
        {
            return PoiManager.CellKey(cx, cz);
        }
    }
}