using System.Collections.Generic;
using UnityEngine;

/// 게임의 시작점. 재생(▶) 버튼을 누르면 자동으로 실행되어 목장·양·UI를 모두 만들어 줍니다.
public class Game : MonoBehaviour
{
    public static Game I { get; private set; }

    public GameConfig Config { get; private set; }
    public GameState State { get; private set; }
    public ScreenLayout Screen { get; private set; }
    public Farm Farm { get; private set; }
    public Hud Hud { get; private set; }
    public FxLayer Fx { get; private set; }
    public Sfx Sfx { get; private set; }
    public ShopPanel Shop { get; private set; }
    public BuildShop BuildShop { get; private set; }
    public SheepPage SheepPage { get; private set; }
    public WorkshopPage WorkshopPage { get; private set; }
    public InventoryPage InventoryPage { get; private set; }
    public TreePage TreePage { get; private set; }
    public DessertPage DessertPage { get; private set; }
    public OrderPage OrderPage { get; private set; }
    public PhotoMode Photo { get; private set; }
    readonly List<Page> pages = new List<Page>();
    public bool PageOpen => pages.Exists(p => p.IsOpen);
    public SeedTray Seeds { get; private set; }
    public FieldInfo Info { get; private set; }
    public LandInfo LandInfo { get; private set; }
    public BuildBar Build { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        // Main 씬 또는 아직 저장하지 않은 빈 씬에서만 실행 (나중에 다른 씬을 만들어도 방해되지 않도록)
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (scene != "Main" && scene != "") return;
        new GameObject("Game").AddComponent<Game>();
    }

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;

        Config = Resources.Load<GameConfig>("GameConfig");
        if (Config == null) Config = ScriptableObject.CreateInstance<GameConfig>();
        State = new GameState(Config);

        // 순서 중요: 화면 틀 → UI → 연출 → 목장
        Sfx = gameObject.AddComponent<Sfx>();
        Screen = gameObject.AddComponent<ScreenLayout>();
        Screen.Init();
        Hud = gameObject.AddComponent<Hud>();
        Hud.Init();
        Fx = gameObject.AddComponent<FxLayer>();
        Fx.Init(Screen.Frame);
        Farm = gameObject.AddComponent<Farm>();
        Farm.Init();
        // 창(팝업)은 연출보다 위에 보여야 하므로 나중에 만듦
        Info = gameObject.AddComponent<FieldInfo>();
        Info.Init();
        LandInfo = gameObject.AddComponent<LandInfo>();
        LandInfo.Init();
        gameObject.AddComponent<LandMarkers>().Init();
        Seeds = gameObject.AddComponent<SeedTray>();
        Seeds.Init();
        Build = gameObject.AddComponent<BuildBar>();
        Build.Init();
        Shop = AddPage<ShopPanel>();
        BuildShop = AddPage<BuildShop>();
        SheepPage = AddPage<SheepPage>();
        WorkshopPage = AddPage<WorkshopPage>();
        InventoryPage = AddPage<InventoryPage>();
        TreePage = AddPage<TreePage>();
        DessertPage = AddPage<DessertPage>();
        OrderPage = AddPage<OrderPage>();
        Photo = gameObject.AddComponent<PhotoMode>();
        Photo.Init();
        gameObject.AddComponent<PointerController>();
        Hud.SelectTab(Hud.HomeTab);

