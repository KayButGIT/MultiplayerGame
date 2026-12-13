using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class CombatUIManager : MonoBehaviour
{
    private GameObject _selectionPanel;
    private GameObject _hudPanel;
    private Text _countdownText;
    private Text _healthText;
    private Text _parryText;
    private Text _dodgeText;
    private Text _hitboxText;
    private Text _comboText;
    private Slider _healthSlider;
    private Button[] _classButtons = new Button[4];
    private Combatant _player;

    private void Awake()
    {
        BuildCanvas();
    }

    public void ShowClassSelection(Action<int> onSelected)
    {
        _selectionPanel.SetActive(true);
        _hudPanel.SetActive(false);
        for (int i = 0; i < _classButtons.Length; i++)
        {
            int classIndex = i;
            _classButtons[i].onClick.RemoveAllListeners();
            _classButtons[i].onClick.AddListener(() => onSelected(classIndex));
            _classButtons[i].interactable = true;
        }
        _countdownText.text = string.Empty;
    }

    public void LockClassSelection()
    {
        for (int i = 0; i < _classButtons.Length; i++)
            _classButtons[i].interactable = false;
    }

    public void SetCountdown(int secondsRemaining)
    {
        _countdownText.text = secondsRemaining > 0 ? secondsRemaining.ToString() : "FIGHT!";
    }

    public void ShowPlayerHud(Combatant player)
    {
        if (_player != null && _player.Health != null)
            _player.Health.HealthChanged -= UpdateHealth;

        _player = player;
        _player.Health.HealthChanged += UpdateHealth;
        _selectionPanel.SetActive(false);
        _hudPanel.SetActive(true);
        UpdateHealth(_player.Health);
    }

    private void Update()
    {
        if (_player == null || _player.Configuration == null)
            return;

        float parryRemaining = _player.Parry.CooldownRemaining;
        float dodgeRemaining = _player.Dodge.CooldownRemaining;
        _parryText.text = _player.Parry.IsActive
            ? "Parry: Active"
            : parryRemaining > 0f ? "Parry: " + parryRemaining.ToString("0.0") + "s" : "Parry: Ready";
        _dodgeText.text = _player.Dodge.IsDodging
            ? "Dodge: Active"
            : dodgeRemaining > 0f ? "Dodge: " + dodgeRemaining.ToString("0.0") + "s" : "Dodge: Ready";
        _hitboxText.text = _player.Combat.IsHitboxVisible ? "H: Hitbox ON" : "H: Hitbox OFF";
        int comboStage = _player.Combat.IsAttacking
            ? _player.Combat.CurrentComboStage
            : _player.Combat.NextComboStage;
        string comboMove = comboStage == 4 ? "Kick" : "Slash " + comboStage;
        _comboText.text = (_player.Combat.IsAttacking ? "Combo: " : "Next: ") + comboMove;
    }

    private void UpdateHealth(PlayerHealth health)
    {
        float max = Mathf.Max(1f, health.MaximumHealth);
        _healthSlider.value = health.CurrentHealth / max;
        _healthText.text = health.IsDead
            ? "Health: DEAD"
            : "Health: " + Mathf.CeilToInt(health.CurrentHealth) + " / " + Mathf.CeilToInt(max);
    }

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject("CombatPrototypeUI");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        _selectionPanel = CreatePanel("ClassSelection", canvasObject.transform, new Color(0.03f, 0.04f, 0.06f, 0.86f));
        SetRect(_selectionPanel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 310f));
        Text title = CreateText("Title", _selectionPanel.transform, "Choose a Class", 36, TextAnchor.MiddleCenter);
        SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-350f, -72f), new Vector2(350f, -12f));
        _countdownText = CreateText("Countdown", _selectionPanel.transform, string.Empty, 48, TextAnchor.MiddleCenter);
        SetRect(_countdownText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-100f, 30f), new Vector2(100f, 100f));

        for (int i = 0; i < _classButtons.Length; i++)
        {
            Button button = CreateButton(_selectionPanel.transform, "Class " + (i + 1));
            SetRect(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-410f + i * 210f, -95f), new Vector2(-230f + i * 210f, -35f));
            _classButtons[i] = button;
        }

        _hudPanel = new GameObject("CombatHud");
        _hudPanel.transform.SetParent(canvasObject.transform, false);
        RectTransform hudRect = _hudPanel.AddComponent<RectTransform>();
        SetRect(hudRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        _hudPanel.AddComponent<CanvasGroup>().blocksRaycasts = false;

        _healthText = CreateText("HealthText", _hudPanel.transform, "Health", 24, TextAnchor.MiddleLeft);
        SetRect(_healthText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -92f), new Vector2(390f, -48f));
        _healthSlider = CreateSlider(_hudPanel.transform);
        SetRect(_healthSlider.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -132f), new Vector2(360f, -105f));
        _parryText = CreateText("ParryCooldown", _hudPanel.transform, "Parry: Ready", 21, TextAnchor.MiddleLeft);
        SetRect(_parryText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -172f), new Vector2(250f, -138f));
        _dodgeText = CreateText("DodgeCooldown", _hudPanel.transform, "Dodge: Ready", 21, TextAnchor.MiddleLeft);
        SetRect(_dodgeText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -210f), new Vector2(250f, -176f));
        _hitboxText = CreateText("HitboxToggle", _hudPanel.transform, "H: Hitbox OFF", 21, TextAnchor.MiddleLeft);
        SetRect(_hitboxText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -248f), new Vector2(250f, -214f));
        _comboText = CreateText("ComboStage", _hudPanel.transform, "Next: Slash 1", 21, TextAnchor.MiddleLeft);
        SetRect(_comboText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -286f), new Vector2(250f, -252f));
        _hudPanel.SetActive(false);
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    private static Text CreateText(string name, Transform parent, string value, int size, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        Text text = textObject.GetComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(Transform parent, string label)
    {
        GameObject buttonObject = new GameObject(label.Replace(" ", string.Empty), typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.42f, 0.28f, 0.16f, 1f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        Text text = CreateText("Label", buttonObject.transform, label, 22, TextAnchor.MiddleCenter);
        SetRect(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return button;
    }

    private static Slider CreateSlider(Transform parent)
    {
        GameObject sliderObject = new GameObject("HealthBar", typeof(RectTransform), typeof(Slider));
        sliderObject.transform.SetParent(parent, false);
        GameObject background = new GameObject("Background", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(sliderObject.transform, false);
        SetRect(background.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        background.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.12f, 0.9f);

        GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);
        SetRect(fillArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(fillArea.transform, false);
        SetRect(fill.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image fillImage = fill.GetComponent<Image>();
        fillImage.color = new Color(0.24f, 0.78f, 0.32f, 1f);

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.interactable = false;
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.targetGraphic = fillImage;
        slider.direction = Slider.Direction.LeftToRight;
        return slider;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
