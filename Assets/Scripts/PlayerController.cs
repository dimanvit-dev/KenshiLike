using UnityEngine;

/// <summary>
/// Движение игрока в духе Kenshi: WASD относительно камеры,
/// CharacterController, бег на Shift, прыжок на Space.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Скорость")]
    [SerializeField] private float walkSpeed = 3.5f;
    [SerializeField] private float runSpeed = 7f;

    [Header("Поворот")]
    [SerializeField] private float rotationSpeed = 20f;

    [Header("Физика")]
    [SerializeField] private float gravity = -25f;
    [SerializeField] private float jumpHeight = 1.6f;

    private CharacterController _controller;
    private ThirdPersonCamera _camera;
    private float _verticalVelocity;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        // Камеру ищем лениво — на случай порядка инициализации
        if (_camera == null)
            _camera = Camera.main != null ? Camera.main.GetComponent<ThirdPersonCamera>() : null;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        bool moving = new Vector2(h, v).sqrMagnitude > 0.01f;

        float speed = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            ? runSpeed : walkSpeed;

        if (moving && _camera != null)
        {
            Vector3 forward = _camera.ForwardOnPlane;
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);

            Vector3 move = forward * v + right * h;
            move = move.normalized * speed;

            // Разворачиваем персонажа в сторону движения
            var flat = new Vector3(move.x, 0f, move.z);
            if (flat.sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(flat);
                float t = 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, t);
            }

            _controller.Move(move * Time.deltaTime + Vector3.up * _verticalVelocity * Time.deltaTime);
        }
        else
        {
            _controller.Move(Vector3.up * _verticalVelocity * Time.deltaTime);

            // В покое персонаж стоит лицом туда, куда смотрит камера —
            // иначе создаётся ощущение, что он «ходит спиной»
            if (_camera != null)
            {
                Vector3 f = _camera.ForwardOnPlane;
                if (f.sqrMagnitude > 0.0001f)
                {
                    Quaternion target = Quaternion.LookRotation(new Vector3(f.x, 0f, f.z));
                    float t = 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime);
                    transform.rotation = Quaternion.Slerp(transform.rotation, target, t);
                }
            }
        }

        // Гравитация и прыжок
        if (_controller.isGrounded)
        {
            if (Input.GetButtonDown("Jump"))
                _verticalVelocity = Mathf.Sqrt(2f * -gravity * jumpHeight);
            else
                _verticalVelocity = -2f; // прижимаем к земле
        }
        else
        {
            _verticalVelocity += gravity * Time.deltaTime;
        }
    }
}