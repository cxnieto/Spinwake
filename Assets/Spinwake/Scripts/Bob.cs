using UnityEngine;

public class Bob : MonoBehaviour
{
    Vector2 start;

    void Start() => start = ((RectTransform)transform).anchoredPosition;

    void Update()
    {
        ((RectTransform)transform).anchoredPosition = start + Vector2.up * Mathf.Sin(Time.unscaledTime * 1.6f) * 10f;
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 1.1f) * 1.5f);
    }
}
