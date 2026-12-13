using UnityEngine;

[RequireComponent(typeof(PlayerHealth))]
[RequireComponent(typeof(ParrySystem))]
[RequireComponent(typeof(DodgeSystem))]
[RequireComponent(typeof(PlayerCombat))]
public sealed class Combatant : MonoBehaviour
{
    private PlayerHealth _health;
    private ParrySystem _parry;
    private DodgeSystem _dodge;
    private PlayerCombat _combat;
    private Animator _animator;
    private float _stunnedUntil;
    private bool _initialized;
    [SerializeField] private ClassConfiguration configuration;

    public ClassConfiguration Configuration => configuration;
    public PlayerHealth Health => _health;
    public ParrySystem Parry => _parry;
    public DodgeSystem Dodge => _dodge;
    public PlayerCombat Combat => _combat;
    public bool IsStunned => Time.time < _stunnedUntil;
    public bool CanAct => Configuration != null && _health != null && !_health.IsDead && !IsStunned;

    private void Awake()
    {
        CacheComponents();
        if (configuration != null)
            Initialize(configuration);
    }

    private void Start()
    {
        EnsureInitialized();
    }

    public void EnsureInitialized()
    {
        if (!_initialized && configuration != null)
            Initialize(configuration);
    }

    public void Initialize(ClassConfiguration configuration)
    {
        if (configuration == null)
            throw new System.ArgumentNullException(nameof(configuration));

        this.configuration = configuration;
        CacheComponents();
        _health.Initialize(configuration);
        _parry.Initialize(this, configuration);
        _dodge.Initialize(this, configuration);
        _combat.Initialize(this, configuration);
        _initialized = Application.isPlaying;
    }

    public CombatAttackResult ReceiveAttack(CombatAttack attack)
    {
        if (attack == null || _health == null || _health.IsDead)
            return CombatAttackResult.Ignored;

        if (_dodge.TryAvoidAttack(attack))
            return CombatAttackResult.Dodged;

        if (_parry.TryParry(attack))
        {
            CombatEffects.Play(
                Configuration.successfulParryEffect,
                new Color(0.35f, 0.8f, 1f),
                attack.HitPoint,
                attack.Direction);

            if (attack.Attacker != null)
            {
                attack.Attacker.Interrupt();
                attack.Attacker.ApplyStun(attack.Attacker.Configuration != null
                    ? attack.Attacker.Configuration.stunDuration
                    : Configuration.stunDuration);
            }
            return CombatAttackResult.Parried;
        }

        ParticleSystem hitEffect = attack.Attacker != null && attack.Attacker.Configuration != null
            ? attack.Attacker.Configuration.swordHitEffect
            : null;
        bool applied = _health.ApplyDamage(
            attack.Damage,
            attack.HitPoint,
            attack.Direction,
            hitEffect != null ? hitEffect : Configuration.damageEffect,
            Configuration.deathEffect);
        if (applied && attack.StunDuration > 0f)
            ApplyStun(attack.StunDuration);
        return applied ? CombatAttackResult.Damaged : CombatAttackResult.Ignored;
    }

    public void ApplyStun(float duration)
    {
        if (_health == null || _health.IsDead || duration <= 0f)
            return;

        _stunnedUntil = Mathf.Max(_stunnedUntil, Time.time + duration);
        Interrupt();
        if (_animator != null && HasTrigger(_animator, "Stunned"))
            _animator.SetTrigger("Stunned");
    }

    public void Interrupt()
    {
        if (_combat != null)
            _combat.CancelAttack();
    }

    private void CacheComponents()
    {
        _health = GetComponent<PlayerHealth>();
        _parry = GetComponent<ParrySystem>();
        _dodge = GetComponent<DodgeSystem>();
        _combat = GetComponent<PlayerCombat>();
        _animator = GetComponentInChildren<Animator>();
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
