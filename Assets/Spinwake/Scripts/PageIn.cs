using UnityEngine;

/// Brings a page in: it fades and rises a little, also while the game is stopped.
[RequireComponent(typeof(CanvasGroup))]
public class PageIn : MonoBehaviour
{
    const float Seconds = 0.16f;
    CanvasGroup all;
    float t = 1f;

    public bool Fresh { set { t = value ? 0f : 1f; Show(); } }

    void Awake() => all = GetComponent<CanvasGroup>();
    void Update()
    {
        if (t >= 1f) { enabled = false; return; }
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / Seconds);
        Show();
    }

    void Show()
    {
        float k = 1f - (1f - t) * (1f - t);
        all.alpha = k;
        ((RectTransform)transform).anchoredPosition = new Vector2(0f, -28f * (1f - k));
    }
}
