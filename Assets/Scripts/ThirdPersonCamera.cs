using UnityEngine;

/// <summary>
/// Камера от третьего лица: вращение зажатой ПКМ, зум колесом,
/// плавное следование за целью (как в Kenshi).
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform Target;

    [Header("Дистанция")]
    [SerializeField] private float distance = 6f;
    [SerializeField] private float minDistance = 2.5f;
    [SerializeField] private float maxDistance = 14f;
    [SerializeField] private float zoomSpeed = 5f;

    [Header("Вращение")]
    [SerializeField] private float sensitivity = 0.25f;
    [SerializeField] private float keyTurnSpeed = 150f;   // Q/E — поворот камеры с клавиатуры, град/с
    [SerializeField] private float minPitch = 5f;
    [SerializeField] private float maxPitch = 75f;

    [Header("Сглаживание")]
    [SerializeField] private float positionSmoothing = 10f;
    [SerializeField] private float pivotHeight = 1.6f;

    private float _yaw;
    private float _pitch = 25f;
    private bool _initialized;
    private static float _shake;
    private Camera _cam;

    /// <summary>Встряска камеры: попадания, полученный урон, тяжёлые удары.</summary>
    public static void Shake(float amount)
    {
        _shake = Mathf.Min(0.5f, Mathf.Max(_shake, amount));
    }

    /// <summary>Направление "вперёд" камеры, спроецированное на горизонт (для движения WASD).</summary>
    public Vector3 ForwardOnPlane
    {
        get
        {
            Vector3 f = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            return new Vector3(f.x, 0f, f.z);
        }
    }

    private void LateUpdate()
    {
        if (Target == null) return;
        if (Input.GetMouseButton(1))
        {
            _yaw += Input.GetAxis("Mouse X") * sensitivity * Settings.MouseSensitivity;
            _pitch -= Input.GetAxis("Mouse Y") * sensitivity * Settings.MouseSensitivity;
            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
        }

        // Обзор из настроек (меню ESC): держим камеру в согласии с ползунком
        if (_cam == null) _cam = GetComponent<Camera>();
        if (_cam != null && !Mathf.Approximately(_cam.fieldOfView, Settings.FieldOfView))
            _cam.fieldOfView = Settings.FieldOfView;

        // Q/E — плавный поворот камеры с клавиатуры: Q — влево, E — вправо
        float keyTurn = 0f;
        if (Input.GetKey(KeyCode.Q)) keyTurn -= 1f;
        if (Input.GetKey(KeyCode.E)) keyTurn += 1f;
        if (keyTurn != 0f)
            _yaw += keyTurn * keyTurnSpeed * Time.deltaTime;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (!Mathf.Approximately(scroll, 0f))
            distance = Mathf.Clamp(distance - scroll * zoomSpeed, minDistance, maxDistance);

        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 pivot = Target.position + Vector3.up * pivotHeight;
        Vector3 desired = pivot - rotation * Vector3.forward * distance;

        if (!_initialized)
        {
            transform.position = desired;
            _initialized = true;
        }
        else
        {
            float t = 1f - Mathf.Exp(-positionSmoothing * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, t);
        }

        transform.rotation = rotation;

        // Встряска затухает сама; на паузе (deltaTime = 0) не применяется и не «залипает»
        if (_shake > 0.0001f && Time.deltaTime > 0f)
        {
            transform.position += Random.insideUnitSphere * _shake;
            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 1.6f);
        }
    }
}