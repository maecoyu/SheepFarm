using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// 큰 창의 공통 틀. 화면 전체를 덮는 것(BuildFrame)과 가운데에 뜨는 것(BuildWindow)이 있습니다.
/// 내용은 Build()에서 지금 화면 크기에 맞춰 만들고, 가로/세로가 바뀌거나 내용이 달라지면 통째로 다시 그립니다.
public abstract class Page : MonoBehaviour
{
    protected const float HeaderHeight = 124f;
    protected static readonly Color Paper = new Color(0.98f, 0.91f, 0.8f);
    protected static readonly Color Active = new Color(1f, 0.86f, 0.55f);
    protected static readonly Color Idle = new Color(0.9f, 0.82f, 0.72f);
    protected static readonly Color Green = new Color(0.65f, 0.9f, 0.52f);
    protected static readonly Color Gray = new Color(0.82f, 0.79f, 0.75f);
    protected static readonly Vector2 TopLeft = new Vector2(0f, 1f), TopRight = new Vector2(1f, 1f), Top = new Vector2(0.5f, 1f);

    public bool IsOpen => root.gameObject.activeSelf;

    protected RectTransform root;
    Text goldText, crystalText;
    Vector2 drawnSize;
    readonly Dictionary<string, ScrollRect> lists = new Dictionary<string, ScrollRect>();
    readonly Dictionary<string, Vector2> scrolled = new Dictionary<string, Vector2>(); // 다시 그려도 보던 위치를 유지

    protected static bool Portrait => Game.I.Screen.Portrait;
    protected static Vector2 Size => Game.I.Screen.Size;

    public void Init()
    {
        root = Ui.Rect(GetType().Name, Game.I.Screen.Frame);
        Stretch(root, 0f, 0f, 0f, 0f);
        root.gameObject.SetActive(false);
        Draw();
        Game.I.Screen.Changed += () => { if (drawnSize != Size) Draw(); };
    }

    /// 지금 상태와 화면 크기에 맞춰 내용을 만듦
    protected abstract void Build();

    /// 지우고 다시 만들기
    protected void Draw()
    {
        foreach (var pair in lists) scrolled[pair.Key] = pair.Value.content.anchoredPosition;
        lists.Clear();
        goldText = crystalText = null;
        foreach (Transform child in root)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        drawnSize = Size;
        Build();
        if (IsOpen) Refresh();
    }

    /// 목록의 위치를 잊고 처음부터 보여 줌 (탭을 바꿨을 때)
    protected void ForgetScroll()
    {
        lists.Clear();
        scrolled.Clear();
    }

    protected void BuildFrame(string title, string icon, Color headerColor)
    {
        // 휴대폰에서는 노치 쪽 여백까지 덮음
        float bleed = Application.isMobilePlatform ? 300f : 0f;
        var back = Ui.Image("Back", root, "white", Paper);
        back.raycastTarget = true; // 뒤의 버튼이 눌리지 않게
        Stretch(back.rectTransform, -bleed, -bleed, -bleed, -bleed);

        var line = Ui.Image("Header Line", root, "white", Art.Outline);
        Stretch(line.rectTransform, -bleed, 0f, -bleed, -bleed);
        FromTop(line.rectTransform, -bleed, HeaderHeight + 6f + bleed);
        var header = Ui.Image("Header", root, "white", headerColor);
        Stretch(header.rectTransform, -bleed, 0f, -bleed, -bleed);
        FromTop(header.rectTransform, -bleed, HeaderHeight + bleed);

        float y = -HeaderHeight / 2f;
        var picture = Ui.Image("Icon", root, icon, Color.white);
        Ui.Place(picture.rectTransform, TopLeft, Ui.Center, new Vector2(78f, y), new Vector2(92f, 92f));
        var text = Ui.Text("Title", root, 56, TextAnchor.MiddleLeft, Art.Outline);
        text.text = title;
        Ui.Place(text.rectTransform, TopLeft, new Vector2(0f, 0.5f), new Vector2(140f, y), new Vector2(600f, 70f));

        BuildTopRight();
    }

