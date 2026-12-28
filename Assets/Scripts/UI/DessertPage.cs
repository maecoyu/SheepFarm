using UnityEngine;

/// 디저트 도감: 납품할수록 별이 오르고, 별이 오를수록 비싸짐
public class DessertPage : Page
{
    static readonly Color Gold = new Color(1f, 0.83f, 0.4f), Shadow = new Color(0.32f, 0.26f, 0.24f, 0.55f), NoStar = new Color(0.55f, 0.48f, 0.42f, 0.35f);

    int drawnVersion;

    DessertBook Book => Game.I.State.Desserts;
    GameConfig Config => Game.I.Config;

    protected override void Build()
    {
        drawnVersion = Game.I.State.Items.Version;
        BuildFrame("디저트 도감", "icon_book", new Color(1f, 0.82f, 0.86f));

        const float Margin = 32f, Space = 20f, CardHeight = 730f;
        float y = HeaderHeight + 24f;
        var strip = Picture("Summary", root, "ui_panel", Art.Cream, Margin, y, Size.x - Margin * 2f, 92f).transform;
        float w = Size.x - Margin * 2f;
        Picture("Star", strip, "icon_star", Color.white, 24f, 12f, 68f, 68f);
        Label("Total", strip, $"{Book.TotalStars}/{Book.Desserts.Count * Book.MaxStars}", 42, TextAnchor.MiddleLeft, 104f, 16f, 160f, 60f);
        string percent = $"{Config.dessertBonus * 100f:0.#}%";
        Label("Bonus", strip, Book.HasBonus ? $"모든 디저트 판매가 +{percent} 적용 중!" : $"모든 디저트가 별 {Config.dessertBonusStars}개가 되면 전체 판매가 +{percent}", 34, TextAnchor.MiddleRight, 270f, 18f, w - 300f, 56f);
        y += 110f;

        var list = ScrollList("Desserts", false);
        Stretch(list.viewport, 0f, 10f, 0f, y);
        int columns = Portrait ? 2 : 5;
        float width = (w - Space * (columns - 1)) / columns;
        for (int i = 0; i < Book.Desserts.Count; i++)
            BuildCard(Book.Desserts[i], list.content, Margin + i % columns * (width + Space), i / columns * (CardHeight + Space), width, CardHeight);
        SetLength(list, Mathf.Ceil(Book.Desserts.Count / (float)columns) * (CardHeight + Space));
    }

    void BuildCard(ItemData item, Transform parent, float x, float y, float width, float height)
    {
        int stars = Book.Stars(item.id), delivered = Book.Delivered(item.id), have = Game.I.State.Items.Count(item.id);
        bool found = Game.I.State.Items.Found(item.id), full = stars == Book.MaxStars;
        // 별을 다 모으면 황금 포장
        var card = Picture("Dessert " + item.id, parent, "ui_panel", full ? Gold : found ? Art.Cream : new Color(0.88f, 0.84f, 0.8f), x, y, width, height).transform;
        float w = width - 40f;
        Picture("Paper", card, "ui_fill", full ? new Color(1f, 0.95f, 0.75f) : Color.white, 20f, 20f, w, 216f);
        Picture("Icon", card, item.sprite, found ? Color.white : Shadow, width / 2f - 95f, 32f, 190f, 190f);
        Label("Name", card, found ? item.name : "???", 42, TextAnchor.MiddleCenter, 20f, 244f, w, 58f);
        float star = Mathf.Min(58f, w / Book.MaxStars);
        for (int i = 0; i < Book.MaxStars; i++)
            Picture("Star " + (i + 1), card, "icon_star", i < stars ? Color.white : NoStar, width / 2f + (i - Book.MaxStars / 2f) * star, 304f, star, star);

        Picture("Coin", card, "coin", Color.white, width / 2f - 92f, 376f, 56f, 56f);
        Label("Price", card, Book.Price(item).ToString("N0"), 46, TextAnchor.MiddleLeft, width / 2f - 24f, 374f, 150f, 60f);

        if (full) Label("Full", card, $"별을 모두 모았어요!\n납품 {delivered:N0}개", 32, TextAnchor.MiddleCenter, 20f, 450f, w, 100f);
        else
        {
            var next = Config.dessertStars[stars];
            var bar = new UiBar("Bar", card, Gold);
            Ui.Place(bar.Root, TopLeft, TopLeft, new Vector2(24f, -448f), new Vector2(w - 8f, 44f));
            bar.Set(delivered / (float)next.delivered);
            Label("Delivered", bar.Root, $"납품 {delivered}/{next.delivered}", 28, TextAnchor.MiddleCenter, 6f, 1f, w - 20f, 42f).color = Color.white;
            Label("Next", card, $"다음 별: {Book.PriceAt(item, stars + 1):N0} 골드", 30, TextAnchor.MiddleCenter, 20f, 500f, w, 42f);
        }
        Label("Reward", card, RewardText(item, stars), 28, TextAnchor.MiddleCenter, 20f, 542f, w, 40f);
        Button(have > 0 ? $"모두 납품  {have}개" : found ? "가진 것이 없어요" : HintText(item), card, have > 0 ? Green : Gray, 36, 20f, 598f, w, 108f, () => Deliver(item, have));
    }

    /// 다음 별에서 받는 것
    string RewardText(ItemData item, int stars)
    {
        if (stars == Book.MaxStars) return "황금 포장 완성";
        string text = $"크리스탈 +{Config.dessertStars[stars].crystals}";
        foreach (var ornament in Config.ornaments)
            if (ornament.dessertId == item.id && ornament.dessertStars == stars + 1) text += " · 새 장식";
        return text;
    }

    /// 아직 만들어 보지 못한 디저트는 어디서 만드는지 알려 줌
    string HintText(ItemData item)
    {
        foreach (var workshop in Config.workshops)
            foreach (string id in workshop.recipes)
                if (Config.Recipe(id).outputId == item.id) return $"{workshop.name}";
        return "아직 몰라요";
    }

    void Deliver(ItemData item, int count)
    {
        if (count == 0) { Game.I.Hud.Toast("공방에서 만들면 납품할 수 있어요!"); return; }
        Game.I.Deliver(item, count);
        Draw();
    }

    protected override void Refresh()
    {
        base.Refresh();
        if (drawnVersion != Game.I.State.Items.Version) Draw();
    }
}
