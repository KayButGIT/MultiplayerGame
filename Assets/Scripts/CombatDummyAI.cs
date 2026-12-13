using UnityEngine;

[RequireComponent(typeof(Combatant))]
public sealed class CombatDummyAI : MonoBehaviour
{
    [SerializeField] private bool attackTarget;
    [SerializeField, Range(0f, 1f)] private float attackDamageMultiplier = 0.25f;
    [SerializeField, Min(1f)] private float attackCooldownMultiplier = 1.5f;
    private Combatant _combatant;
    private Combatant _target;
    private float _nextDecisionAt;

    public bool AttackEnabled => attackTarget;

    public void SetAttackEnabled(bool enabled)
    {
        attackTarget = enabled;
    }

    public void SetTarget(Combatant target)
    {
        _target = target;
    }

    private void Awake()
    {
        _combatant = GetComponent<Combatant>();
    }

    private void Update()
    {
        if (_combatant != null)
            _combatant.EnsureInitialized();

        if (!attackTarget || _target == null || !_target.CanAct || !_combatant.CanAct || Time.time < _nextDecisionAt)
            return;

        Vector3 towardTarget = _target.transform.position - transform.position;
        towardTarget.y = 0f;
        float attackDistance = _combatant.Configuration.attackRange + 0.7f;
        if (towardTarget.sqrMagnitude > attackDistance * attackDistance)
            return;

        if (towardTarget.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(towardTarget.normalized, Vector3.up);

        if (_combatant.Combat.TryAttack(attackDamageMultiplier, attackCooldownMultiplier))
            _nextDecisionAt = Time.time + _combatant.Configuration.attackCooldown * attackCooldownMultiplier;
    }
}
