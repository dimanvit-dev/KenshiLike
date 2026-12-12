using UnityEngine;

/// <summary>
/// Перезапуск процесса игры. Единственный надёжный способ сбросить статические системы
/// (инвентарь, статы, экипировка, реестр убитых, репутация) — «Новая игра» из меню.
/// </summary>
public static class AppRestart
{
    public static void Restart()
    {
        try
        {
            // Application.dataPath = "<ИмяExe>_Data"; имя exe — то же, но без суффикса
            string dir = System.IO.Path.GetDirectoryName(Application.dataPath);
            string baseName = System.IO.Path.GetFileName(Application.dataPath);
            if (baseName.EndsWith("_Data"))
                baseName = baseName.Substring(0, baseName.Length - "_Data".Length);
            string exe = System.IO.Path.Combine(dir, baseName + ".exe");

            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = true });
            Debug.Log($"Restart: запускаю {exe}");
        }
        catch (System.Exception e)
        {
            Debug.Log("Restart failed: " + e.Message);
        }
        Application.Quit();
    }
}
