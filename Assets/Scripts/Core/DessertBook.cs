using System.Collections.Generic;
using UnityEngine;

/// 디저트 도감 규칙: 납품한 개수가 쌓이면 별이 오르고, 별이 오르면 판매가가 오름. 화면은 전혀 모릅니다.
public class DessertBook
{
    public readonly List<ItemData> Desserts = new List<ItemData>();
    public int MaxStars => config.dessertStars.Length;

    readonly GameConfig config;
    readonly Dictionary<string, int> delivered = new Dictionary<string, int>();

    public DessertBook(GameConfig config)
    {
        this.config = config;
        foreach (var item in config.items)
            if (item.dessert) Desserts.Add(item);
    }

    /// 지금까지 납품한 개수. 땅을 넓히거나 나무를 키우는 데 쓴 것은 세지 않음
    public int Delivered(string id) => delivered.TryGetValue(id, out int count) ? count : 0;

    public int Stars(string id)
    {
        int count = Delivered(id), stars = 0;
        while (stars < MaxStars && count >= config.dessertStars[stars].delivered) stars++;
        return stars;
    }

    public int TotalStars
    {
        get
        {
            int total = 0;
            foreach (var item in Desserts) total += Stars(item.id);
            return total;
        }
    }

    /// 모든 디저트가 별 dessertBonusStars개를 넘으면 전체 판매가 보너스
    public bool HasBonus => Desserts.TrueForAll(d => Stars(d.id) >= config.dessertBonusStars);

    /// 지금 하나를 납품하면 받는 골드
    public int Price(ItemData item) => PriceAt(item, Stars(item.id));

    /// 별이 stars개일 때의 판매가
    public int PriceAt(ItemData item, int stars)
        => Mathf.FloorToInt(item.sellPrice * (stars == 0 ? 1f : config.dessertStars[stars - 1].price) * (HasBonus ? 1f + config.dessertBonus : 1f) + 0.501f);

    /// 납품을 기록하고 받을 골드를 돌려줌. 도중에 별이 오르면 그다음 것부터 오른 가격으로 침
    public int Deliver(ItemData item, int count, out int crystals)
    {
        int gold = 0;
        crystals = 0;
        for (int i = 0; i < count; i++)
        {
            int before = Stars(item.id);
            gold += Price(item);
            delivered[item.id] = Delivered(item.id) + 1;
            if (Stars(item.id) > before) crystals += config.dessertStars[before].crystals;
        }
        return gold;
    }
}
