using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class PlayerCombat : MonoBehaviour
{
    [SerializeField] private bool showHitboxOnStart;
    [SerializeField, Min(0.1f)] private float comboResetTime = 1.2f;
    [SerializeField] private float[] comboDamageMultipliers = { 1f, 1.05f, 1.1f, 1.25f };
    [SerializeField, Min(0f)] private float finisherStunDuration = 0.3f;
    private Combatant _owner;
    private ClassConfiguration _configuration;
    private readonly HashSet<Combatant> _hitTargets = new HashSet<Combatant>();
    private Coroutine _attackRoutine;
    private Transform _hitboxVisual;
    private Material _hitboxMaterial;
    private PlayerSwordVisual _swordVisual;
    private PlayerKickVisual _kickVisual;
    private float _nextAttackAt;
    private float _bufferExpiresAt;
    private float _lastComboAttackAt = float.NegativeInfinity;
    private float _currentAttackDamage;
    private float _currentAttackStunDuration;
    private int _attackVersion;
    private int _nextComboStage = 1;
    private int _currentComboStage;
    private bool _bufferedAttack;

    public bool IsAttacking { get; private set; }
    public bool IsHitboxVisible => showHitboxOnStart;
    public int CurrentComboStage => _currentComboStage;
    public int NextComboStage => Time.time - _lastComboAttackAt > comboResetTime ? 1 : _nextComboStage;

    public void Initialize(Combatant owner, ClassConfiguration configuration)
    {
        _owner = owner;
        _configuration = configuration;
        _swordVisual = owner.GetComponent<PlayerSwordVisual>();
        _kickVisual = owner.GetComponent<PlayerKickVisual>();
        if (Application.isPlaying)
        {
            EnsureHitboxVisual();
            UpdateHitboxVisual();
        }
    }

    private void Update()
    {
        UpdateHitboxVisual();
        if (!_bufferedAttack)
            return;

        if (Time.time > _bufferExpiresAt || Time.time - _lastComboAttackAt > comboResetTime)
        {
            _bufferedAttack = false;
            return;
        }

        if (!IsAttacking && Time.time >= _nextAttackAt && _owner != null && _owner.CanAct &&
            !_owner.Parry.IsActive && !_owner.Dodge.IsDodging)
        {
            _bufferedAttack = false;
            StartAttack(1f, 1f);
        }
    }

    public void ToggleHitboxVisualization()
    {
        showHitboxOnStart = !showHitboxOnStart;
        UpdateHitboxVisual();
    }

    public bool TryAttack(float damageMultiplier = 1f, float cooldownMultiplier = 1f)
    {
        if (_owner == null || !_owner.CanAct || _owner.Parry.IsActive || _owner.Dodge.IsDodging)
            return false;

        if (IsAttacking || Time.time < _nextAttackAt)
        {
            if (_currentComboStage > 0 && Time.time - _lastComboAttackAt <= comboResetTime)
            {
                _bufferedAttack = true;
                _bufferExpiresAt = Mathf.Max(_bufferExpiresAt, _nextAttackAt + 0.2f);
            }
            return false;
        }

        StartAttack(damageMultiplier, cooldownMultiplier);
        return true;
    }

    private void StartAttack(float damageMultiplier, float cooldownMultiplier)
    {
        if (Time.time - _lastComboAttackAt > comboResetTime)
            _nextComboStage = 1;

        _currentComboStage = _nextComboStage;
        _nextComboStage = _currentComboStage == 4 ? 1 : _currentComboStage + 1;
        _lastComboAttackAt = Time.time;
        _nextAttackAt = Time.time + _configuration.attackCooldown * Mathf.Max(0.1f, cooldownMultiplier);
        float stageMultiplier = comboDamageMultipliers != null && comboDamageMultipliers.Length >= _currentComboStage
            ? Mathf.Max(0f, comboDamageMultipliers[_currentComboStage - 1])
            : 1f;
        _currentAttackDamage = _configuration.attackDamage * Mathf.Max(0f, damageMultiplier) * stageMultiplier;
        _currentAttackStunDuration = _currentComboStage == 4 ? finisherStunDuration : 0f;
        _hitTargets.Clear();
        _attackVersion++;
        _attackRoutine = StartCoroutine(AttackWindow(_attackVersion));
        if (_currentComboStage == 4)
        {
            if (_kickVisual != null)
                _kickVisual.BeginKick(_configuration.attackDuration);
        }
        else if (_swordVisual != null)
        {
            _swordVisual.BeginSwing(_configuration.attackDuration, _currentComboStage);
        }

        Animator animator = _owner.GetComponentInChildren<Animator>();
        string trigger = _currentComboStage == 4 ? "Kick" : "Slash" + _currentComboStage;
        if (animator != null && HasTrigger(animator, trigger))
            animator.SetTrigger(trigger);
        else if (animator != null && HasTrigger(animator, "Attack"))
            animator.SetTrigger("Attack");
        if (animator != null && HasParameter(animator, "ComboStage", AnimatorControllerParameterType.Int))
            animator.SetInteger("ComboStage", _currentComboStage);
    }

    public void CancelAttack()
    {
        _attackVersion++;
        if (_attackRoutine != null)
        {
            StopCoroutine(_attackRoutine);
            _attackRoutine = null;
        }
        if (_swordVisual != null)
            _swordVisual.CancelSwing();
        if (_kickVisual != null)
            _kickVisual.CancelKick();
        _bufferedAttack = false;
        _nextComboStage = 1;
        _currentComboStage = 0;
        _lastComboAttackAt = float.NegativeInfinity;
        IsAttacking = false;
        UpdateHitboxVisual();
    }

    private IEnumerator AttackWindow(int version)
    {
        IsAttacking = true;
        float finishAt = Time.time + _configuration.attackDuration;
        while (version == _attackVersion && Time.time < finishAt && _owner.CanAct)
        {
            ApplyHitbox();
            yield return null;
        }
        if (version == _attackVersion)
            IsAttacking = false;
        _attackRoutine = null;
    }

    private void ApplyHitbox()
    {
        float range = _currentComboStage == 4
            ? Mathf.Min(_configuration.attackRange, 1.8f)
            : _configuration.attackRange;
        float radius = _currentComboStage == 4 ? 0.72f : 0.6f;
        Vector3 start = _owner.transform.position + Vector3.up + _owner.transform.forward * 0.3f;
        Vector3 end = start + _owner.transform.forward * range;
        Collider[] hits = Physics.OverlapCapsule(start, end, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            Combatant target = hits[i].GetComponentInParent<Combatant>();
            if (target == null || target == _owner || !_hitTargets.Add(target))
                continue;

            Vector3 hitPoint = hits[i].ClosestPoint(start);
            CombatAttack attack = new CombatAttack(
                _owner,
                _currentAttackDamage,
                hitPoint,
                _owner.transform.forward,
                _currentAttackStunDuration);
            target.ReceiveAttack(attack);
        }
    }

    private void EnsureHitboxVisual()
    {
        if (_hitboxVisual != null || _owner == null || _configuration == null)
            return;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = "AttackHitboxVisualization";
        Collider visualCollider = visual.GetComponent<Collider>();
        if (visualCollider != null)
            Destroy(visualCollider);
        _hitboxVisual = visual.transform;
        _hitboxVisual.SetParent(_owner.transform, false);

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");
        if (shader == null)
            throw new System.InvalidOperationException("No supported shader was found for the hitbox visualization.");

        _hitboxMaterial = new Material(shader);
        Color color = new Color(1f, 0.12f, 0.08f, 0.3f);
        if (_hitboxMaterial.HasProperty("_BaseColor"))
            _hitboxMaterial.SetColor("_BaseColor", color);
        if (_hitboxMaterial.HasProperty("_Color"))
            _hitboxMaterial.SetColor("_Color", color);
        _hitboxMaterial.SetOverrideTag("RenderType", "Transparent");
        _hitboxMaterial.SetFloat("_Surface", 1f);
        _hitboxMaterial.SetFloat("_Blend", 0f);
        _hitboxMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        _hitboxMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        _hitboxMaterial.SetFloat("_ZWrite", 0f);
        _hitboxMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        _hitboxMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        visual.GetComponent<Renderer>().sharedMaterial = _hitboxMaterial;
    }

    private void UpdateHitboxVisual()
    {
        if (_hitboxVisual == null || _configuration == null || _owner == null)
            return;

        _hitboxVisual.gameObject.SetActive(showHitboxOnStart);
        if (!showHitboxOnStart)
            return;

        Vector3 forward = _owner.transform.forward;
        Vector3 start = _owner.transform.position + Vector3.up + forward * 0.3f;
        _hitboxVisual.position = start + forward * (_configuration.attackRange * 0.5f);
        _hitboxVisual.rotation = Quaternion.FromToRotation(Vector3.up, forward);
        _hitboxVisual.localScale = new Vector3(
            1.2f,
            (_configuration.attackRange + 1.2f) * 0.5f,
            1.2f);
    }

    private void OnDestroy()
    {
        if (_hitboxMaterial != null)
            Destroy(_hitboxMaterial);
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
