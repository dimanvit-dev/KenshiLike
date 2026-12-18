using UnityEngine;

/// <summary>
/// B-9: Сундук с лутом у лагеря — при подходе на 2 м выдаёт 30-80 золота + 1 железо/бинт,
/// показывает уведомление и один раз открывается (крышка/исчезновение). Сундук не блокирует проход.
/// </summary>
public class LootChest : MonoBehaviour
{
    private bool _opened;
    private Transform _player;

    private void Update()
    {
        if (_opened) return;

        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
            else return;
        }

        float dist = Vector3.Distance(transform.position, _player.position);
        if (dist < 2f)
        {
            Open();
        }
    }

    private void Open()
    {
        _opened = true;

        // Выдача лута: 30-80 золота + 1 железо или бинт
        int gold = Random.Range(30, 81);
        Inventory.Add("золото", gold);

        // Случайный предмет: железо или бинт
        if (Random.value < 0.5f)
            Inventory.Add("железо", 1);
        else
            Inventory.Add(Healing.BandageItem, 1, false);

        ControlsHint.Notice($"Сундук открыт: +{gold} золота");
        GameAudio.PlayAt(transform.position, GameAudio.Hit, 0.6f, 1.2f);
        WorldSoundsManager.PlayLootCoin(transform.position); // B-71: звон монет

        // Визуальный эффект: сундук "открывается" — уменьшаем и 사라емся
        StartCoroutine(FadeOut());
    }

    private System.Collections.IEnumerator FadeOut()
    {
        // Анимация: сундук уменьшается и исчезает за 0.5 с
        float t = 0f;
        Vector3 initialScale = transform.localScale;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            float scale = Mathf.Lerp(1f, 0f, t / 0.5f);
            transform.localScale = initialScale * scale;
            yield return null;
        }
        Destroy(gameObject);
    }
}