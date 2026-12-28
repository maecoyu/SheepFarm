using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// 건설 화면. 지을 것을 고르면 배치 화면으로 넘어갑니다. 골드는 실제로 설치할 때 빠져나갑니다.
public class BuildShop : Page
{
    class Card
    {
        public BuildingData Data;
        public RectTransform Rect;
        public Text Count, Price;
        public Image Button, Coin, Picture;
    }

    const float CardHeight = 600f, Space = 24f;
    static readonly string[] TabNames = { "ALL", "농사", "구조물", "놀이" };

    readonly List<Card> cards = new List<Card>();
    int tab;

    protected override void Build()
    {
        cards.Clear();
        BuildFrame("건설", "icon_build", new Color(0.72f, 0.88f, 0.6f));

        for (int i = 0; i < TabNames.Length; i++)
        {
            int index = i;
            int count = Game.I.Farm.Catalog.FindAll(d => InTab(d, index)).Count;
            float tabWidth = Portrait ? 170f : 250f;
            Button($"{TabNames[i]}  {count}", root, i == tab ? Active : Idle, Portrait ? 34 : 40, 32f + i * (tabWidth + 12f), HeaderHeight + 30f, tabWidth, 88f, () => Select(index));
        }
        var move = Ui.TextButton("배치 옮기기", root, new Color(0.78f, 0.9f, 1f), 38, () => { Close(); Game.I.Farm.StartBuild(null); }, out _);
        Ui.Place(move.rectTransform, TopRight, TopRight, new Vector2(-32f, -HeaderHeight - 30f), new Vector2(Portrait ? 270f : 280f, 88f));

        // 가로형은 옆으로 넘기는 한 줄, 세로형은 아래로 넘기는 세 줄
        var list = ScrollList("List", !Portrait);
        Stretch(list.viewport, 0f, 20f, 0f, HeaderHeight + 136f);
        float width = Portrait ? (Size.x - 64f - Space * 2f) / 3f : 350f;
        int n = 0;
        foreach (var data in Game.I.Farm.Catalog)
        {
            if (!InTab(data, tab)) continue;
            var card = BuildCard(data, list.content, width);
            cards.Add(card);
            if (Portrait) Ui.Place(card.Rect, TopLeft, TopLeft, new Vector2(32f + n % 3 * (width + Space), -10f - n / 3 * (CardHeight + Space)), new Vector2(width, CardHeight));
            else Ui.Place(card.Rect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f + n * (width + Space), 0f), new Vector2(width, CardHeight));
            n++;
        }
        SetLength(list, Portrait ? 10f + Mathf.Ceil(n / 3f) * (CardHeight + Space) : 40f + n * (width + Space));
    }

    static bool InTab(BuildingData data, int tab) => tab == 0 || (int)data.category == tab - 1;

    Card BuildCard(BuildingData data, Transform parent, float width)
    {
        var panel = Ui.Image("Card " + data.name, parent, "ui_panel", Art.Cream);
        var card = new Card { Data = data, Rect = panel.rectTransform };
        Ui.Clickable(panel, () => Choose(data));

        var pill = Ui.Image("Count", panel.transform, "ui_fill", new Color(0.9f, 0.84f, 0.75f));
        Ui.Place(pill.rectTransform, TopRight, TopRight, new Vector2(-22f, -22f), new Vector2(124f, 50f));
        card.Count = Ui.Text("Text", pill.transform, 32, TextAnchor.MiddleCenter, Art.Outline);
        Ui.Place(card.Count.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(120f, 40f));

        var picture = Ui.Image("Picture", panel.transform, data.sprite, Color.white);
        picture.preserveAspect = true;
        card.Picture = picture;
        Ui.Place(picture.rectTransform, Top, Ui.Center, new Vector2(0f, -226f), new Vector2(width - 60f, 270f));
        Label("Name", panel.transform, data.name, 42, TextAnchor.MiddleCenter, 14f, 382f, width - 28f, 58f);

        var bottom = new Vector2(0.5f, 0f);
        card.Button = Ui.TextButton("", panel.transform, Green, 42, () => Choose(data), out card.Price);
        Ui.Place(card.Button.rectTransform, bottom, Ui.Center, new Vector2(0f, 82f), new Vector2(width - 50f, 104f));
        card.Coin = Ui.Image("Coin", card.Button.transform, "coin", Color.white);
        Ui.Place(card.Coin.rectTransform, new Vector2(0f, 0.5f), Ui.Center, new Vector2(52f, 0f), new Vector2(56f, 56f));
        card.Price.resizeTextForBestFit = true;
        card.Price.resizeTextMinSize = 24;
        card.Price.resizeTextMaxSize = 42;
        card.Price.horizontalOverflow = HorizontalWrapMode.Wrap;
        return card;
    }

    /// 놀이 기구 탭을 펼친 채로 열기
    public void OpenPlay()
    {
        tab = 3;
        Open();
    }

    void Select(int index)
    {
        tab = index;
        ForgetScroll();
        Draw();
    }

    void Choose(BuildingData data)
    {
        var game = Game.I;
        int price = game.Farm.NextPrice(data);
        string locked = game.Farm.LockOf(data);
        if (locked != null) game.Hud.Toast(data.IsWorkshop ? $"구름솜 나무를 {data.treeStage}단계까지 키우면 지을 수 있어요!" : $"디저트 도감에서 {game.Config.Item(data.dessertId).name} 별을 {data.dessertStars}개 모으면 지을 수 있어요!");
        else if (price < 0) game.Hud.Toast(data.IsWorkshop && game.State.Tree.Next != null ? "구름솜 나무를 키우면 더 지을 수 있어요!" : $"{data.name}: 더 지을 수 없어요!");
        else if (game.State.Gold < price) game.Hud.Toast(Farm.NoGold);
        else
        {
            Close();
            game.Farm.StartBuild(data);
        }
    }

    protected override void Refresh()
    {
        base.Refresh();
        var game = Game.I;
        foreach (var card in cards)
        {
            int price = game.Farm.NextPrice(card.Data);
            string locked = game.Farm.LockOf(card.Data);
            int count = game.Farm.CountOf(card.Data), max = game.Farm.MaxOf(card.Data);
            card.Count.text = max == Farm.Unlimited ? $"{count}개" : $"{count}/{max}";
            card.Picture.color = locked != null ? new Color(0.45f, 0.4f, 0.4f, 0.45f) : Color.white;
            card.Price.text = locked ?? (price < 0 ? "모두 지음" : $"짓기\u00A0{price:N0}");
            // 가격은 동전 오른쪽의 남은 자리에
            float width = card.Button.rectTransform.sizeDelta.x;
            card.Price.rectTransform.anchoredPosition = new Vector2(price < 0 ? 0f : 33f, 0f);
            card.Price.rectTransform.sizeDelta = new Vector2(price < 0 ? width - 40f : width - 106f, 58f);
            card.Coin.enabled = price >= 0;
            card.Button.color = price >= 0 && game.State.Gold >= price ? Green : Gray;
        }
    }
}
