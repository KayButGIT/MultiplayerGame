using UnityEngine;

public enum CombatAttackResult
{
    Ignored,
    Damaged,
    Parried,
    Dodged
}

public sealed class CombatAttack
{
    public Combatant Attacker { get; private set; }
    public float Damage { get; private set; }
    public Vector3 HitPoint { get; private set; }
    public Vector3 Direction { get; private set; }
    public float StunDuration { get; private set; }

    public CombatAttack(Combatant attacker, float damage, Vector3 hitPoint, Vector3 direction, float stunDuration = 0f)
    {
        Attacker = attacker;
        Damage = damage;
        HitPoint = hitPoint;
        Direction = direction;
        StunDuration = Mathf.Max(0f, stunDuration);
    }
}