        State.LeveledUp += OnLeveledUp;
        State.Sky.WeatherChanged += OnWeatherChanged;
    }

    T AddPage<T>() where T : Page
    {
        var page = gameObject.AddComponent<T>();
        page.Init();
        pages.Add(page);
        return page;
    }

    /// 큰 창은 한 번에 하나만
    public void ClosePages()
    {
        foreach (var page in pages) page.Close();
    }

    /// 디저트를 납품하고 골드를 받음. 도감의 별이 오르면 알려 줌
    public void Deliver(ItemData item, int count)
    {
        var book = State.Desserts;
        int stars = book.Stars(item.id), crystals = State.Crystal;
        bool bonus = book.HasBonus;
        int gold = State.Sell(item, count);
        if (gold == 0) { Hud.Toast($"납품할 {Korean.With(item.name, "이", "가")} 없어요!"); return; }
        if (book.Stars(item.id) == stars)
        {
            Sfx.Play(Sfx.Clip.Coin);
            Hud.Toast($"{item.name} {count}개를 납품하고 {gold:N0} 골드를 받았어요!");
            return;
        }
        Sfx.Play(Sfx.Clip.Fanfare);
        Hud.Toast(book.HasBonus && !bonus ? $"모든 디저트 별 {Config.dessertBonusStars}개! 이제 전부 {Config.dessertBonus * 100f:0.#}% 더 비싸게 팔려요!"
            : $"{item.name} 별 {book.Stars(item.id)}개! 이제 {book.Price(item):N0} 골드 (크리스탈 +{State.Crystal - crystals})");
    }

    void OnWeatherChanged()
    {
        if (PageOpen) return; // 보고 있던 창의 제목을 가리지 않도록
        Hud.Toast(WeatherNews());
    }

    /// "비가 내려요! 티 양이 좋아해요."
    public string WeatherNews()
    {
        var weather = State.Sky.Weather;
        var fans = new List<string>();
        foreach (var attribute in Config.attributes)
            if (attribute.favoriteWeather == weather) fans.Add(attribute.name);
        string news = Config.WeatherOf(weather).news;
        return fans.Count == 0 ? news : $"{news} {string.Join("·", fans)} 양이 좋아해요.";
    }

    void OnLeveledUp(int level)
    {
        string message = $"레벨 {level} 달성!";
        foreach (var crop in Config.crops)
            if (crop.unlockLevel == level) message += $" 새 작물 '{crop.name}' 해금!";
        Hud.Toast(message);
        Seeds.Refresh();
        Sfx.Play(Sfx.Clip.Fanfare);
    }

    /// 이 화면 좌표가 UI 위인지 (UI를 누를 때 뒤의 밭이 같이 반응하지 않도록)
    public bool UiBlocks(Vector2 pixel)
        => Photo.IsOpen ? Photo.Over(pixel) : PageOpen || Hud.Blocks(pixel) || Seeds.Over(pixel) || Info.Over(pixel) || LandInfo.Over(pixel) || Build.Over(pixel);

    /// 가이드 퀘스트 배너를 눌렀을 때
    public void OnQuestTapped()
    {
        var quest = State.Quest;
        var kind = quest.Kind;
        if (!quest.Advance())
        {
            ShowQuestHint(kind);
            return;
        }
        Sfx.Play(Sfx.Clip.Fanfare);
        Fx.CoinBurst(Fx.FromUi(Hud.QuestIcon), Config.questRewardGold, 8);
        if (kind == QuestKind.Gold) Fx.CrystalFly(Fx.FromUi(Hud.QuestIcon), Config.questRewardCrystal);
        State.AddExp(Config.questRewardExp);
    }

    /// 아직 진행 중인 퀘스트를 누르면 어디서 무엇을 해야 하는지 알려 줌
    void ShowQuestHint(QuestKind kind)
    {
        switch (kind)
        {
            case QuestKind.Build:
                BuildShop.Open();
                break;
            case QuestKind.Plant:
                Farm.Recenter();
                var empty = Farm.Fields.Find(f => f.State == FieldState.Empty);
                if (empty != null) Seeds.OpenPlant(empty);
                break;
            case QuestKind.Harvest:
                Farm.Recenter();
                Hud.Toast("다 자란 밭을 손가락으로 쓱 훑어 보세요!");
                break;
            default:
                Farm.Recenter();
                Hud.Toast("작물을 수확하면 양이 먹고 동전을 뿜어요!");
                break;
        }
    }
}
