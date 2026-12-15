using UnityEngine;

/// <summary>
/// Подсказки при входе в биом: когда герой впервые оказывается в заброшенных руинах
/// или в болоте, игра предупреждает об опасности. Проверка раз в 0.5 с,
/// повтор не чаще раза в минуту — уведомления не спамят.
/// </summary>
public class BiomeNotice : MonoBehaviour
{
    private WorldGenerator _world;
    private float _timer;
    private float _cooldown;
    private Biome _last = Biome.Desert;

    private void Update()
    {
        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        float step = 0.5f;
        _timer = step;

        if (_world == null)
        {
            _world = FindObjectOfType<WorldGenerator>();
            if (_world == null) return;
        }

        _cooldown -= step;
        Biome now = _world.BiomeAt(transform.position.x, transform.position.z);
        if (now == _last) return;

        _last = now;
        if (_cooldown > 0f) return;

        if (now == Biome.Ruins)
        {
            ControlsHint.Notice("Заброшенные руины: здесь бродят роботы-стражи. Осторожно!");
            _cooldown = 60f;
        }
        else if (now == Biome.Swamp)
        {
            ControlsHint.Notice("Болото: трясина, камыш и вода в низинах");
            _cooldown = 60f;
        }
        else if (now == Biome.Ash)
        {
            ControlsHint.Notice("Пепельные земли: чёрная зола, угольные скалы и обугленные деревья");
            _cooldown = 60f;
        }
        else if (now == Biome.Canyon)
        {
            ControlsHint.Notice("Красные каньоны: рваные месы, красная глина и сухие склоны");
            _cooldown = 60f;
        }
        else if (now == Biome.Salt)
        {
            ControlsHint.Notice("Соляные равнины: белая корка соли, ни укрытий, ни воды");
            _cooldown = 60f;
        }
        else if (now == Biome.Valley)
        {
            ControlsHint.Notice("Долина новичка: здесь безопасно — враги сюда не заходят. Школа новичка впереди, подсказки — слева (F4)");
            _cooldown = 60f;
        }
    }
}
