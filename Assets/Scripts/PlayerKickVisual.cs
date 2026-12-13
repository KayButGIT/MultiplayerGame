using System.Collections;
using UnityEngine;

public sealed class PlayerKickVisual : MonoBehaviour
{
    private Transform _legPivot;
    private Coroutine _kickRoutine;
    private Material _bootMaterial;
    private static readonly Vector3 RestPosition = new Vector3(0.25f, 0.48f, 0.02f);

    private void Awake()
    {
        BuildLeg();
    }

    public void BeginKick(float duration)
    {
        if (_legPivot == null)
            BuildLeg();
        if (_kickRoutine != null)
            StopCoroutine(_kickRoutine);
        _kickRoutine = StartCoroutine(Kick(duration));
    }

    public void CancelKick()
    {
        if (_kickRoutine != null)
        {
            StopCoroutine(_kickRoutine);
            _kickRoutine = null;
        }
        if (_legPivot != null)
        {
            _legPivot.localPosition = RestPosition;
            _legPivot.localRotation = Quaternion.identity;
        }
    }

    private void BuildLeg()
    {
        if (_legPivot != null)
            return;

        GameObject pivot = new GameObject("KickLeg");
        _legPivot = pivot.transform;
        _legPivot.SetParent(transform, false);
        _legPivot.localPosition = RestPosition;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
            throw new System.InvalidOperationException("No supported shader was found for the kick visual.");

        _bootMaterial = new Material(shader);
        Color bootColor = new Color(0.18f, 0.12f, 0.09f);
        if (_bootMaterial.HasProperty("_BaseColor"))
            _bootMaterial.SetColor("_BaseColor", bootColor);
        if (_bootMaterial.HasProperty("_Color"))
            _bootMaterial.SetColor("_Color", bootColor);

        CreatePart(PrimitiveType.Capsule, "LowerLeg", _legPivot, new Vector3(0f, -0.08f, 0f), new Vector3(0.18f, 0.3f, 0.18f));
        CreatePart(PrimitiveType.Cube, "Boot", _legPivot, new Vector3(0f, -0.24f, 0.2f), new Vector3(0.26f, 0.15f, 0.42f));
    }

    private IEnumerator Kick(float duration)
    {
        float kickDuration = Mathf.Max(0.2f, duration);
        float windupDuration = kickDuration * 0.25f;
        float extensionDuration = kickDuration * 0.4f;
        float recoveryDuration = kickDuration - windupDuration - extensionDuration;
        float elapsed = 0f;

        while (elapsed < windupDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / windupDuration));
            _legPivot.localPosition = RestPosition + Vector3.back * (0.18f * t);
            _legPivot.localRotation = Quaternion.Euler(-10f * t, 0f, -8f * t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < extensionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / extensionDuration));
            _legPivot.localPosition = RestPosition + Vector3.forward * (0.7f * t);
            _legPivot.localRotation = Quaternion.Euler(18f * t, 0f, 6f * (1f - t));
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < recoveryDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / recoveryDuration));
            _legPivot.localPosition = Vector3.Lerp(RestPosition + Vector3.forward * 0.7f, RestPosition, t);
            _legPivot.localRotation = Quaternion.Slerp(Quaternion.Euler(18f, 0f, 0f), Quaternion.identity, t);
            yield return null;
        }

        _legPivot.localPosition = RestPosition;
        _legPivot.localRotation = Quaternion.identity;
        _kickRoutine = null;
    }

    private void CreatePart(PrimitiveType type, string partName, Transform parent, Vector3 position, Vector3 scale)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Collider partCollider = part.GetComponent<Collider>();
        if (partCollider != null)
            Destroy(partCollider);
        part.GetComponent<Renderer>().sharedMaterial = _bootMaterial;
    }

    private void OnDestroy()
    {
        if (_bootMaterial != null)
            Destroy(_bootMaterial);
    }
}
