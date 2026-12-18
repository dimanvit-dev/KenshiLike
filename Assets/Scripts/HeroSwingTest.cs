using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// M31: самопроверка взмаха героя (флаг -heroswingtest).
/// Выполняет обычный и сильный удар в обе стороны комбо и проверяет,
/// что кончик клинка на замахе, в ударе, на проводке и возврате впереди героя.
/// </summary>
public class HeroSwingTest : MonoBehaviour
{
    private float _w, _h, _f, _r;
    private int _dir;

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2.5f);

        var player = GameObject.Find("Player");
        var combat = player != null ? player.GetComponent<SwordCombat>() : null;
        var samurai = player != null ? player.GetComponent<Samurai>() : null;
        if (combat == null || samurai == null)
        {
            Debug.Log("[HeroSwingTest] нет героя/боя/самурая, ok=False");
            Application.Quit();
            yield break;
        }

        string shotsDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
        Directory.CreateDirectory(shotsDir);

        bool allForward = true;
        float nW = 1f, nH = 1f, nF = 1f, nR = 1f;
        float hW = 1f, hH = 1f, hF = 1f, hR = 1f;

        // Обычный удар — два раза подряд, чтобы проверить обе стороны комбо.
        for (int i = 0; i < 2; i++)
        {
            bool first = i == 0;
            yield return Attack(combat, samurai, false, first, false, shotsDir);
            bool ok = _w > 0.15f && _h >= 0.90f && _f > 0.15f && _r > 0.15f;
            allForward &= ok;
            if (first)
            {
                nW = _w; nH = _h; nF = _f; nR = _r;
            }
            else
            {
                nW = Mathf.Min(nW, _w); nH = Mathf.Min(nH, _h);
                nF = Mathf.Min(nF, _f); nR = Mathf.Min(nR, _r);
            }
            Debug.Log($"[HeroSwingTest] обычный[{i + 1}] (комбо={(_dir > 0 ? "+" : "-")}): " +
                      $"замах={_w:0.00}, удар={_h:0.00}, проводка={_f:0.00}, возврат={_r:0.00}, ok={ok}");
        }

        // Сильный удар — тоже в обе стороны комбо.
        for (int i = 0; i < 2; i++)
        {
            bool first = i == 0;
            yield return Attack(combat, samurai, true, false, first, shotsDir);
            bool ok = _w > 0.15f && _h >= 0.90f && _f > 0.15f && _r > 0.15f;
            allForward &= ok;
            if (first)
            {
                hW = _w; hH = _h; hF = _f; hR = _r;
            }
            else
            {
                hW = Mathf.Min(hW, _w); hH = Mathf.Min(hH, _h);
                hF = Mathf.Min(hF, _f); hR = Mathf.Min(hR, _r);
            }
            Debug.Log($"[HeroSwingTest] сильный[{i + 1}] (комбо={(_dir > 0 ? "+" : "-")}): " +
                      $"замах={_w:0.00}, удар={_h:0.00}, проводка={_f:0.00}, возврат={_r:0.00}, ok={ok}");
        }

        Debug.Log($"[HeroSwingTest] обычный: замах={nW:0.00}, удар={nH:0.00}, проводка={nF:0.00}, возврат={nR:0.00}; " +
                  $"сильный: замах={hW:0.00}, удар={hH:0.00}, проводка={hF:0.00}, возврат={hR:0.00}; " +
                  $"все_впереди={(allForward ? "да" : "нет")}, ok={allForward}");

        yield return new WaitForSeconds(0.5f);
        Application.Quit();
    }

    private IEnumerator Attack(SwordCombat combat, Samurai samurai, bool heavy, bool shotsLight, bool shotsHeavy, string shotsDir)
    {
        float duration = 0.55f;
        bool started = false;
        for (int i = 0; i < 80 && !started; i++)
        {
            duration = Mathf.Clamp(combat.AttackCooldown * (heavy ? 1.35f : 1f), 0.32f, 0.95f);
            if (combat.TryAttack(false, heavy))
            {
                started = true;
                break;
            }
            yield return new WaitForSeconds(0.1f);
        }
        if (!started)
        {
            _w = _h = _f = _r = 0f;
            _dir = 0;
            yield break;
        }

        if (shotsLight)
        {
            yield return new WaitForSeconds(duration * 0.27f);
            ScreenshotUtil.Capture(Path.Combine(shotsDir, "hero_swing_windup.png"));
            yield return new WaitForSeconds(duration * 0.20f);
            ScreenshotUtil.Capture(Path.Combine(shotsDir, "hero_swing_hit.png"));
            yield return new WaitForSeconds(duration * 0.40f);
        }
        else if (shotsHeavy)
        {
            yield return new WaitForSeconds(duration * 0.47f);
            ScreenshotUtil.Capture(Path.Combine(shotsDir, "hero_swing_heavy.png"));
            yield return new WaitForSeconds(duration * 0.40f);
        }
        else
        {
            yield return new WaitForSeconds(duration * 0.90f);
        }

        float guard = 0f;
        while (samurai.Attacking && guard < 2f)
        {
            guard += Time.deltaTime;
            yield return null;
        }
        yield return new WaitForSeconds(0.15f);

        _w = samurai.SwingWindupDot;
        _h = samurai.SwingHitDot;
        _f = samurai.SwingFollowDot;
        _r = samurai.SwingReturnDot;
        _dir = samurai.ComboDirection;
    }
}
