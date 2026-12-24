using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleHud : MonoBehaviour
{
    public TMP_Text info;
    public RectTransform plate;
    public GameObject bossBar;
    public Image bossFill;
    public LabelButton pause;
    public Image[] skills, covers;
    [SerializeField] private TMP_Text hearts;

    private int shownLeft = -1, shownTotal;
    private float pop;

    public void Hearts(int left, int total)
    {
        if (left == shownLeft && total == shownTotal) return;
        if (total == shownTotal) pop = 1f;
        shownLeft = left;
        shownTotal = total;
        var line = new System.Text.StringBuilder();
        for (int i = 0; i < total; i++) line.Append(i < left ? "<sprite name=\"gear_heart\">" : "<sprite name=\"gear_heart\" color=#1D1A33>");
        hearts.text = line.ToString();
    }

    private void OnEnable() => shownTotal = 0;

    private void Update()
    {
        if (pop <= 0f) return;
        pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 2.5f);
        hearts.transform.localScale = Vector3.one * (1f + pop * 0.45f);
        hearts.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(pop * 25f) * pop * 5f);
    }
}
