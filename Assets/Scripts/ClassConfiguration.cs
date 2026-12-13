using UnityEngine;

[CreateAssetMenu(fileName = "ClassConfiguration", menuName = "Combat/Class Configuration")]
public sealed class ClassConfiguration : ScriptableObject
{
    [Header("Class")]
    public string className = "Class";
    [Min(1f)] public float maximumHealth = 100f;

    [Header("Movement")]
    [Min(0f)] public float movementSpeed = 5f;
    [Min(0f)] public float sprintSpeed = 8f;
    [Min(0f)] public float rotationSpeed = 720f;
    [Min(0f)] public float jumpForce = 1.5f;

    [Header("Attack")]
    [Min(0f)] public float attackDamage = 20f;
    [Min(0f)] public float attackCooldown = 0.7f;
    [Min(0.1f)] public float attackRange = 2.2f;
    [Min(0.01f)] public float attackDuration = 0.28f;

    [Header("Parry")]
    [Min(0.01f)] public float parryDuration = 0.25f;
    [Min(0f)] public float parryCooldown = 1.5f;

    [Header("Dodge")]
    [Min(0.01f)] public float dodgeDuration = 0.4f;
    [Min(0f)] public float dodgeCooldown = 1.2f;
    [Min(0f)] public float dodgeDistance = 3.2f;

    [Header("Stun")]
    [Min(0f)] public float stunDuration = 1f;

    [Header("Optional Effects")]
    public ParticleSystem swordHitEffect;
    public ParticleSystem successfulParryEffect;
    public ParticleSystem successfulDodgeEffect;
    public ParticleSystem damageEffect;
    public ParticleSystem deathEffect;
}
