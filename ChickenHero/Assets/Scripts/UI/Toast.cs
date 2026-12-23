using TMPro;
using UnityEngine;

public class Toast : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private CanvasGroup group;

    private float left;

    public void Show(string text)
    {
        label.text = text;
        left = 1.6f;
        group.alpha = 1f;
        gameObject.SetActive(true);
    }

    private void Update()
    {
        left -= Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        group.alpha = Mathf.Clamp01(left / 0.3f);
        if (left <= 0f) gameObject.SetActive(false);
    }
}