    /// 오른쪽 위의 골드·다이아·닫기
    protected void BuildTopRight()
    {
        goldText = Currency("Gold", "coin", -690f, 270f);
        crystalText = Currency("Crystal", "crystal", -370f, 210f);
        var close = Ui.Image("Close", root, "icon_close", Color.white);
        Ui.Place(close.rectTransform, TopRight, Ui.Center, new Vector2(-74f, -HeaderHeight / 2f), new Vector2(92f, 92f));
        Ui.Clickable(close, Close);
    }

    /// 뒤의 목장이 어둡게 비치는 전체 화면
    protected void BuildDim(float alpha)
    {
        var dim = Ui.Image("Dim", root, "white", new Color(0.13f, 0.1f, 0.08f, alpha));
        dim.raycastTarget = true; // 뒤의 목장이 눌리지 않게
        float bleed = Application.isMobilePlatform ? 300f : 0f;
        Stretch(dim.rectTransform, -bleed, -bleed, -bleed, -bleed);
    }

    /// 어두운 바탕에서도 잘 보이는 흰 글자
    protected static Text White(Text text)
    {
        text.color = Color.white;
        var line = text.gameObject.AddComponent<Outline>();
        line.effectColor = Art.Outline;
        line.effectDistance = new Vector2(2.5f, -2.5f);
        return text;
    }

    /// 뒤를 어둡게 하고 가운데에 창을 띄움. 화면보다 크면 화면에 맞춰 줄임
    protected RectTransform BuildWindow(string title, Vector2 size)
    {
        var dim = Ui.Image("Dim", root, "white", new Color(0.2f, 0.12f, 0.08f, 0.55f));
        float bleed = Application.isMobilePlatform ? 300f : 0f;
        Stretch(dim.rectTransform, -bleed, -bleed, -bleed, -bleed);
        Ui.Clickable(dim, Close); // 창 바깥을 누르면 닫힘
        var panel = Ui.Image("Window", root, "ui_panel", Art.Cream);
        panel.raycastTarget = true;
        var window = panel.rectTransform;
        Ui.Place(window, Ui.Center, Ui.Center, Vector2.zero, Vector2.Min(size, Size - new Vector2(70f, 70f)));
        Label("Title", window, title, 48, TextAnchor.MiddleLeft, 40f, 22f, window.sizeDelta.x - 160f, 64f);
        Ui.CloseButton(window, Close);
        return window;
    }

    /// 왼쪽 위에서 (x, y)만큼 떨어진 자리의 글자. 칸보다 길면 글자가 작아짐
    protected static Text Label(string name, Transform parent, string content, int size, TextAnchor align, float x, float y, float width, float height)
    {
        var text = Ui.Text(name, parent, size, align, Art.Outline);
        text.text = content;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 18;
        text.resizeTextMaxSize = size;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        Ui.Place(text.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(width, height));
        return text;
    }

    /// 왼쪽 위에서 (x, y)만큼 떨어진 자리의 그림. ui_ 그림이 아니면 비율을 지킴
    protected static Image Picture(string name, Transform parent, string sprite, Color color, float x, float y, float width, float height)
    {
        var image = Ui.Image(name, parent, sprite, color);
        image.preserveAspect = !sprite.StartsWith("ui_");
        Ui.Place(image.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(width, height));
        return image;
    }

    protected static Image Button(string label, Transform parent, Color color, int fontSize, float x, float y, float width, float height, System.Action onClick)
    {
        var button = Ui.TextButton(label, parent, color, fontSize, onClick, out var text);
        Ui.Place(button.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(width, height));
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 18;
        text.resizeTextMaxSize = fontSize;
        text.rectTransform.sizeDelta = new Vector2(width - 24f, fontSize * 1.4f);
        return button;
    }

    /// 색깔 있는 작은 꼬리표
    protected static void Tag(string name, Transform parent, string label, Color color, float x, float y, float width, float height)
    {
        var tag = Picture(name, parent, "ui_fill", color, x, y, width, height);
        Label("Text", tag.transform, label, Mathf.RoundToInt(height * 0.62f), TextAnchor.MiddleCenter, 6f, 0f, width - 12f, height);
    }

