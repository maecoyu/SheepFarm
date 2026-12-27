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
        public Image Button, Coin;
    }

    const float CardWidth = 350f, CardHeight = 640f, Space = 24f;
    static readonly string[] TabNames = { "ALL", "농사", "구조물" };

    readonly List<Card> cards = new List<Card>();
    readonly Image[] tabs = new Image[3];
    ScrollRect list;

    public void Init()
    {
        BuildFrame("건설", "icon_build", new Color(0.72f, 0.88f, 0.6f));

        for (int i = 0; i < TabNames.Length; i++)
        {
            int index = i;
            int count = Game.I.Farm.Catalog.FindAll(d => InTab(d, index)).Count;
            tabs[i] = Ui.TextButton($"{TabNames[i]}  {count}", root, Idle, 40, () => Select(index), out _);
            Ui.Place(tabs[i].rectTransform, TopLeft, TopLeft, new Vector2(32f + i * 264f, -HeaderHeight - 30f), new Vector2(250f, 88f));
        }
        var move = Ui.TextButton("배치 옮기기", root, new Color(0.78f, 0.9f, 1f), 38, () => { Close(); Game.I.Farm.StartBuild(null); }, out _);
        Ui.Place(move.rectTransform, TopRight, TopRight, new Vector2(-32f, -HeaderHeight - 30f), new Vector2(280f, 88f));

        list = ScrollList("List", true);
        Stretch(list.viewport, 0f, 20f, 0f, HeaderHeight + 136f);
        foreach (var data in Game.I.Farm.Catalog) cards.Add(BuildCard(data));
        Select(0);
    }

    static bool InTab(BuildingData data, int tab) => tab == 0 || (int)data.category == tab - 1;

    Card BuildCard(BuildingData data)
    {
        var panel = Ui.Image("Card " + data.name, list.content, "ui_panel", Art.Cream);
        var card = new Card { Data = data, Rect = panel.rectTransform };
        Ui.Clickable(panel, () => Choose(data));

        var pill = Ui.Image("Count", panel.transform, "ui_fill", new Color(0.9f, 0.84f, 0.75f));
        Ui.Place(pill.rectTransform, TopRight, TopRight, new Vector2(-22f, -22f), new Vector2(124f, 50f));
        card.Count = Ui.Text("Text", pill.transform, 32, TextAnchor.MiddleCenter, Art.Outline);
        Ui.Place(card.Count.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(120f, 40f));

        var picture = Ui.Image("Picture", panel.transform, data.sprite, Color.white);
        picture.preserveAspect = true;
        Ui.Place(picture.rectTransform, Top, Ui.Center, new Vector2(0f, -240f), new Vector2(280f, 290f));
        var name = Ui.Text("Name", panel.transform, 42, TextAnchor.MiddleCenter, Art.Outline);
        name.text = data.name;
        Ui.Place(name.rectTransform, Top, Ui.Center, new Vector2(0f, -440f), new Vector2(320f, 50f));

        var bottom = new Vector2(0.5f, 0f);
        card.Button = Ui.TextButton("", panel.transform, Green, 42, () => Choose(data), out card.Price);
        Ui.Place(card.Button.rectTransform, bottom, Ui.Center, new Vector2(0f, 82f), new Vector2(290f, 104f));
        card.Coin = Ui.Image("Coin", card.Button.transform, "coin", Color.white);
        Ui.Place(card.Coin.rectTransform, new Vector2(0f, 0.5f), Ui.Center, new Vector2(62f, 0f), new Vector2(60f, 60f));
        return card;
    }

    void Select(int tab)
    {
        for (int i = 0; i < tabs.Length; i++) tabs[i].color = i == tab ? Active : Idle;
        float x = 32f;
        foreach (var card in cards)
        {
            bool show = InTab(card.Data, tab);
            card.Rect.gameObject.SetActive(show);
            if (!show) continue;
            Ui.Place(card.Rect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(CardWidth, CardHeight));
            x += CardWidth + Space;
        }
        SetLength(list, x + 8f);
    }

    void Choose(BuildingData data)
    {
        var game = Game.I;
        int price = game.Farm.NextPrice(data);
        if (price < 0) game.Hud.Toast($"{data.name}: 더 지을 수 없어요!");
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
            card.Count.text = $"{game.Farm.CountOf(card.Data)}/{game.Farm.MaxOf(card.Data)}";
            card.Price.text = price < 0 ? "모두 지음" : price.ToString("N0");
            card.Price.rectTransform.anchoredPosition = new Vector2(price < 0 ? 0f : 24f, 0f);
            card.Coin.enabled = price >= 0;
            card.Button.color = price >= 0 && game.State.Gold >= price ? Green : Gray;
        }
    }
}
