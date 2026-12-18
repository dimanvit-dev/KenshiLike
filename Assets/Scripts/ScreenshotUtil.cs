using System.IO;
using UnityEngine;

/// <summary>M31: сохранение кадра с главной камеры в PNG без модуля ScreenCapture.</summary>
public static class ScreenshotUtil
{
    public static bool Capture(string path)
    {
        var cam = Camera.main;
        if (cam == null) return false;

        int w = Mathf.Max(1, Screen.width);
        int h = Mathf.Max(1, Screen.height);
        string dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var rt = RenderTexture.GetTemporary(w, h, 24);
        var prevTarget = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = prevTarget;

        var prevActive = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = prevActive;
        RenderTexture.ReleaseTemporary(rt);

        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.Destroy(tex);
        return true;
    }
}
