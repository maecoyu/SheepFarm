using System.Collections.Generic;
using UnityEngine;

/// 손님 주문판 규칙: 주문 만들기, 납품, 새로고침. 화면은 전혀 모릅니다.
public class OrderBook
{
    /// 주문 한 자리
    public class Slot
    {
        public OrderRecipe recipe; // null이면 새 손님을 기다리는 중
        public CustomerData customer;
        public string line;
        public readonly List<ItemCount> items = new List<ItemCount>();
        public float nextIn;      // 새 손님이 오기까지
        public float refreshIn;   // 새로고침을 다시 누를 수 있기까지
    }

    public readonly List<Slot> Slots = new List<Slot>();
    /// 주문이 바뀔 때마다 1씩 늘어남
    public int Version { get; private set; }

    readonly GameConfig config;
    readonly GameState state;

    public OrderBook(GameConfig config, GameState state)
    {
        this.config = config;
        this.state = state;
        for (int i = 0; i < config.orderSlots; i++) Slots.Add(new Slot());
        foreach (var slot in Slots) Fill(slot);
    }

    public void Tick(float seconds)
    {
        foreach (var slot in Slots)
        {
            slot.refreshIn = Mathf.Max(0f, slot.refreshIn - seconds);
            if (slot.recipe != null) continue;
            slot.nextIn -= seconds;
            if (slot.nextIn <= 0f) Fill(slot);
        }
    }

    /// 지금 만들 수 있는 디저트인지: 공방이 나무 단계로 열려 있고, 재료를 떨어뜨리는 양을 가지고 있어야 함
    public bool Available(string dessertId)
    {
        foreach (var workshop in config.workshops)
        {
            if (workshop.treeStage > state.Tree.Stage) continue;
            foreach (string id in workshop.recipes)
            {
                var recipe = config.Recipe(id);
                if (recipe.outputId == dessertId && state.Sheep.Records.Exists(s => s.owned && config.AttributeOf(s.attribute).toppingId == recipe.inputId)) return true;
            }
        }
        return false;
    }

    void Fill(Slot slot, OrderRecipe before = null)
    {
        var possible = new List<OrderRecipe>();
        foreach (var recipe in config.orderRecipes)
            if (recipe.items.Length > 0 && System.Array.TrueForAll(recipe.items, i => Available(i.id))) possible.Add(recipe);
        // 되도록 다른 자리나 방금 전과 다른 주문으로
        var fresh = possible.FindAll(r => r != before && !Slots.Exists(s => s != slot && s.recipe == r));
        if (fresh.Count == 0) fresh = possible.FindAll(r => r != before);
        if (fresh.Count == 0) fresh = possible;

        Version++;
        slot.items.Clear();
        slot.recipe = null;
        slot.nextIn = config.orderNextSeconds;
        if (fresh.Count == 0 || config.customers.Length == 0) return;

        slot.recipe = fresh[Random.Range(0, fresh.Count)];
        foreach (var item in slot.recipe.items) slot.items.Add(new ItemCount(item.id, Random.Range(item.min, item.max + 1)));
        var people = System.Array.FindAll(config.customers, c => !Slots.Exists(s => s.customer == c));
        if (people.Length == 0) people = config.customers;
        slot.customer = people[Random.Range(0, people.Length)];
        slot.line = slot.customer.lines.Length > 0 ? slot.customer.lines[Random.Range(0, slot.customer.lines.Length)] : "";
    }

    public bool CanDeliver(Slot slot) => slot.recipe != null && slot.items.TrueForAll(i => state.Items.Count(i.id) >= i.count);
    /// 바로 납품할 수 있는 주문의 수
    public int ReadyCount => Slots.FindAll(CanDeliver).Count;

    /// 지금 도감의 별에 맞춘 보상 골드. 별이 오르면 같이 올라 언제나 바로 납품보다 많음
    public int Gold(Slot slot)
    {
        float total = 0f;
        foreach (var item in slot.items) total += state.Desserts.Price(config.Item(item.id)) * item.count;
        return Mathf.CeilToInt(total * slot.recipe.bonus - 0.001f);
    }

    /// 납품하고 보상을 받음. 디저트 도감의 납품 수에도 더해짐. 모자라면 아무 일도 하지 않고 false
    public bool TryDeliver(Slot slot, out int gold, out int crystals)
    {
        gold = crystals = 0;
        if (!CanDeliver(slot)) return false;
        gold = Gold(slot);
        crystals = slot.recipe.crystals;
        foreach (var item in slot.items)
        {
            state.Items.TryTake(item.id, item.count);
            state.Desserts.Deliver(config.Item(item.id), item.count, out int fromStars);
            crystals += fromStars;
        }
        state.AddGold(gold);
        state.AddCrystal(crystals);
        state.AddPieces(slot.recipe.pieces);
        slot.recipe = null;
        slot.customer = null;
        slot.nextIn = config.orderNextSeconds;
        Version++;
        return true;
    }

    /// 다른 주문으로 바꿈. 방금 바꿨으면 false
    public bool TryRefresh(Slot slot)
    {
        if (slot.recipe == null || slot.refreshIn > 0f) return false;
        Fill(slot, slot.recipe);
        slot.refreshIn = config.orderRefreshSeconds;
        return true;
    }
}
