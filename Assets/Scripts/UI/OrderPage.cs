using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// 손님 주문판: 디저트를 묶음으로 납품하고, 바로 납품할 때보다 많은 보상을 받음
public class OrderPage : Page
{
    class Card
    {
        public OrderBook.Slot slot;
        public Text waiting, refresh;
        public Image refreshButton;
    }

    static readonly Color Red = new Color(0.85f, 0.3f, 0.25f);

    readonly List<Card> cards = new List<Card>();
    int drawnOrders, drawnItems;

    OrderBook Orders => Game.I.State.Orders;
    GameConfig Config => Game.I.Config;

    protected override void Build()
    {
        cards.Clear();
        drawnOrders = Orders.Version;
        drawnItems = Game.I.State.Items.Version;

        const float CardHeight = 372f, Space = 18f, Margin = 32f, Top = 108f;
        int columns = Portrait ? 1 : 2;
        int rows = Mathf.CeilToInt(Orders.Slots.Count / (float)columns);
        var window = BuildWindow("손님 주문판", new Vector2(Portrait ? 1010f : 1540f, Top + rows * (CardHeight + Space) + 16f));
        float width = window.sizeDelta.x;
        Picture("Piece Icon", window, "icon_piece", Color.white, width - 420f, 22f, 64f, 64f);
        Label("Pieces", window, $"뽑기권 조각 {Game.I.State.TicketPieces}/{Config.piecesPerTicket}", 34, TextAnchor.MiddleLeft, width - 346f, 28f, 260f, 52f);

        // 자리가 모자라면(가로로 아주 긴 화면) 넘겨 볼 수 있게
        var list = ScrollList("Orders", false, window);
        Ui.Place(list.viewport, TopLeft, TopLeft, new Vector2(0f, -Top), new Vector2(width, window.sizeDelta.y - Top - 16f));
        float cell = (width - Margin * 2f - Space * (columns - 1)) / columns;
        for (int i = 0; i < Orders.Slots.Count; i++)
            BuildCard(i, list.content, Margin + i % columns * (cell + Space), i / columns * (CardHeight + Space), cell, CardHeight);
        SetLength(list, rows * (CardHeight + Space));
    }

    void BuildCard(int index, Transform parent, float x, float y, float width, float height)
    {
        var slot = Orders.Slots[index];
        var card = new Card { slot = slot };
        cards.Add(card);
        bool waiting = slot.recipe == null, ready = Orders.CanDeliver(slot);
        var panel = Picture("Order " + (index + 1), parent, "ui_panel", waiting ? Gray : ready ? new Color(0.88f, 0.98f, 0.78f) : Color.white, x, y, width, height).transform;
        if (waiting)
        {
            card.waiting = Label("Waiting", panel, "", 38, TextAnchor.MiddleCenter, 30f, height / 2f - 60f, width - 60f, 120f);
            return;
        }

        Picture("Customer", panel, slot.customer.sprite, Color.white, 20f, 14f, 124f, 124f);
        Label("Name", panel, slot.customer.name, 38, TextAnchor.MiddleLeft, 156f, 22f, 200f, 52f);
        Tag("Bonus", panel, $"골드 +{Mathf.RoundToInt((slot.recipe.bonus - 1f) * 100f)}%", Active, 364f, 26f, 144f, 44f);
        Label("Line", panel, slot.line, 30, TextAnchor.MiddleLeft, 156f, 80f, width - 180f, 46f);
        card.refreshButton = Button("새로고침", panel, new Color(0.78f, 0.9f, 1f), 30, width - 182f, 18f, 160f, 60f, () => Refresh(slot));
        card.refresh = card.refreshButton.GetComponentInChildren<Text>();

        // 필요한 디저트: 가진 수 / 필요한 수
        float box = (width - 44f - 16f) / 2f;
        for (int i = 0; i < slot.items.Count; i++)
        {
            var need = slot.items[i];
            var item = Config.Item(need.id);
            int have = Game.I.State.Items.Count(need.id);
            var row = Picture("Need " + item.name, panel, "ui_fill", new Color(0.97f, 0.9f, 0.8f), 22f + i * (box + 16f), 146f, box, 96f).transform;
            Picture("Icon", row, item.sprite, Color.white, 10f, 8f, 80f, 80f);
            Label("Name", row, item.name, 30, TextAnchor.MiddleLeft, 98f, 6f, box - 108f, 42f);
            var count = Label("Count", row, $"{Mathf.Min(have, need.count)}/{need.count}개", 34, TextAnchor.MiddleLeft, 98f, 46f, box - 108f, 44f);
            count.color = have >= need.count ? new Color(0.25f, 0.55f, 0.2f) : Red;
        }

        float left = 22f;
        void Reward(string name, string icon, string text, float length)
        {
            Picture(name + " Icon", panel, icon, Color.white, left, 274f, 56f, 56f);
            Label(name, panel, text, 38, TextAnchor.MiddleLeft, left + 62f, 276f, length, 54f);
            left += 62f + length + 8f;
        }
        Reward("Gold", "coin", Orders.Gold(slot).ToString("N0"), 100f);
        if (slot.recipe.crystals > 0) Reward("Crystal", "crystal", "+" + slot.recipe.crystals, 50f);
        if (slot.recipe.pieces > 0) Reward("Piece", "icon_piece", "+" + slot.recipe.pieces, 50f);
        Button("납품하기", panel, ready ? Green : Gray, 40, width - 242f, 258f, 220f, 92f, () => Deliver(slot));
    }

    void Deliver(OrderBook.Slot slot)
    {
        var game = Game.I;
        if (slot.recipe == null) return;
        string customer = slot.customer.name;
        int pieces = slot.recipe.pieces, tickets = game.State.DrawTickets, stars = game.State.Desserts.TotalStars;
        if (!Orders.TryDeliver(slot, out int gold, out int crystals))
        {
            game.Hud.Toast("디저트가 모자라요. 공방에서 더 만들어 주세요!");
            return;
        }
        game.Sfx.Play(Sfx.Clip.Fanfare);
        string message = $"{Korean.With(customer, "이", "가")} 기뻐해요! {gold:N0} 골드";
        if (crystals > 0) message += $", 크리스탈 +{crystals}";
        if (game.State.DrawTickets > tickets) message += ", 양 뽑기권 완성!";
        else if (pieces > 0) message += $", 조각 +{pieces}";
        if (game.State.Desserts.TotalStars > stars) message += " 도감 별도 올랐어요!";
        game.Hud.Toast(message);
        Draw();
    }

    void Refresh(OrderBook.Slot slot)
    {
        if (!Orders.TryRefresh(slot)) { Game.I.Hud.Toast($"{Mathf.CeilToInt(slot.refreshIn)}초 뒤에 다시 바꿀 수 있어요!"); return; }
        Draw();
    }

    protected override void Refresh()
    {
        base.Refresh();
        if (drawnOrders != Orders.Version || drawnItems != Game.I.State.Items.Version) Draw();
        foreach (var card in cards)
        {
            if (card.waiting != null) SetText(card.waiting, $"새 손님이 오고 있어요!\n{Mathf.CeilToInt(Mathf.Max(0f, card.slot.nextIn))}초");
            if (card.refresh == null) continue;
            bool wait = card.slot.refreshIn > 0f;
            SetText(card.refresh, wait ? $"{Mathf.CeilToInt(card.slot.refreshIn)}초" : "새로고침");
            card.refreshButton.color = wait ? Gray : new Color(0.78f, 0.9f, 1f);
        }
    }

    static void SetText(Text text, string value)
    {
        if (text.text != value) text.text = value;
    }
}
