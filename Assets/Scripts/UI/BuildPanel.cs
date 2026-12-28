using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// 건설창. 위쪽 탭(ALL / 경작지 / 구조물)으로 골라 보고, 카드를 누르면 건설 모드로 넘어갑니다.
/// 목록은 GameConfig의 Buildings에서 바꿉니다.
public class BuildPanel : Window
{
    const int Columns = 4;
    static readonly Vector2 CardSize = new Vector2(270f, 380f);
    static readonly Color TabOn = new Color(1f, 0.86f, 0.55f), TabOff = new Color(0.93f, 0.89f, 0.83f);

    class Card
    {
        public BuildData data;
        public RectTransform root;
        public Image priceTag;
    }

    readonly List<Card> cards = new List<Card>();
    readonly Image[] tabs = new Image[3];

    public void Init()
    {
        CreatePopup("건설", new Vector2(1240f, 680f));

        string[] names = { "ALL", "경작지", "구조물" };
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            tabs[i] = Ui.TextButton(names[i], Panel, TabOff, 40, () => Select(index), out _);
            Ui.Place(tabs[i].rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f + i * 220f, -112f), new Vector2(208f, 88f));
        }
        foreach (var building in Game.I.Config.buildings) cards.Add(BuildCard(building));
        Select(0);
    }

    Card BuildCard(BuildData data)
    {
        var card = new Card { data = data };
        var top = new Vector2(0.5f, 1f);
        var panel = Ui.Image("Card " + data.name, Panel, "ui_panel", data.available ? Color.white : new Color(0.86f, 0.83f, 0.79f));
        card.root = panel.rectTransform;
        Ui.Clickable(panel, () => OnCard(data));

        var title = Ui.Text("Name", card.root, 40, TextAnchor.MiddleCenter, Art.Outline);
        title.text = data.name;
        Ui.Place(title.rectTransform, top, Ui.Center, new Vector2(0f, -50f), new Vector2(240f, 50f));
        var picture = Ui.Image("Picture", card.root, data.sprite, data.available ? Color.white : new Color(1f, 1f, 1f, 0.45f));
        picture.preserveAspect = true;
        Ui.Place(picture.rectTransform, top, Ui.Center, new Vector2(0f, -178f), new Vector2(214f, 176f));

        card.priceTag = Ui.Image("Price", card.root, "ui_fill", Color.white);
        Ui.Place(card.priceTag.rectTransform, new Vector2(0.5f, 0f), Ui.Center, new Vector2(0f, 60f), new Vector2(214f, 72f));
        var price = Ui.Text("Text", card.priceTag.transform, data.available ? 40 : 34, TextAnchor.MiddleCenter, Art.Outline);
        price.text = data.available ? data.price.ToString("N0") : "준비 중";
        Ui.Place(price.rectTransform, Ui.Center, Ui.Center, new Vector2(data.available ? 22f : 0f, 0f), new Vector2(150f, 50f));
        if (data.available)
        {
            var coin = Ui.Image("Coin", card.priceTag.transform, "coin", Color.white);
            Ui.Place(coin.rectTransform, new Vector2(0f, 0.5f), Ui.Center, new Vector2(46f, 0f), new Vector2(54f, 54f));
        }
        else
        {
            var padlock = Ui.Image("Lock", card.root, "icon_lock", Color.white);
            Ui.Place(padlock.rectTransform, top, Ui.Center, new Vector2(0f, -178f), new Vector2(84f, 84f));
        }
        return card;
    }

    void Select(int tab)
    {
        for (int i = 0; i < tabs.Length; i++) tabs[i].color = i == tab ? TabOn : TabOff;
        int shown = 0;
        foreach (var card in cards)
        {
            bool show = tab == 0 || (int)card.data.category == tab - 1;
            card.root.gameObject.SetActive(show);
            if (!show) continue;
            var spot = new Vector2(48f + shown % Columns * (CardSize.x + 22f), -232f - shown / Columns * (CardSize.y + 22f));
            Ui.Place(card.root, new Vector2(0f, 1f), new Vector2(0f, 1f), spot, CardSize);
            shown++;
        }
    }

    protected override void OnOpen() => Select(0);

    protected override void Refresh()
    {
        base.Refresh();
        foreach (var card in cards)
            card.priceTag.color = card.data.available && Game.I.State.Gold >= card.data.price
                ? new Color(0.65f, 0.9f, 0.52f) : new Color(0.75f, 0.71f, 0.67f);
    }

    void OnCard(BuildData data)
    {
        if (!data.available) { Game.I.Hud.ComingSoon(data.name); return; }
        if (Game.I.State.Gold < data.price) { Game.I.Hud.Toast("골드가 부족해요!"); return; }
        Close();
        Game.I.Placer.Begin(data);
    }
}
