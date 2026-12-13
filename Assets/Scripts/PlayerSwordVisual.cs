using System.Collections;
using UnityEngine;

public sealed class PlayerSwordVisual : MonoBehaviour
{
    private Transform _pivot;
    private Coroutine _swingRoutine;
    private Material _bladeMaterial;
    private Material _handleMaterial;
    private static readonly Quaternion RestRotation = Quaternion.Euler(-10f, 10f, 0f);
    private static readonly Quaternion WindupRotation = Quaternion.Euler(-18f, -65f, 18f);
    private static readonly Quaternion StrikeRotation = Quaternion.Euler(8f, 65f, -12f);
    private static readonly Quaternion BlockRotation = Quaternion.Euler(-58f, -8f, -20f);
    private static readonly Vector3 RestPosition = new Vector3(0.42f, 1.08f, 0.12f);

    private void Awake()
    {
        BuildSword();
    }

    public void BeginSwing(float duration)
    {
        BeginSwing(duration, 1);
    }

    public void BeginSwing(float duration, int comboStage)
    {
        if (_pivot == null)
            BuildSword();
        if (_swingRoutine != null)
            StopCoroutine(_swingRoutine);

        Quaternion windup = WindupRotation;
        Quaternion strike = StrikeRotation;
        if (comboStage == 2)
        {
            windup = Quaternion.Euler(-12f, 68f, -18f);
            strike = Quaternion.Euler(12f, -72f, 20f);
        }
        else if (comboStage == 3)
        {
            windup = Quaternion.Euler(-72f, 8f, 24f);
            strike = Quaternion.Euler(62f, -8f, -20f);
        }
        _swingRoutine = StartCoroutine(Swing(duration, windup, strike));
    }

    public void CancelSwing()
    {
        if (_swingRoutine != null)
        {
            StopCoroutine(_swingRoutine);
            _swingRoutine = null;
        }
        if (_pivot != null)
        {
            _pivot.localRotation = RestRotation;
            _pivot.localPosition = RestPosition;
        }
    }

    public void SetBlocking(bool blocking)
    {
        if (_pivot == null)
            BuildSword();
        if (_swingRoutine != null)
            StopCoroutine(_swingRoutine);
        _swingRoutine = StartCoroutine(BlendPose(blocking ? BlockRotation : RestRotation, 0.1f));
    }

    private void BuildSword()
    {
        if (_pivot != null)
            return;

        GameObject pivot = new GameObject("PrimitiveSword");
        _pivot = pivot.transform;
        _pivot.SetParent(transform, false);
        _pivot.localPosition = RestPosition;
        _pivot.localRotation = RestRotation;

        _bladeMaterial = CreateMaterial("Universal Render Pipeline/Lit", new Color(0.72f, 0.78f, 0.83f), 0.7f);
        _handleMaterial = CreateMaterial("Universal Render Pipeline/Lit", new Color(0.24f, 0.11f, 0.045f), 0.05f);

        CreatePart(PrimitiveType.Cube, "Blade", _pivot, new Vector3(0f, 0.04f, 0.58f), Quaternion.identity, new Vector3(0.09f, 0.08f, 1.05f), _bladeMaterial);
        CreatePart(PrimitiveType.Cube, "Crossguard", _pivot, new Vector3(0f, 0f, 0.08f), Quaternion.identity, new Vector3(0.38f, 0.07f, 0.12f), _bladeMaterial);
        CreatePart(PrimitiveType.Cylinder, "Grip", _pivot, new Vector3(0f, -0.17f, -0.04f), Quaternion.identity, new Vector3(0.075f, 0.17f, 0.075f), _handleMaterial);
        CreatePart(PrimitiveType.Sphere, "Pommel", _pivot, new Vector3(0f, -0.35f, -0.04f), Quaternion.identity, new Vector3(0.13f, 0.13f, 0.13f), _bladeMaterial);
    }

    private IEnumerator Swing(float duration, Quaternion windup, Quaternion strike)
    {
        float swingDuration = Mathf.Max(0.2f, duration);
        float windupDuration = swingDuration * 0.2f;
        float strikeDuration = swingDuration * 0.55f;
        float recoveryDuration = swingDuration - windupDuration - strikeDuration;
        Vector3 restPosition = RestPosition;
        float elapsed = 0f;
        while (elapsed < windupDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / windupDuration));
            _pivot.localRotation = Quaternion.Slerp(RestRotation, windup, t);
            _pivot.localPosition = restPosition + Vector3.back * (0.08f * t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < strikeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / strikeDuration));
            _pivot.localRotation = Quaternion.Slerp(windup, strike, t);
            _pivot.localPosition = restPosition + Vector3.forward * (0.18f * t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < recoveryDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / recoveryDuration));
            _pivot.localRotation = Quaternion.Slerp(strike, RestRotation, t);
            _pivot.localPosition = Vector3.Lerp(restPosition + Vector3.forward * 0.18f, restPosition, t);
            yield return null;
        }

        _pivot.localRotation = RestRotation;
        _pivot.localPosition = restPosition;
        _swingRoutine = null;
    }

    private IEnumerator BlendPose(Quaternion target, float duration)
    {
        Quaternion start = _pivot.localRotation;
        Vector3 startPosition = _pivot.localPosition;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            _pivot.localRotation = Quaternion.Slerp(start, target, t);
            _pivot.localPosition = Vector3.Lerp(startPosition, RestPosition, t);
            yield return null;
        }

        _pivot.localRotation = target;
        _pivot.localPosition = RestPosition;
        _swingRoutine = null;
    }

    private static void CreatePart(
        PrimitiveType type,
        string partName,
        Transform parent,
        Vector3 position,
        Quaternion rotation,
        Vector3 scale,
        Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = rotation;
        part.transform.localScale = scale;
        Collider partCollider = part.GetComponent<Collider>();
        if (partCollider != null)
            Destroy(partCollider);
        part.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static Material CreateMaterial(string preferredShader, Color color, float metallic)
    {
        Shader shader = Shader.Find(preferredShader);
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
            throw new System.InvalidOperationException("No supported shader was found for the primitive sword.");

        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.55f);
        return material;
    }

    private void OnDestroy()
    {
        if (_bladeMaterial != null)
            Destroy(_bladeMaterial);
        if (_handleMaterial != null)
            Destroy(_handleMaterial);
    }
}
