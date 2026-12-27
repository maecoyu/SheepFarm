using UnityEngine;

/// 인벤토리 창: 부산물과 디저트의 개수. 디저트를 고르면 팔 수 있습니다.
public class InventoryPage : Page
{
    const int Columns = 5;
    ItemData selected;
    int drawnVersion;

    protected override void Build()
    {
        drawnVersion = Game.I.State.Items.Version;
        var window = BuildWindow("인벤토리", new Vector2(1120f, 900f));
        float width = window.sizeDelta.x, y = 104f;
        y = Section(window, "부산물", false, y, width);
        y = Section(window, "디저트", true, y, width);

        // 맨 아래: 고른 디저트 팔기
        float bottom = window.sizeDelta.y - 142f;
        var bar = Picture("Sell Bar", window, "ui_panel", Color.white, 30f, bottom, width - 60f, 116f);
        if (selected == null)
        {
            Label("Hint", bar.transform, "디저트를 누르면 골드로 팔 수 있어요", 34, TextAnchor.MiddleCenter, 20f, 32f, width - 100f, 52f);
            return;
        }
        int count = Game.I.State.Items.Count(selected.id);
        Picture("Icon", bar.transform, selected.sprite, Color.white, 24f, 16f, 84f, 84f);
        Label("Name", bar.transform, selected.name, 38, TextAnchor.MiddleLeft, 124f, 14f, width - 600f, 50f);
        Label("Price", bar.transform, $"1개 {selected.sellPrice:N0} 골드", 30, TextAnchor.MiddleLeft, 124f, 62f, width - 600f, 40f);
        Button("1개 팔기", bar.transform, count > 0 ? Green : Gray, 34, width - 460f, 16f, 180f, 84f, () => Sell(1));
        Button("모두 팔기", bar.transform, count > 0 ? Active : Gray, 34, width - 270f, 16f, 180f, 84f, () => Sell(count));
    }

    float Section(Transform window, string title, bool dessert, float y, float width)
    {
        Label("Section " + title, window, title, 36, TextAnchor.MiddleLeft, 40f, y, 400f, 50f);
        y += 56f;
        const float Space = 14f;
        float cell = (width - 60f - Space * (Columns - 1)) / Columns;
        int n = 0;
        foreach (var item in Game.I.Config.items)
        {
            if (item.dessert != dessert) continue;
            var target = item;
            int count = Game.I.State.Items.Count(item.id);
            var box = Picture("Item " + item.name, window, "ui_panel", item == selected ? Active : Color.white,
                30f + n % Columns * (cell + Space), y + n / Columns * (214f + Space), cell, 214f);
            Picture("Icon", box.transform, item.sprite, count > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f), cell / 2f - 50f, 16f, 100f, 100f);
            Label("Name", box.transform, item.name, 28, TextAnchor.MiddleCenter, 8f, 118f, cell - 16f, 40f);
            Label("Count", box.transform, count.ToString("N0"), 40, TextAnchor.MiddleCenter, 8f, 154f, cell - 16f, 54f);
            if (dessert) Ui.Clickable(box, () => { selected = target; Draw(); });
            n++;
        }
        return y + Mathf.Ceil(n / (float)Columns) * (214f + Space) + 6f;
    }

    void Sell(int count)
    {
        var game = Game.I;
        int gold = game.State.Sell(selected, count);
        if (gold == 0) { game.Hud.Toast($"팔 {Korean.With(selected.name, "이", "가")} 없어요!"); return; }
        game.Sfx.Play(Sfx.Clip.Coin);
        game.Hud.Toast($"{selected.name} {count}개를 팔아 {gold:N0} 골드를 받았어요!");
        Draw();
    }

    public override void Open()
    {
        selected = null;
        base.Open();
    }

    protected override void Refresh()
    {
        base.Refresh();
        if (drawnVersion != Game.I.State.Items.Version) Draw();
    }
}
