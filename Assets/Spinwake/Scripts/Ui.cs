using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class Ui
{
    public static readonly Color Ink = new(0.13f, 0.11f, 0.24f), Coral = new(1f, 0.42f, 0.42f), Sun = new(1f, 0.82f, 0.4f),
        Teal = new(0.18f, 0.77f, 0.71f), Cream = new(1f, 0.97f, 0.9f);

    public readonly RectTransform Root;
    readonly Font display, body;
    readonly Sprite rounded;

    public Ui(string name, int order)
    {
        display = Resources.Load<Font>("Fonts/LilitaOne-Regular");
        body = Resources.Load<Font>("Fonts/Nunito-Bold");
        var tex = Resources.Load<Texture2D>("UI/rounded");
        rounded = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));

        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Root = (RectTransform)go.transform;
    }

    public static RectTransform Place(GameObject go, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public RectTransform Panel(Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        var image = go.GetComponent<Image>();
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return Place(go, parent, anchor, position, size);
    }

    public RectTransform Group(Transform parent)
    {
        var go = new GameObject("Group", typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    public Text Label(Transform parent, string text, int size, Vector2 anchor, Vector2 position, Color color, bool title = false, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(Shadow));
        Place(go, parent, anchor, position, new Vector2(1400f, size * 1.4f));
        var label = go.GetComponent<Text>();
        label.text = text;
        label.font = title ? display : body;
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        var shadow = go.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, title ? 0.35f : 0.2f);
        shadow.effectDistance = title ? new Vector2(0f, -5f) : new Vector2(0f, -2f);
        return label;
    }

    public UnityEngine.UI.Button MakeButton(Transform parent, string text, Vector2 anchor, Vector2 position, Color color, UnityAction action, float width = 380f)
    {
        var rect = Panel(parent, anchor, position, new Vector2(width, 84f), Color.white);
        rect.name = text;
        var image = rect.GetComponent<Image>();
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        var colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.35f);
        colors.selectedColor = Color.Lerp(color, Color.white, 0.35f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.15f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(Sfx.Click);
        button.onClick.AddListener(action);
        rect.gameObject.AddComponent<ButtonBounce>();
        var label = Label(rect, text, 40, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Color.white, true);
        label.rectTransform.sizeDelta = new Vector2(width, 84f);
        return button;
    }
}

public class ButtonBounce : MonoBehaviour, UnityEngine.EventSystems.ISelectHandler, UnityEngine.EventSystems.IDeselectHandler,
    UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
{
    float target = 1f;

    void OnEnable()
    {
        target = 1f;
        transform.localScale = Vector3.one;
    }

    void Update() => transform.localScale = Vector3.one * Mathf.Lerp(transform.localScale.x, target, Time.unscaledDeltaTime * 14f);
    public void OnSelect(UnityEngine.EventSystems.BaseEventData e) => target = 1.07f;
    public void OnDeselect(UnityEngine.EventSystems.BaseEventData e) => target = 1f;
    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => target = 1.07f;
    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => target = 1f;
}
