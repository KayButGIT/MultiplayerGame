using UnityEngine;

public sealed class ParrySystem : MonoBehaviour
{
    private Combatant _owner;
    private ClassConfiguration _configuration;
    private float _activeUntil;
    private float _cooldownUntil;

    public bool IsActive { get; private set; }
    public float CooldownRemaining => Mathf.Max(0f, _cooldownUntil - Time.time);

    public void Initialize(Combatant owner, ClassConfiguration configuration)
    {
        _owner = owner;
        _configuration = configuration;
        IsActive = false;
        _activeUntil = 0f;
        _cooldownUntil = 0f;
    }

    public bool TryBegin()
    {
        if (_owner == null || !_owner.CanAct || IsActive || Time.time < _cooldownUntil)
            return false;

        IsActive = true;
        _activeUntil = Time.time + _configuration.parryDuration;
        _owner.Combat.CancelAttack();
        PlayerSwordVisual sword = _owner.GetComponent<PlayerSwordVisual>();
        if (sword != null)
            sword.SetBlocking(true);
        Animator animator = _owner.GetComponentInChildren<Animator>();
        if (animator != null && HasTrigger(animator, "Parry"))
            animator.SetTrigger("Parry");
        return true;
    }

    public bool TryParry(CombatAttack attack)
    {
        if (!IsActive || Time.time > _activeUntil || attack == null)
            return false;

        Vector3 towardAttacker = attack.Attacker != null
            ? attack.Attacker.transform.position - _owner.transform.position
            : -attack.Direction;
        towardAttacker.y = 0f;
        if (towardAttacker.sqrMagnitude > 0.001f &&
            Vector3.Dot(_owner.transform.forward, towardAttacker.normalized) < 0f)
            return false;

        IsActive = false;
        _cooldownUntil = Time.time;
        EndBlockPose();
        return true;
    }

    private void Update()
    {
        if (IsActive && Time.time >= _activeUntil)
        {
            IsActive = false;
            _cooldownUntil = Time.time + _configuration.parryCooldown;
            EndBlockPose();
        }
    }

    private void EndBlockPose()
    {
        PlayerSwordVisual sword = _owner != null ? _owner.GetComponent<PlayerSwordVisual>() : null;
        if (sword != null)
            sword.SetBlocking(false);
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
