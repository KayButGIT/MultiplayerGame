using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Combatant))]
public sealed class PlayerController : MonoBehaviour
{
    [SerializeField] private float gravity = -24f;
    private CharacterController _characterController;
    private Combatant _combatant;
    private Animator _animator;
    private float _verticalVelocity;

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        _combatant = GetComponent<Combatant>();
        _animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        Vector2 input = Vector2.zero;
        if (keyboard.wKey.isPressed) input.y += 1f;
        if (keyboard.sKey.isPressed) input.y -= 1f;
        if (keyboard.dKey.isPressed) input.x += 1f;
        if (keyboard.aKey.isPressed) input.x -= 1f;
        input = Vector2.ClampMagnitude(input, 1f);

        Camera cameraToUse = Camera.main;
        ThirdPersonCameraController cameraController = cameraToUse != null
            ? cameraToUse.GetComponent<ThirdPersonCameraController>()
            : null;
        Vector3 forward = cameraController != null
            ? cameraController.PlanarForward
            : cameraToUse != null ? cameraToUse.transform.forward : transform.forward;
        forward.y = 0f;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        Vector3 moveDirection = forward * input.y + right * input.x;
        if (moveDirection.sqrMagnitude > 1f)
            moveDirection.Normalize();

        bool canAct = _combatant != null && _combatant.CanAct;
        if (canAct && keyboard.fKey.wasPressedThisFrame)
            _combatant.Parry.TryBegin();

        if (canAct && keyboard.qKey.wasPressedThisFrame)
        {
            Vector3 dodgeDirection = moveDirection.sqrMagnitude > 0.01f
                ? moveDirection
                : -transform.forward;
            _combatant.Dodge.TryBegin(dodgeDirection);
        }

        if (keyboard.hKey.wasPressedThisFrame && _combatant != null)
            _combatant.Combat.ToggleHitboxVisualization();

        Mouse mouse = Mouse.current;
        if (canAct && mouse != null && mouse.leftButton.wasPressedThisFrame)
            _combatant.Combat.TryAttack();

        if (_characterController.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = -2f;

        if (canAct && _characterController.isGrounded && keyboard.spaceKey.wasPressedThisFrame)
            _verticalVelocity = Mathf.Sqrt(Mathf.Max(0f, _combatant.Configuration.jumpForce) * -2f * gravity);

        _verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity;
        if (_combatant != null && _combatant.Dodge.IsDodging)
        {
            if (moveDirection.sqrMagnitude > 0.01f)
                _combatant.Dodge.SetDirection(moveDirection);

            float dodgeSpeed = _combatant.Configuration.dodgeDistance /
                               Mathf.Max(0.05f, _combatant.Configuration.dodgeDuration);
            velocity = _combatant.Dodge.Direction * dodgeSpeed;
        }
        else if (canAct)
        {
            bool sprinting = keyboard.leftShiftKey.isPressed;
            float speed = sprinting
                ? _combatant.Configuration.sprintSpeed
                : _combatant.Configuration.movementSpeed;
            velocity = moveDirection * speed;
        }
        else
        {
            velocity = Vector3.zero;
        }

        velocity.y = _verticalVelocity;
        _characterController.Move(velocity * Time.deltaTime);

        Vector3 facingDirection = _combatant != null && _combatant.Dodge.IsDodging &&
                                  moveDirection.sqrMagnitude > 0.01f
            ? _combatant.Dodge.Direction
            : forward;
        if (canAct && facingDirection.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(facingDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                _combatant.Configuration.rotationSpeed * Time.deltaTime);
        }

        if (_animator != null)
        {
            float planarSpeed = new Vector3(_characterController.velocity.x, 0f, _characterController.velocity.z).magnitude;
            bool running = keyboard.leftShiftKey.isPressed && input.sqrMagnitude > 0f;
            bool moving = planarSpeed > 0.1f;
            SetFloatIfPresent(_animator, "Speed", planarSpeed);
            SetBoolIfPresent(_animator, "Grounded", _characterController.isGrounded);
            SetBoolIfPresent(_animator, "Idle", !moving && _characterController.isGrounded);
            SetBoolIfPresent(_animator, "Walking", moving && !running);
            SetBoolIfPresent(_animator, "Running", moving && running);
            SetBoolIfPresent(_animator, "Jumping", !_characterController.isGrounded);
        }
    }

    private static void SetFloatIfPresent(Animator animator, string parameter, float value)
    {
        if (HasParameter(animator, parameter, AnimatorControllerParameterType.Float))
            animator.SetFloat(parameter, value);
    }

    private static void SetBoolIfPresent(Animator animator, string parameter, bool value)
    {
        if (HasParameter(animator, parameter, AnimatorControllerParameterType.Bool))
            animator.SetBool(parameter, value);
    }

    private static bool HasParameter(Animator animator, string parameter, AnimatorControllerParameterType type)
    {
        foreach (AnimatorControllerParameter item in animator.parameters)
        {
            if (item.name == parameter && item.type == type)
                return true;
        }
        return false;
    }
}
