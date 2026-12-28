using UnityEngine;
using UnityEngine.UI;

/// 넓힐 수 있는 땅을 누르면 뜨는 창: 필요한 재화(보유/필요), 걸리는 시간, [확장하기]
public class LandInfo : MonoBehaviour
{
    const float Card = 150f, Space = 18f, ButtonWidth = 480f, ButtonHeight = 112f, Gap = 96f;

    /// 지금 창이 열려 있는 땅. 닫혀 있으면 null
    public Lot Lot { get; private set; }

    RectTransform root;
    Image button;
    Vector2 center;
    int drawnGold, drawnItems;

    public void Init()
    {
        root = Ui.Rect("Land Info", Game.I.Screen.Frame);
        root.gameObject.SetActive(false);
    }

    public void Show(LotView view)
    {
        Lot = view.Lot;
        center = view.Center;
        Draw();
        root.gameObject.SetActive(true);
        Update();
    }

    public void Close()
    {
        Lot = null;
        root.gameObject.SetActive(false);
    }

    public bool Over(Vector2 pixel)
    {
        if (Lot == null) return false;
        foreach (RectTransform child in root)
            if (Ui.Contains(child, pixel)) return true;
        return false;
    }

    void Draw()
    {
        foreach (Transform child in root)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        var game = Game.I;
        var cost = game.State.Land.NextCost;
        drawnGold = game.State.Gold;
        drawnItems = game.State.Items.Version;

        int cards = cost.items.Length + 1;
        float width = Mathf.Max(ButtonWidth, cards * (Card + Space) - Space);
        Ui.Place(root, Ui.Center, Ui.Center, Vector2.zero, new Vector2(width, Card + Gap + ButtonHeight));

        bool enough = CostCard(0, cards, "coin", game.State.Gold, cost.gold);
        for (int i = 0; i < cost.items.Length; i++)
        {
            var need = cost.items[i];
            enough &= CostCard(i + 1, cards, game.Config.Item(need.id).sprite, game.State.Items.Count(need.id), need.count);
        }

        var bottom = new Vector2(0.5f, 0f);
        button = Ui.TextButton("확장하기", root, enough ? new Color(0.65f, 0.9f, 0.52f) : new Color(0.82f, 0.79f, 0.75f), 44, Expand, out var label);
        Ui.Place(button.rectTransform, bottom, bottom, Vector2.zero, new Vector2(ButtonWidth, ButtonHeight));
        Ui.Place(label.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(210f, 60f));
        var left = new Vector2(0f, 0.5f);
        var clock = Ui.Image("Clock", button.transform, "icon_clock", Color.white);
        Ui.Place(clock.rectTransform, left, left, new Vector2(18f, 0f), new Vector2(72f, 72f));
        var time = Ui.Text("Time", button.transform, 38, TextAnchor.MiddleCenter, Art.Outline);
        time.text = CropData.TimeText(cost.seconds);
        Ui.Place(time.rectTransform, left, left, new Vector2(94f, 0f), new Vector2(136f, 50f));
        var line = Ui.Image("Line", button.transform, "white", new Color(0.36f, 0.23f, 0.16f, 0.35f));
        Ui.Place(line.rectTransform, left, Ui.Center, new Vector2(244f, 0f), new Vector2(4f, 60f));
    }

    /// 재화 하나. 충분하면 true
    bool CostCard(int index, int count, string sprite, int have, int need)
    {
        var top = new Vector2(0.5f, 1f);
        var card = Ui.Image("Cost " + sprite, root, "ui_panel", Art.Cream);
        Ui.Place(card.rectTransform, top, top, new Vector2((index - (count - 1) / 2f) * (Card + Space), 0f), new Vector2(Card, Card));
        var icon = Ui.Image("Icon", card.transform, sprite, Color.white);
        icon.preserveAspect = true;
        Ui.Place(icon.rectTransform, top, top, new Vector2(0f, -14f), new Vector2(84f, 84f));
        var text = Ui.Text("Amount", card.transform, 32, TextAnchor.MiddleCenter, have >= need ? Art.Outline : new Color(0.85f, 0.2f, 0.15f));
        text.text = sprite == "coin" ? need.ToString("N0") : $"{have}/{need}";
        Ui.Place(text.rectTransform, new Vector2(0.5f, 0f), Ui.Center, new Vector2(0f, 32f), new Vector2(Card - 16f, 40f));
        return have >= need;
    }

    void Expand()
    {
        var game = Game.I;
        var lot = Lot;
        string problem = game.State.Land.TryExpand(lot, game.State);
        if (problem != null) { game.Hud.Toast(problem); return; }
        Close();
        game.Sfx.Play(Sfx.Clip.Poof, 0.8f);
        game.Hud.Toast($"땅을 넓히기 시작했어요! ({CropData.TimeText(lot.SecondsLeft)})");
    }

    void Update()
    {
        if (Lot == null) return;
        var game = Game.I;
        if (drawnItems != game.State.Items.Version || (drawnGold != game.State.Gold && Affords(drawnGold) != Affords(game.State.Gold))) Draw();

        // 땅 가운데에 맞추되 화면(위·아래 UI) 밖으로 나가지 않게
        var screen = game.Screen;
        var half = root.sizeDelta / 2f;
        var p = screen.WorldToUi(center);
        float maxX = screen.Size.x / 2f - half.x - 24f;
        float maxY = screen.Size.y / 2f - Hud.TopBarHeight - Hud.Gap * 2f - half.y;
        float minY = -screen.Size.y / 2f + Hud.BottomHeight + Hud.Gap * 2f + half.y;
        root.anchoredPosition = new Vector2(Mathf.Clamp(p.x, -maxX, maxX), Mathf.Clamp(p.y, minY, maxY));
    }

    static bool Affords(int gold) => gold >= Game.I.State.Land.NextCost.gold;
}
