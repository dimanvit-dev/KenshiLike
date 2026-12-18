using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// M31: самопроверка видимости воды (флаг -watervisibilitytest).
/// Проверяет параметры материала/шейдера, наличие объекта воды, находит водоём,
/// телепортирует героя к южному берегу пруда и делает скриншот water_visible.png.
/// </summary>
public class WaterVisibilityTest : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2.5f);

        var world = WorldGenerator.Instance;
        var mat = GameShaders.CreateWaterMaterial();
        Color c = mat != null ? mat.color : Color.black;
        string shaderName = mat != null && mat.shader != null ? mat.shader.name : "null";
        bool colorOk = mat != null && c.b > c.r + 0.08f && c.a >= 0.55f && c.a <= 0.80f;
        bool shaderOk = shaderName == "KenshiLike/Water";

        var waterGo = GameObject.Find("Water");
        var renderer = waterGo != null ? waterGo.GetComponent<MeshRenderer>() : null;
        bool objOk = waterGo != null && waterGo.activeInHierarchy && renderer != null && renderer.enabled
                     && renderer.sharedMaterial != null && renderer.sharedMaterial.shader != null
                     && renderer.sharedMaterial.shader.name == "KenshiLike/Water";

        bool found = false;
        float bestDepth = 0f;
        Vector3 spot = Vector3.zero;

        if (world != null)
        {
            // Южная часть пруда Долины новичка: камера смотрит сзади на север, на воду.
            float pondX = WorldGenerator.ValleyPondX;
            float pondZ = WorldGenerator.ValleyPondZ;
            for (float dz = 0f; dz <= 35f && !found; dz += 0.5f)
            {
                float x = pondX, z = pondZ - dz;
                float depth = world.WaterDepthAt(x, z);
                if (depth >= 1.0f && depth <= 2.2f)
                {
                    spot = new Vector3(x, world.GetHeight(x, z), z);
                    bestDepth = depth;
                    found = true;
                }
            }

            // Запасной поиск: любая точка мира с глубиной > 0.6 м.
            if (!found)
            {
                for (float x = -260f; x <= 260f && !found; x += 10f)
                    for (float z = -260f; z <= 260f && !found; z += 10f)
                    {
                        float depth = world.WaterDepthAt(x, z);
                        if (depth > 0.6f)
                        {
                            spot = new Vector3(x, world.GetHeight(x, z), z);
                            bestDepth = depth;
                            found = true;
                        }
                    }
            }
        }

        string shotsDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
        Directory.CreateDirectory(shotsDir);
        string shotPath = Path.Combine(shotsDir, "water_visible.png");

        if (found)
        {
            DebugHooks.MovePlayer(spot);
            yield return new WaitForSeconds(1.6f);
            ScreenshotUtil.Capture(shotPath);
            yield return new WaitForSeconds(0.7f);
        }

        bool ok = colorOk && shaderOk && objOk && found && File.Exists(shotPath);
        Debug.Log($"[WaterTest] цвет=({c.r:0.00},{c.g:0.00},{c.b:0.00},{c.a:0.00}), " +
                  $"шейдер={shaderName}, объект={(objOk ? "да" : "нет")}, " +
                  $"вода_найдена={(found ? "да" : "нет")} (глубина={bestDepth:0.00}, x={spot.x:0}, z={spot.z:0}), " +
                  $"ok={ok}");

        yield return new WaitForSeconds(0.3f);
        Application.Quit();
    }
}
