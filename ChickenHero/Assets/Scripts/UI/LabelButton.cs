using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class LabelButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Button button;
    [SerializeField] private Image plate;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Image icon;
    [SerializeField] private GameObject dot;

    [SerializeField] private Image frame, shine;
    [SerializeField] private Image pricePlate;
    [SerializeField] private TMP_Text price;
    [SerializeField] private bool pulse;

    private Color? tint;
    private bool flat;
    private float press, shownScale = 1f;
    private bool held;

    public event Action Clicked;

    public bool Blocked { get; set; }

    private void Awake() => button.onClick.AddListener(() => { if (!Blocked) Clicked?.Invoke(); });

    public void OnPointerDown(PointerEventData data) => held = button.interactable;
    public void OnPointerUp(PointerEventData data) => held = false;

    private void OnDisable() => held = false;

    private void Update()
    {
        press = Mathf.MoveTowards(press, held ? 1f : 0f, Time.unscaledDeltaTime * 12f);
        float beat = pulse && button.interactable ? Mathf.Sin(Time.unscaledTime * 4f) * 0.02f : 0f;
        float scale = 1f - press * 0.07f + beat;
        if (scale == shownScale) return;
        shownScale = scale;
        transform.localScale = Vector3.one * scale;
    }

    public void Price(string text, Color color)
    {
        price.text = text;
        pricePlate.color = color;
    }

    public void Flat(bool on)
    {
        flat = on;
        frame.enabled = shine.enabled = !on;
        label.enabled = !on;
        Paint();
    }

    public void Set(string text, bool enabled = true)
    {
        label.text = text;
        button.interactable = enabled;
        Paint();
    }

    public void Icon(Sprite sprite, Color? color = null)
    {
        icon.sprite = sprite;
        icon.color = color ?? Color.white;
    }

    public void Dot(bool on) => dot.SetActive(on);

    public void Tint(Color color)
    {
        tint = color;
        Paint();
    }

    private void Paint()
    {
        tint ??= plate.color;
        var color = button.interactable ? tint.Value : Color.Lerp(tint.Value, UiColor.Off, 0.85f);
        plate.color = flat ? Color.clear : color;
        frame.color = UiColor.Edge(color);
    }
}
