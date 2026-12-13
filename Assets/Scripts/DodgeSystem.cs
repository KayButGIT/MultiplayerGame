using UnityEngine;

public sealed class DodgeSystem : MonoBehaviour
{
    private Combatant _owner;
    private ClassConfiguration _configuration;
    private float _activeUntil;
    private float _cooldownUntil;
    private Renderer[] _renderers;
    private bool[] _rendererStates;
    private bool _effectPlayed;

    public bool IsDodging { get; private set; }
    public Vector3 Direction { get; private set; }
    public float CooldownRemaining => Mathf.Max(0f, _cooldownUntil - Time.time);

    public void Initialize(Combatant owner, ClassConfiguration configuration)
    {
        _owner = owner;
        _configuration = configuration;
        _renderers = owner.GetComponentsInChildren<Renderer>(true);
        _rendererStates = new bool[_renderers.Length];
        IsDodging = false;
        _activeUntil = 0f;
        _cooldownUntil = 0f;
    }

    public bool TryBegin(Vector3 direction)
    {
        if (_owner == null || !_owner.CanAct || IsDodging || Time.time < _cooldownUntil)
            return false;

        _owner.Combat.CancelAttack();
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
            direction = -_owner.transform.forward;
        Direction = direction.normalized;
        IsDodging = true;
        _effectPlayed = false;
        _activeUntil = Time.time + _configuration.dodgeDuration;
        _cooldownUntil = _activeUntil + _configuration.dodgeCooldown;

        for (int i = 0; i < _renderers.Length; i++)
        {
            _rendererStates[i] = _renderers[i] != null && _renderers[i].enabled;
            if (_renderers[i] != null)
                _renderers[i].enabled = false;
        }

        Animator animator = _owner.GetComponentInChildren<Animator>();
        if (animator != null && HasTrigger(animator, "Dodge"))
            animator.SetTrigger("Dodge");
        return true;
    }

    public void SetDirection(Vector3 direction)
    {
        direction.y = 0f;
        if (IsDodging && direction.sqrMagnitude > 0.001f)
            Direction = direction.normalized;
    }

    public bool TryAvoidAttack(CombatAttack attack)
    {
        if (!IsDodging || Time.time > _activeUntil)
            return false;

        if (!_effectPlayed)
        {
            _effectPlayed = true;
            CombatEffects.Play(
                _configuration.successfulDodgeEffect,
                new Color(0.75f, 0.9f, 1f),
                _owner.transform.position + Vector3.up,
                Direction);
        }
        return true;
    }

    private void Update()
    {
        if (!IsDodging || Time.time < _activeUntil)
            return;

        IsDodging = false;
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null)
                _renderers[i].enabled = _rendererStates[i];
        }
    }

    private static bool HasTrigger(Animator animator, string parameter)
    {
        foreach (AnimatorControllerParameter item in animator.parameters)
        {
            if (item.name == parameter && item.type == AnimatorControllerParameterType.Trigger)
                return true;
        }
        return false;
    }
}
