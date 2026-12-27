using UnityEngine;
using UnityEngine.UI;

/// 상점 화면. 아직 파는 것이 없어 자리만 잡아 둔 레이아웃입니다.
/// 왼쪽: 세로 탭 / 오른쪽: 다이아·골드 상품 목록
public class ShopPanel : Page
{
    const float SideWidth = 330f, CardWidth = 274f, CardHeight = 330f, Space = 24f;
    const int CardsPerRow = 5;
    static readonly string[] TabNames = { "재화 상점", "패키지", "양", "꾸미기" };

    readonly Image[] tabs = new Image[4];
    ScrollRect list;
    Text emptyText;

    public void Init()
    {
        BuildFrame("상점", "icon_shop", new Color(1f, 0.76f, 0.83f));

        var side = Ui.Image("Side", root, "white", new Color(0.93f, 0.83f, 0.7f));
        Stretch(side.rectTransform, 0f, 0f, 0f, HeaderHeight + 6f);
        side.rectTransform.anchorMax = new Vector2(0f, 1f);
        side.rectTransform.offsetMax = new Vector2(SideWidth, side.rectTransform.offsetMax.y);
        for (int i = 0; i < TabNames.Length; i++)
        {
            int index = i;
            tabs[i] = Ui.TextButton(TabNames[i], side.transform, Idle, 42, () => Select(index), out _);
            Ui.Place(tabs[i].rectTransform, TopLeft, TopLeft, new Vector2(18f, -22f - i * 128f), new Vector2(SideWidth - 36f, 114f));
        }

        list = ScrollList("List", false);
        Stretch(list.viewport, SideWidth, 0f, 0f, HeaderHeight + 6f);
        float y = BuildSection("다이아", "crystal", new Color(0.88f, 0.84f, 1f), 28f);
        y = BuildSection("골드", "coin", new Color(1f, 0.93f, 0.7f), y);
        SetLength(list, y);

        emptyText = Ui.Text("Empty", root, 46, TextAnchor.MiddleCenter, new Color(0.6f, 0.47f, 0.38f));
        emptyText.text = "아직 준비 중이에요!";
        Ui.Place(emptyText.rectTransform, Ui.Center, Ui.Center, new Vector2(SideWidth / 2f, -HeaderHeight / 2f), new Vector2(800f, 60f));
        Select(0);
    }

    /// 제목 한 줄 + 상품 한 줄. 다음 묶음이 시작할 높이를 돌려줌
    float BuildSection(string label, string icon, Color color, float y)
    {
        var parent = list.content;
        var mark = Ui.Image(label + " Icon", parent, icon, Color.white);
        Ui.Place(mark.rectTransform, TopLeft, Ui.Center, new Vector2(66f, -y - 30f), new Vector2(58f, 58f));
        var title = Ui.Text(label + " Title", parent, 44, TextAnchor.MiddleLeft, Art.Outline);
        title.text = label;
        Ui.Place(title.rectTransform, TopLeft, new Vector2(0f, 0.5f), new Vector2(108f, -y - 30f), new Vector2(400f, 54f));
        y += 78f;

        for (int i = 0; i < CardsPerRow; i++)
        {
            string name = $"{label} 상품 {i + 1}";
            var card = Ui.Image(name, parent, "ui_panel", color);
            Ui.Place(card.rectTransform, TopLeft, TopLeft, new Vector2(36f + i * (CardWidth + Space), -y), new Vector2(CardWidth, CardHeight));
            Ui.Clickable(card, () => Game.I.Hud.ComingSoon(name));
            var text = Ui.Text("Name", card.transform, 34, TextAnchor.MiddleCenter, Art.Outline);
            text.text = name;
            Ui.Place(text.rectTransform, Top, Ui.Center, new Vector2(0f, -44f), new Vector2(250f, 44f));
            var picture = Ui.Image("Picture", card.transform, icon, Color.white);
            picture.preserveAspect = true;
            Ui.Place(picture.rectTransform, Ui.Center, Ui.Center, new Vector2(0f, 18f), new Vector2(116f, 116f));
            var price = Ui.Image("Price", card.transform, "ui_fill", Art.Cream);
            Ui.Place(price.rectTransform, new Vector2(0.5f, 0f), Ui.Center, new Vector2(0f, 54f), new Vector2(218f, 66f));
            var priceText = Ui.Text("Text", price.transform, 34, TextAnchor.MiddleCenter, Art.Outline);
            priceText.text = "준비 중";
            Ui.Place(priceText.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(200f, 44f));
        }
        return y + CardHeight + 34f;
    }

    void Select(int tab)
    {
        for (int i = 0; i < tabs.Length; i++) tabs[i].color = i == tab ? Active : Idle;
        list.gameObject.SetActive(tab == 0);
        emptyText.gameObject.SetActive(tab != 0);
    }
}
