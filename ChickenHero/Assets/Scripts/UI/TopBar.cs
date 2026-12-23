using TMPro;
using UnityEngine;

public class TopBar : MonoBehaviour
{
    public TMP_Text gold, stamina;
    public LabelButton plus, mail, settings;

    private float shown = -1f;
    private int written = -1;

    public void Gold(int value)
    {
        if (written == value) return;
        if (shown < 0f) shown = value;
        shown = Mathf.MoveTowards(shown, value, Mathf.Max(60f, Mathf.Abs(value - shown) * 6f) * Time.unscaledDeltaTime);
        written = Mathf.RoundToInt(shown);
        gold.text = written.ToString("N0");
    }
}
