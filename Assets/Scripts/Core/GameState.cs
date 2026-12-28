using System;
using System.Collections.Generic;

/// 골드·결정·경험치 같은 "숫자"만 담당합니다. 화면 연출은 전혀 모릅니다.
public class GameState
{
    public int Gold { get; private set; }
    public int Crystal { get; private set; }
    public int Level { get; private set; } = 1;
    public int Exp { get; private set; }
    public int ExpToNext => Math.Max(1, config.expPerLevel * Level);
    public QuestTracker Quest { get; }
    public Inventory Items { get; }
    public SheepBook Sheep { get; }
    public LandBook Land { get; }
    public TreeBook Tree { get; }
    public DessertBook Desserts { get; }
    public SkyState Sky { get; }
    public OrderBook Orders { get; }
    /// 양 뽑기권. 뽑을 때 골드보다 먼저 씀
    public int DrawTickets { get; private set; }
    /// 양 뽑기권 조각. 모두 모으면 뽑기권이 됨
    public int TicketPieces { get; private set; }
    /// 지어진 공방들의 생산 대기열
    public readonly List<Production> Workshops = new List<Production>();

    public event Action<int> LeveledUp;

    readonly GameConfig config;

    public GameState(GameConfig config)
    {
        this.config = config;
        Gold = config.startGold;
        Quest = new QuestTracker(config);
        Items = new Inventory(config);
        Tree = new TreeBook(config);
        Desserts = new DessertBook(config);
        Sky = new SkyState(config);
        Sheep = new SheepBook(config, Tree, Sky);
        Orders = new OrderBook(config, this);
        Land = new LandBook(config, Tree);
        Tree.Grown += () => DrawTickets += Tree.Now.tickets;
    }

    /// 새로 지은 공방. id는 "milk_workshop_1"처럼 같은 건물끼리 번호가 붙음
    public Production AddWorkshop(BuildingData building)
    {
        int number = Workshops.FindAll(w => w.Building == building).Count + 1;
        var production = new Production($"{building.id}_{number}", building, config, this);
        Workshops.Add(production);
        return production;
    }

    public Production Workshop(string id) => Workshops.Find(w => w.Id == id);

    /// 양을 한 번 뽑는 값을 냄. 뽑기권이 있으면 그것부터
    public bool TryPayDraw()
    {
        if (DrawTickets == 0) return TrySpend(config.drawGold);
        DrawTickets--;
        return true;
    }

    /// 디저트를 납품하고 받은 골드를 돌려줌. 팔 수 없으면 0
    public int Sell(ItemData item, int count)
    {
        if (!item.dessert || !Items.TryTake(item.id, count)) return 0;
        int gold = Desserts.Deliver(item, count, out int crystals);
        AddGold(gold);
        AddCrystal(crystals);
        return gold;
    }

    public void AddGold(int amount)
    {
        Gold += amount;
        Quest.Report(QuestKind.Gold, amount);
    }

    /// 골드가 충분하면 쓰고 true, 모자라면 아무 일도 하지 않고 false
    public bool TrySpend(int amount)
    {
        if (Gold < amount) return false;
        Gold -= amount;
        return true;
    }

    public void AddCrystal(int amount) => Crystal += amount;

    public void AddPieces(int amount)
    {
        TicketPieces += amount;
        int need = Math.Max(1, config.piecesPerTicket);
        DrawTickets += TicketPieces / need;
        TicketPieces %= need;
    }

    public void AddExp(int amount)
    {
        Exp += amount;
        while (Exp >= ExpToNext)
        {
            Exp -= ExpToNext;
            Level++;
            LeveledUp?.Invoke(Level);
        }
    }
}

public enum QuestKind { Build, Plant, Harvest, Feed, Gold }

/// 항상 1개의 목표만 보여 주는 가이드 퀘스트.
/// 처음에는 경작지 놓기 → 심기를 안내하고, 그 뒤로는 수확 → 급여 → 골드를 무한 반복합니다.
public class QuestTracker
{
    public QuestKind Kind { get; private set; } = QuestKind.Build;
    public int Loop { get; private set; }
    public bool Done => Progress >= Target;

    // 안내용 퀘스트는 순서보다 먼저 해 버려도 인정 (안 그러면 진행이 막힐 수 있음)
    bool IsTutorial => Kind == QuestKind.Build || Kind == QuestKind.Plant;
    public int Progress => Math.Min(Target, IsTutorial ? totals[(int)Kind] : progress);

    readonly GameConfig config;
    readonly int[] totals = new int[5];
    int progress;

    public QuestTracker(GameConfig config) { this.config = config; }

    public int Target
    {
        get
        {
            // 한 바퀴 돌 때마다 목표가 기본값만큼 늘어나되, 5배에서 멈춤
            int step = Math.Min(Loop + 1, 5);
            switch (Kind)
            {
                case QuestKind.Harvest: return Math.Max(1, config.questHarvest * step);
                case QuestKind.Feed: return Math.Max(1, config.questFeed * step);
                case QuestKind.Gold: return Math.Max(1, config.questGold * step);
                default: return 1;
            }
        }
    }

    public string Title
    {
        get
        {
            switch (Kind)
            {
                case QuestKind.Build: return "건설에서 경작지 놓기";
                case QuestKind.Plant: return "빈 밭에 작물 심기";
                case QuestKind.Harvest: return $"작물 {Target}회 수확하기";
                case QuestKind.Feed: return $"양에게 밥 {Target}회 주기";
                default: return $"골드 {Target} 모으기";
            }
        }
    }

    public string Icon
    {
        get
        {
            switch (Kind)
            {
                case QuestKind.Build: return "icon_shovel";
                case QuestKind.Plant: return "sprout";
                case QuestKind.Harvest: return "crop_strawberry";
                case QuestKind.Feed: return "heart";
                default: return "coin";
            }
        }
    }

    public void Report(QuestKind kind, int amount)
    {
        totals[(int)kind] += amount;
        if (kind == Kind) progress += amount;
    }

    /// 완료된 퀘스트를 닫고 다음 목표로 넘어갑니다. 완료 전이면 false.
    public bool Advance()
    {
        if (!Done) return false;
        progress = 0;
        if (Kind == QuestKind.Gold) { Kind = QuestKind.Harvest; Loop++; }
        else Kind++;
        return true;
    }
}
