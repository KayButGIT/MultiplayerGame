using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public sealed class ThirdPersonCameraController : MonoBehaviour
{
    [SerializeField] private float distance = 5f;
    [SerializeField] private float sensitivity = 0.12f;
    [SerializeField] private float minimumPitch = -25f;
    [SerializeField] private float maximumPitch = 65f;
    [SerializeField] private float followSharpness = 18f;
    private Transform _target;
    private float _yaw;
    private float _pitch = 15f;

    public Vector3 PlanarForward => Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;

    public void SetTarget(Transform target)
    {
        _target = target;
        if (_target != null)
        {
            _yaw = _target.eulerAngles.y;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void LateUpdate()
    {
        if (_target == null)
            return;

        Mouse mouse = Mouse.current;
        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 look = mouse.delta.ReadValue() * sensitivity;
            _yaw += look.x;
            _pitch = Mathf.Clamp(_pitch - look.y, minimumPitch, maximumPitch);
        }

        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 focusPoint = _target.position + Vector3.up * 1.35f;
        Vector3 desiredPosition = focusPoint - rotation * Vector3.forward * distance;
        Vector3 offset = desiredPosition - focusPoint;
        float desiredDistance = offset.magnitude;
        int collisionMask = ~(1 << _target.gameObject.layer);
        if (Physics.SphereCast(
                focusPoint,
                0.2f,
                offset.normalized,
                out RaycastHit hit,
                desiredDistance,
                collisionMask,
                QueryTriggerInteraction.Ignore))
            desiredPosition = focusPoint + offset.normalized * Mathf.Max(0.35f, hit.distance - 0.1f);

        float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);
        transform.rotation = rotation;
    }
}
