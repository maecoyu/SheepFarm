using UnityEngine;
using UnityEngine.UI;

/// 상점 창. 지금은 '땅' 상품만 팔고, 나머지 분류는 준비 중입니다.
public class ShopPanel : MonoBehaviour
{
    public bool IsOpen => root.gameObject.activeSelf;

    RectTransform root, dim, window;
    Text goldText, ownedText, priceText;
    Image buyButton;
    float openTime;

    public void Init()
    {
        var game = Game.I;
        root = Ui.Rect("Shop", game.Screen.Frame);
        Ui.Place(root, Ui.Center, Ui.Center, Vector2.zero, Vector2.zero);

        // 뒤쪽을 어둡게. 창 바깥을 누르면 닫힘
        var dimImage = Ui.Image("Dim", root, "white", new Color(0.2f, 0.12f, 0.08f, 0.55f));
        dim = dimImage.rectTransform;
        Ui.Clickable(dimImage, Close);

        var panel = Ui.Image("Window", root, "ui_panel", Art.Cream);
        panel.raycastTarget = true; // 창 안쪽 빈 곳을 눌러도 닫히지 않게
        window = panel.rectTransform;
        Ui.Place(window, Ui.Center, Ui.Center, Vector2.zero, new Vector2(1240f, 760f));

        BuildHeader();
        BuildCategories();
        BuildLandCard();
        Ui.CloseButton(window, Close);

        game.Screen.Changed += Layout;
        Layout();
        root.gameObject.SetActive(false);
    }

    void BuildHeader()
    {
        var top = new Vector2(0.5f, 1f);
        var ribbon = Ui.Image("Title", window, "ui_panel", new Color(1f, 0.72f, 0.8f));
        Ui.Place(ribbon.rectTransform, top, Ui.Center, new Vector2(0f, -8f), new Vector2(360f, 104f));
        var title = Ui.Text("Text", ribbon.transform, 54, TextAnchor.MiddleCenter, Art.Outline);
        title.text = "상점";
        Ui.Place(title.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(300f, 60f));

        var coin = Ui.Image("Coin", window, "coin", Color.white);
        Ui.Place(coin.rectTransform, new Vector2(1f, 1f), Ui.Center, new Vector2(-330f, -86f), new Vector2(60f, 60f));
        goldText = Ui.Text("Gold", window, 42, TextAnchor.MiddleLeft, Art.Outline);
        Ui.Place(goldText.rectTransform, new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(-290f, -86f), new Vector2(200f, 50f));
    }

    void BuildCategories()
    {
        string[] names = { "땅", "양", "꾸미기" };
        string[] icons = { "field_soil", "sheep_icon", "tree" };
        for (int i = 0; i < names.Length; i++)
        {
            string label = names[i];
            bool active = i == 0;
            var tab = Ui.Image("Category " + label, window, "ui_panel", active ? new Color(1f, 0.86f, 0.55f) : new Color(0.9f, 0.86f, 0.8f));
            Ui.Place(tab.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -140f - i * 190f), new Vector2(210f, 174f));
            var icon = Ui.Image("Icon", tab.transform, icons[i], active ? Color.white : new Color(1f, 1f, 1f, 0.45f));
            icon.preserveAspect = true;
            Ui.Place(icon.rectTransform, Ui.Center, Ui.Center, new Vector2(0f, 22f), new Vector2(130f, 90f));
            var text = Ui.Text("Label", tab.transform, 34, TextAnchor.MiddleCenter, Art.Outline);
            text.text = label;
            Ui.Place(text.rectTransform, new Vector2(0.5f, 0f), Ui.Center, new Vector2(0f, 34f), new Vector2(190f, 40f));
            if (!active) Ui.Clickable(tab, () => { Close(); Game.I.Hud.ComingSoon(label); });
        }
    }

    void BuildLandCard()
    {
        var left = new Vector2(0f, 1f);
        var card = Ui.Image("Land Card", window, "ui_panel", Color.white);
        Ui.Place(card.rectTransform, left, left, new Vector2(280f, -140f), new Vector2(400f, 554f));
        var t = card.transform;
        var top = new Vector2(0.5f, 1f);

        var title = Ui.Text("Name", t, 44, TextAnchor.MiddleCenter, Art.Outline);
        title.text = "경작지 1칸";
        Ui.Place(title.rectTransform, top, Ui.Center, new Vector2(0f, -56f), new Vector2(360f, 50f));
        var picture = Ui.Image("Picture", t, "field_soil", Color.white);
        picture.preserveAspect = true;
        Ui.Place(picture.rectTransform, top, Ui.Center, new Vector2(0f, -205f), new Vector2(320f, 200f));
        var shovel = Ui.Image("Shovel", t, "icon_shovel", Color.white);
        Ui.Place(shovel.rectTransform, top, Ui.Center, new Vector2(100f, -150f), new Vector2(110f, 110f));
        ownedText = Ui.Text("Owned", t, 34, TextAnchor.MiddleCenter, Art.Outline);
        Ui.Place(ownedText.rectTransform, top, Ui.Center, new Vector2(0f, -350f), new Vector2(360f, 40f));

        buyButton = Ui.TextButton("", t, Color.white, 46, OnBuy, out priceText);
        Ui.Place(buyButton.rectTransform, new Vector2(0.5f, 0f), Ui.Center, new Vector2(0f, 88f), new Vector2(320f, 112f));

        var help = Ui.Text("Help", window, 34, TextAnchor.UpperLeft, Art.Outline);
        help.text = "작물을 심는 땅이에요.\n\n1. 가격 버튼을 누르고\n2. 목장의 원하는 칸에\n    직접 놓아 주세요.\n\n'건설/배치'에서도 놓거나\n옮길 수 있어요!";
        Ui.Place(help.rectTransform, left, left, new Vector2(725f, -170f), new Vector2(470f, 480f));
    }

    void Layout() => dim.sizeDelta = Game.I.Screen.Size;

    public void Open()
    {
        var game = Game.I;
        game.Farm.StopBuild();
        game.Seeds.Close();
        game.Info.Close();
        root.gameObject.SetActive(true);
        openTime = 0f;
        Refresh();
    }

    public void Close() => root.gameObject.SetActive(false);

    void OnBuy()
    {
        var game = Game.I;
        if (game.Farm.NextLandPrice < 0) return;
        if (game.State.Gold < game.Farm.NextLandPrice)
        {
            game.Hud.Toast("골드가 부족해요. 양에게 밥을 주고 동전을 모아 보세요!");
            Close();
            return;
        }
        Close();
        game.Farm.StartBuild();
    }

    void Refresh()
    {
        var game = Game.I;
        int price = game.Farm.NextLandPrice;
        goldText.text = game.State.Gold.ToString("N0");
        ownedText.text = $"내 밭 {game.Farm.Fields.Count} / {game.Farm.MaxFields}칸";
        priceText.text = price < 0 ? "모두 놓았어요" : $"{price:N0} 골드";
        priceText.fontSize = price < 0 ? 36 : 46;
        bool canBuy = price >= 0 && game.State.Gold >= price;
        buyButton.color = canBuy ? new Color(0.65f, 0.9f, 0.52f) : new Color(0.82f, 0.79f, 0.75f);
    }

    void Update()
    {
        if (!IsOpen) return;
        Refresh();
        openTime += Time.deltaTime;
        window.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, Ease.OutBack(Mathf.Min(1f, openTime * 5f)));
    }
}
