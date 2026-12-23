using System;
using TMPro;
using UnityEngine;

public class ChoicePopup : MonoBehaviour
{
    [SerializeField] private TMP_Text title, message;
    [SerializeField] private LabelButton[] buttons;
    [SerializeField] private LabelButton close;

    private Action[] actions;
    private Action onClose;
    private float opened;
    private bool settled;

    public LabelButton Button(int index) => buttons[index];

    private void Awake()
    {
        close.Clicked += () => onClose();
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            buttons[i].Clicked += () => actions[index]();
        }
    }

    private void Update()
    {
        if (settled) return;
        float t = Mathf.Clamp01((Time.unscaledTime - opened) / 0.3f);
        var panel = transform.Find("Panel");
        panel.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.08f - (1f - t) * (1f - t) * 0.3f);
        foreach (var button in buttons) button.Blocked = t < 1f;
        settled = t >= 1f;
    }

    public void Show(string heading, string body, params (string label, Action action)[] choices)
    {
        gameObject.SetActive(true);
        opened = Time.unscaledTime;
        settled = false;
        Update();
        title.text = heading;
        message.text = body;
        message.gameObject.SetActive(body.Length > 0);
        int count = choices.Length;
        onClose = count > 0 && choices[count - 1].label == "닫기" ? choices[--count].action : null;
        close.gameObject.SetActive(onClose != null);
        actions = new Action[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            bool used = i < count;
            buttons[i].gameObject.SetActive(used);
            if (!used) continue;
            actions[i] = choices[i].action;
            buttons[i].Set(choices[i].label);
            buttons[i].Tint(choices[i].label.Contains("\"ad\"") ? UiColor.Ad : i == 0 ? UiColor.Spend : UiColor.Neutral);
        }
    }
}
