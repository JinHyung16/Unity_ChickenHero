using UnityEngine;
using UnityEngine.UI;

public class NavBar : MonoBehaviour
{
    public LabelButton[] tabs;

    private LayoutElement[] slots;
    private int shown = -1;

    private void Awake() => slots = System.Array.ConvertAll(tabs, tab => tab.GetComponent<LayoutElement>());

    public void Select(int index)
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            bool on = i == index;
            if (index != shown) tabs[i].Flat(!on);
            var slot = slots[i];
            slot.preferredWidth = Mathf.MoveTowards(slot.preferredWidth, on ? 290f : 197f, Time.unscaledDeltaTime * 900f);
            slot.preferredHeight = Mathf.MoveTowards(slot.preferredHeight, on ? 215f : 160f, Time.unscaledDeltaTime * 600f);
        }
        shown = index;
    }
}