    /// 털 색을 입힌 양. hidden이면 그림자만
    protected static void SheepPicture(Transform parent, SheepRecord sheep, float x, float y, float size, bool hidden = false)
    {
        var dark = new Color(0.32f, 0.26f, 0.24f, 0.55f);
        Picture("Sheep", parent, "sheep_icon", hidden ? dark : sheep.Data.wool, x, y, size, size);
        if (!hidden) Picture("Face", parent, "sheep_face", Color.white, x, y, size, size);
    }

    Text Currency(string name, string icon, float x, float width)
    {
        float y = -HeaderHeight / 2f;
        var pill = Ui.Image(name + " Pill", root, "ui_fill", Art.Cream);
        Ui.Place(pill.rectTransform, TopRight, new Vector2(0f, 0.5f), new Vector2(x, y), new Vector2(width, 64f));
        var img = Ui.Image(name + " Icon", root, icon, Color.white);
        Ui.Place(img.rectTransform, TopRight, Ui.Center, new Vector2(x + 12f, y), new Vector2(78f, 78f));
        var text = Ui.Text(name + " Text", root, 42, TextAnchor.MiddleRight, Art.Outline);
        Ui.Place(text.rectTransform, TopRight, new Vector2(1f, 0.5f), new Vector2(x + width - 20f, y), new Vector2(width - 76f, 60f));
        Ui.Fit(text, 22);
        return text;
    }

    /// 부모 크기에 맞춰 늘어남. 숫자는 각 변의 여백
    protected static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    /// 가로는 그대로 두고, 위에서 top만큼 떨어진 height 높이의 띠로 만듦
    static void FromTop(RectTransform rt, float top, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.offsetMin = new Vector2(rt.offsetMin.x, -top - height);
        rt.offsetMax = new Vector2(rt.offsetMax.x, -top);
    }

    /// 끌어서 넘기는 목록. 돌려주는 content 안에 상품을 놓고 SetLength로 길이를 정함
    protected ScrollRect ScrollList(string name, bool horizontal, Transform parent = null)
    {
        var view = Ui.Image(name, parent != null ? parent : root, "white", Color.clear);
        view.raycastTarget = true; // 빈 곳을 끌어도 넘어가도록
        view.gameObject.AddComponent<RectMask2D>();
        var content = Ui.Rect("Content", view.transform);
        content.anchorMin = horizontal ? Vector2.zero : new Vector2(0f, 1f);
        content.anchorMax = horizontal ? new Vector2(0f, 1f) : Vector2.one;
        content.pivot = new Vector2(0f, 1f);
        content.anchoredPosition = content.sizeDelta = Vector2.zero;
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view.rectTransform;
        scroll.content = content;
        scroll.horizontal = horizontal;
        scroll.vertical = !horizontal;
        scroll.scrollSensitivity = 40f;
        lists[name] = scroll;
        return scroll;
    }

    protected void SetLength(ScrollRect scroll, float length)
    {
        scroll.StopMovement();
        scroll.content.sizeDelta = scroll.horizontal ? new Vector2(length, 0f) : new Vector2(0f, length);
        scroll.content.anchoredPosition = scrolled.TryGetValue(scroll.name, out var position) ? position : Vector2.zero;
    }

    public virtual void Open()
    {
        var game = Game.I;
        if (game.Farm.Building) game.Farm.StopBuild();
        game.Seeds.Close();
        game.Info.Close();
        game.LandInfo.Close();
        game.ClosePages();
        ForgetScroll();
        root.gameObject.SetActive(true);
        Draw();
    }

    public void Close() => root.gameObject.SetActive(false);

    protected virtual void Refresh()
    {
        if (goldText == null) return;
        goldText.text = Game.I.State.Gold.ToString("N0");
        crystalText.text = Game.I.State.Crystal.ToString("N0");
    }

    void Update()
    {
        if (IsOpen) Refresh();
    }
}
