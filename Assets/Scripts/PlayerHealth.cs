using System;
using UnityEngine;

public sealed class PlayerHealth : MonoBehaviour
{
    [SerializeField] private float currentHealth;
    private ClassConfiguration _configuration;
    private Animator _animator;

    public float CurrentHealth => currentHealth;
    public float MaximumHealth => _configuration != null ? _configuration.maximumHealth : 0f;
    public bool IsDead { get; private set; }
    public event Action<PlayerHealth> HealthChanged;
    public event Action<PlayerHealth> Died;

    private void Awake()
    {
        _animator = GetComponentInChildren<Animator>();
    }

    public void Initialize(ClassConfiguration configuration)
    {
        if (configuration == null)
            throw new ArgumentNullException(nameof(configuration));

        _configuration = configuration;
        currentHealth = configuration.maximumHealth;
        IsDead = false;
        HealthChanged?.Invoke(this);
    }

    public bool ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitDirection, ParticleSystem damageEffect, ParticleSystem deathEffect)
    {
        if (IsDead || amount <= 0f)
            return false;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        CombatEffects.Play(damageEffect, new Color(0.9f, 0.12f, 0.08f), hitPoint, hitDirection);
        HealthChanged?.Invoke(this);

        if (_animator != null && HasTrigger(_animator, "Hit"))
            _animator.SetTrigger("Hit");

        if (currentHealth <= 0f)
        {
            IsDead = true;
            CombatEffects.Play(deathEffect, Color.gray, transform.position + Vector3.up, Vector3.up);
            if (_animator != null && HasTrigger(_animator, "Dead"))
                _animator.SetTrigger("Dead");
            Died?.Invoke(this);
        }

        return true;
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
