using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Ui
{
    public static readonly Color Ink = new(0.106f, 0.118f, 0.165f), Paper = new(0.965f, 0.969f, 0.976f), Red = new(1f, 0.231f, 0.188f),
        Gold = new(1f, 0.702f, 0f), Cyan = new(0.07f, 0.76f, 0.91f), Green = new(0.11f, 0.75f, 0.43f), Dim = new(0.106f, 0.118f, 0.165f, 0.6f);

    public readonly RectTransform Root;
    public readonly Font Title, Condensed, Body;

    public Ui(string name, int order)
    {
        Title = Resources.Load<Font>("Fonts/BarlowCondensed-ExtraBoldItalic");
        Condensed = Resources.Load<Font>("Fonts/BarlowCondensed-SemiBold");
        Body = Resources.Load<Font>("Fonts/Barlow-SemiBold");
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

    public static Sprite Sprite(string name) => Resources.Load<Sprite>("UI/" + name);
    static readonly System.Collections.Generic.Dictionary<Texture2D, Sprite> cut = new();
    public static Sprite Of(Texture2D t) => cut.TryGetValue(t, out var s) && s ? s : cut[t] = UnityEngine.Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));

    public static RectTransform Place(GameObject go, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public Image Image(Transform parent, string sprite, Vector2 anchor, Vector2 position, Vector2 size, Color? color = null)
    {
        var go = new GameObject(sprite, typeof(RectTransform), typeof(Image));
        var image = go.GetComponent<Image>();
        image.sprite = Sprite(sprite);
        image.type = image.sprite && image.sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
        image.preserveAspect = image.type == UnityEngine.UI.Image.Type.Simple && sprite != "white";
        image.color = color ?? Color.white;
        image.raycastTarget = false;
        Place(go, parent, anchor, position, size);
        return image;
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

    public Text Label(Transform parent, string text, int size, Vector2 anchor, Vector2 position, Color color, Font font = null,
        TextAnchor align = TextAnchor.MiddleCenter, float width = 1400f)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        Place(go, parent, anchor, position, new Vector2(width, size * 1.3f));
        var label = go.GetComponent<Text>();
        label.text = L.T(text);
        label.font = font ? font : Body;
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        return label;
    }

    /// One line that shrinks when the words are longer in the other language.
    public Text Fit(Transform parent, string text, int size, Vector2 anchor, Vector2 position, Color color, float width, Font font = null, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var label = Label(parent, text, size, anchor, position, color, font, align, width);
        label.resizeTextForBestFit = true;
        (label.resizeTextMaxSize, label.resizeTextMinSize) = (size, 14);
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        return label;
    }

    public Text Lines(Transform parent, string text, int size, Vector2 anchor, Vector2 position, Color color, Vector2 box, TextAnchor align = TextAnchor.UpperLeft, Font font = null)
    {
        var label = Fit(parent, text, size, anchor, position, color, box.x, font, align);
        label.rectTransform.sizeDelta = box;
        return label;
    }

    /// A card that can be pressed; the caller draws on it.
    public Button Tile(Transform parent, Vector2 anchor, Vector2 position, Vector2 size, bool chosen, UnityAction action)
    {
        var image = Image(parent, chosen ? "tile_on" : "tile", anchor, position, size);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.SpriteSwap;
        var on = Sprite("tile_lit");
        button.spriteState = new SpriteState { highlightedSprite = on, selectedSprite = on, pressedSprite = on };
        button.targetGraphic = image;
        button.onClick.AddListener(Sfx.Click);
        button.onClick.AddListener(action);
        return button;
    }

    public Text Outline(Text label, Color color, float distance = 3f)
    {
        var o = label.gameObject.AddComponent<UnityEngine.UI.Outline>();
        o.effectColor = color;
        o.effectDistance = new Vector2(distance, -distance);
        return label;
    }

    public RectTransform Tag(Transform parent, string text, Vector2 anchor, Vector2 position)
    {
        text = L.T(text);
        float width = text.Length * 15f + 40f;
        var tag = Image(parent, "tag", anchor, position, new Vector2(width, 40f)).rectTransform;
        Label(tag, text, 26, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), Paper, Condensed, TextAnchor.MiddleCenter, width);
        return tag;
    }

    public Button MakeButton(Transform parent, string text, Vector2 anchor, Vector2 position, UnityAction action, float width = 480f, float height = 84f)
    {
        var image = Image(parent, "button", anchor, position, new Vector2(width, height));
        image.raycastTarget = true;
        image.name = text;
        var button = image.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.SpriteSwap;
        var on = Sprite("button_on");
        button.spriteState = new SpriteState { highlightedSprite = on, selectedSprite = on, pressedSprite = on };
        button.targetGraphic = image;
        button.onClick.AddListener(Sfx.Click);
        button.onClick.AddListener(action);
        var label = Fit(image.rectTransform, text, (int)(height * 0.45f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), Ink, width - 60f, Condensed);
        image.gameObject.AddComponent<ButtonFeel>().label = label;
        return button;
    }
}

public class ButtonFeel : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Text label;
    bool hover, selected;

    void OnEnable()
    {
        hover = selected = false;
        transform.localScale = Vector3.one;
    }

    void Update()
    {
        bool lit = selected || hover && !EventSystem.current;
        if (label) label.color = lit ? Ui.Paper : Ui.Ink;
        float target = lit ? 1.04f : 1f;
        transform.localScale = Vector3.one * Mathf.Lerp(transform.localScale.x, target, Time.unscaledDeltaTime * 14f);
    }

    public void OnSelect(BaseEventData e) => selected = true;
    public void OnDeselect(BaseEventData e) => selected = false;
    /// The mouse moves the same selection the keys do, so there is never more than one button lit.
    public void OnPointerEnter(PointerEventData e) { hover = true; if (EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject); }
    public void OnPointerExit(PointerEventData e) => hover = false;
}
