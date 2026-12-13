using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(PlayerHealth))]
public sealed class WorldHealthBar : MonoBehaviour
{
    [SerializeField] private Vector3 headOffset = new Vector3(0f, 1.35f, 0f);
    private PlayerHealth _health;
    private Canvas _canvas;
    private Slider _slider;
    private Image _fill;
    private Text _label;

    private void Awake()
    {
        _health = GetComponent<PlayerHealth>();
    }

    private void Start()
    {
        BuildCanvas();
        if (_health != null)
            _health.HealthChanged += UpdateHealth;

        Combatant combatant = GetComponent<Combatant>();
        if (combatant != null)
            combatant.EnsureInitialized();

        if (_health != null)
            UpdateHealth(_health);
    }

    private void LateUpdate()
    {
        if (_canvas == null)
            return;

        _canvas.transform.position = transform.position + headOffset;
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
            _canvas.transform.rotation = Quaternion.LookRotation(mainCamera.transform.position - _canvas.transform.position, Vector3.up);
    }

    private void OnDisable()
    {
        if (_health != null)
            _health.HealthChanged -= UpdateHealth;
    }

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject("WorldHealthBar", typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(transform, false);
        _canvas = canvasObject.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.WorldSpace;
        _canvas.sortingOrder = 20;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(180f, 48f);
        canvasRect.localScale = Vector3.one * 0.01f;

        GameObject textObject = new GameObject("NameAndHealth", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(canvasObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        SetRect(textRect, new Vector2(0f, 0.42f), Vector2.one, new Vector2(2f, 1f), new Vector2(-2f, -1f));
        textRect.localScale = new Vector3(-1f, 1f, 1f);
        _label = textObject.GetComponent<Text>();
        _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _label.fontSize = 16;
        _label.alignment = TextAnchor.MiddleCenter;
        _label.color = Color.white;
        _label.raycastTarget = false;

        GameObject sliderObject = new GameObject("Health", typeof(RectTransform), typeof(Slider));
        sliderObject.transform.SetParent(canvasObject.transform, false);
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        SetRect(sliderRect, new Vector2(0f, 0f), new Vector2(1f, 0.42f), new Vector2(8f, 3f), new Vector2(-8f, -3f));

        GameObject backgroundObject = new GameObject("Background", typeof(RectTransform), typeof(Image));
        backgroundObject.transform.SetParent(sliderObject.transform, false);
        SetRect(backgroundObject.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        backgroundObject.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.08f, 0.85f);

        GameObject fillAreaObject = new GameObject("FillArea", typeof(RectTransform));
        fillAreaObject.transform.SetParent(sliderObject.transform, false);
        SetRect(fillAreaObject.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));

        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(fillAreaObject.transform, false);
        SetRect(fillObject.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        _fill = fillObject.GetComponent<Image>();
        _fill.color = new Color(0.2f, 0.85f, 0.3f, 1f);

        _slider = sliderObject.GetComponent<Slider>();
        _slider.minValue = 0f;
        _slider.maxValue = 1f;
        _slider.value = 1f;
        _slider.interactable = false;
        _slider.fillRect = fillObject.GetComponent<RectTransform>();
        _slider.targetGraphic = _fill;
        _slider.direction = Slider.Direction.LeftToRight;
    }

    private void UpdateHealth(PlayerHealth health)
    {
        if (_slider == null || _fill == null || _label == null)
            return;

        float maximum = Mathf.Max(1f, health.MaximumHealth);
        float ratio = health.CurrentHealth / maximum;
        _slider.value = ratio;
        _fill.color = Color.Lerp(Color.red, new Color(0.2f, 0.85f, 0.3f), ratio);
        _label.text = health.IsDead
            ? gameObject.name + "  DEAD"
            : gameObject.name + "  " + Mathf.CeilToInt(health.CurrentHealth) + " / " + Mathf.CeilToInt(maximum);
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
