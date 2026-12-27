using System.Collections.Generic;

/// 부산물과 디저트의 개수
public class Inventory
{
    readonly Dictionary<string, int> counts = new Dictionary<string, int>();

    readonly HashSet<string> found = new HashSet<string>();

    /// 한 번이라도 가져 본 적이 있는지
    public bool Found(string id) => found.Contains(id);

    /// 내용이 바뀔 때마다 1씩 늘어남. 화면이 다시 그릴 때를 아는 데 씀
    public int Version { get; private set; }

    public Inventory(GameConfig config)
    {
        foreach (var item in config.items)
        {
            counts[item.id] = item.startCount;
            if (item.startCount > 0) found.Add(item.id);
        }
    }

    public int Count(string id) => counts.TryGetValue(id, out int count) ? count : 0;

    public void Add(string id, int amount)
    {
        counts[id] = Count(id) + amount;
        if (amount > 0) found.Add(id);
        Version++;
    }

    /// 충분하면 꺼내고 true, 모자라면 아무 일도 하지 않고 false
    public bool TryTake(string id, int amount)
    {
        if (amount <= 0 || Count(id) < amount) return false;
        Add(id, -amount);
        return true;
    }
}
