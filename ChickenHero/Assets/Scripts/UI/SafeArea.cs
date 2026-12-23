using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private Rect applied;

    private void Update()
    {
        var safe = Screen.safeArea;
        if (safe == applied) return;
        applied = safe;
        var rect = (RectTransform)transform;
        var size = new Vector2(Screen.width, Screen.height);
        rect.anchorMin = safe.position / size;
        rect.anchorMax = (safe.position + safe.size) / size;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
