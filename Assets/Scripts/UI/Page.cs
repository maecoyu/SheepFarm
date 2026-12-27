using UnityEngine;
using UnityEngine.UI;

/// 화면 전체를 덮는 창의 공통 틀: 위쪽 띠(제목·골드·다이아·닫기)와 스크롤 목록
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

    protected void BuildFrame(string title, string icon, Color headerColor)
    {
        root = Ui.Rect(title, Game.I.Screen.Frame);
        Stretch(root, 0f, 0f, 0f, 0f);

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

        goldText = Currency("Gold", "coin", -690f, 270f);
        crystalText = Currency("Crystal", "crystal", -370f, 210f);
        var close = Ui.Image("Close", root, "icon_close", Color.white);
        Ui.Place(close.rectTransform, TopRight, Ui.Center, new Vector2(-74f, y), new Vector2(92f, 92f));
        Ui.Clickable(close, Close);
        root.gameObject.SetActive(false);
    }

    Text Currency(string name, string icon, float x, float width)
    {
        float y = -HeaderHeight / 2f;
        var pill = Ui.Image(name + " Pill", root, "ui_fill", Art.Cream);
        Ui.Place(pill.rectTransform, TopRight, new Vector2(0f, 0.5f), new Vector2(x, y), new Vector2(width, 64f));
        var img = Ui.Image(name + " Icon", root, icon, Color.white);
        Ui.Place(img.rectTransform, TopRight, Ui.Center, new Vector2(x + 12f, y), new Vector2(78f, 78f));
        var text = Ui.Text(name + " Text", root, 42, TextAnchor.MiddleRight, Art.Outline);
        Ui.Place(text.rectTransform, TopRight, new Vector2(1f, 0.5f), new Vector2(x + width - 20f, y), new Vector2(width - 70f, 60f));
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
    protected ScrollRect ScrollList(string name, bool horizontal)
    {
        var view = Ui.Image(name, root, "white", Color.clear);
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
        return scroll;
    }

    protected static void SetLength(ScrollRect scroll, float length)
    {
        scroll.StopMovement();
        scroll.content.sizeDelta = scroll.horizontal ? new Vector2(length, 0f) : new Vector2(0f, length);
        scroll.content.anchoredPosition = Vector2.zero;
    }

    public virtual void Open()
    {
        var game = Game.I;
        if (game.Farm.Building) game.Farm.StopBuild();
        game.Seeds.Close();
        game.Info.Close();
        root.gameObject.SetActive(true);
        Refresh();
    }

    public void Close() => root.gameObject.SetActive(false);

    protected virtual void Refresh()
    {
        goldText.text = Game.I.State.Gold.ToString("N0");
        crystalText.text = Game.I.State.Crystal.ToString("N0");
    }

    void Update()
    {
        if (IsOpen) Refresh();
    }
}
