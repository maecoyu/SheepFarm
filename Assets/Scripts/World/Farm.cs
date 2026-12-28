using System.Collections.Generic;
using UnityEngine;

/// 목장 전체: 바닥, 소품, 밭, 양, 카메라 이동과 확대/축소, 건설
[DefaultExecutionOrder(-40)] // 카메라가 먼저 움직인 뒤에 연출·정보창이 위치를 잡도록
public class Farm : MonoBehaviour
{
    // ---- 배치. 모두 칸(TileGrid) 단위입니다. (0,0)이 화면 가운데
    static readonly Vector2Int PastureCell = new Vector2Int(-2, 2); // 목초지(3×3칸)의 가운데 칸
    static readonly Vector2 Pasture = TileGrid.Center(PastureCell);
    const float PastureScale = TileGrid.Width * 3f / 8.2f;          // 그림 속 마름모의 폭이 8.2
    public const float FieldScale = 0.7f;                           // 밭 위의 작물·말풍선 크기
    public const float BalloonY = 2.4f;

    public readonly List<Field> Fields = new List<Field>();
    /// 목장에 나와 있는 양들. 공방에 배치됐거나 쉬는 양은 빠짐
    public readonly List<Sheep> Flock = new List<Sheep>();
    readonly Dictionary<SheepRecord, Sheep> sheepOf = new Dictionary<SheepRecord, Sheep>();
    public SkyBalloon Balloon { get; private set; }
    /// 시간대와 날씨의 모습
    public SkyView Sky { get; private set; }
    /// 목장의 중심인 구름솜 나무. 옮길 수는 있지만 하나뿐이고 없앨 수 없음
    public TreeHome Tree { get; private set; }
    public readonly List<Structure> Structures = new List<Structure>();
    /// 부지 16곳의 모습
    public readonly List<LotView> Lots = new List<LotView>();
    readonly HashSet<Vector2Int> blocked = new HashSet<Vector2Int>(); // 목초지가 차지한 칸

    ScreenLayout screen;
    const float PanMargin = 2.5f; // 기본 배율에서 카메라를 옮길 수 있는 거리
    Vector2 pan;
    bool recentering;
    Vector2 recenterTo;     // 부드럽게 옮겨 갈 자리
    float recenterZoom;
    float zoomTarget = 1f;  // 휠로 정한 배율. 화면이 부드럽게 따라감
    Vector2 zoomAnchor;     // 확대/축소하는 동안 제자리에 있어야 하는 화면 위치

    public void Init()
    {
        screen = Game.I.Screen;
        Catalog.Add(FieldProduct);
        Catalog.AddRange(Game.I.Config.workshops);
        Catalog.AddRange(Game.I.Config.structures);
        Catalog.AddRange(Game.I.Config.ornaments);
        Catalog.AddRange(Game.I.Config.playgrounds);
        Sky = NewChild("Sky View", transform).AddComponent<SkyView>();
        Sky.Init();
        BuildLand();
        for (int x = -1; x <= 1; x++)
        for (int y = -1; y <= 1; y++) blocked.Add(PastureCell + new Vector2Int(x, y));

        var pasture = NewSprite("Pasture", transform, "pasture", -3500).transform;
        pasture.localPosition = Pasture + new Vector2(0f, 0.15f) * PastureScale;
        pasture.localScale = Vector3.one * PastureScale;
        AddStructure("tree", new Vector2Int(-2, -2));
        AddStructure("tree", new Vector2Int(2, -2));
        AddStructure("lollipop", new Vector2Int(2, 2));
        Tree = NewChild("Home Tree", transform).AddComponent<TreeHome>();
        Tree.Init(new BuildingData("구름솜 나무", "tree_1", BuildCategory.Structure, 0, 1) { light = 2.4f, lightHeight = 2f }, Vector2Int.zero);
        Structures.Add(Tree);
        BuildGrid();

        var book = Game.I.State.Sheep;
        foreach (var record in book.Records)
            if (record.owned) AddSheep(record);
        book.Obtained += AddSheep;
        book.Moved += OnSheepMoved;

        Balloon = NewChild("Balloon", transform).AddComponent<SkyBalloon>();
        Balloon.Init();
        GoHome();
        wasPortrait = screen.Portrait;
        screen.Changed += OnScreenChanged;
    }

    /// 처음부터 놓여 있는 구조물
    void AddStructure(string sprite, Vector2Int cell)
        => Create(Catalog.Find(d => d.sprite == sprite) ?? new BuildingData(sprite, sprite, BuildCategory.Structure, 0, 1), cell);

    void Update()
    {
        Land.Tick(Time.deltaTime);
        Game.I.State.Tree.Tick(Time.deltaTime);
        Game.I.State.Sky.Tick(Time.deltaTime);
        Game.I.State.Orders.Tick(Time.deltaTime);
        if (recentering)
        {
            float k = 1f - Mathf.Exp(-10f * Time.deltaTime);
            pan = Vector2.Lerp(pan, recenterTo, k);
            screen.SetZoom(Mathf.Lerp(screen.Zoom, recenterZoom, k));
            if ((pan - recenterTo).sqrMagnitude < 0.0001f && Mathf.Abs(screen.Zoom - recenterZoom) < 0.001f)
            {
                pan = recenterTo;
                screen.SetZoom(recenterZoom);
                StopRecentering();
            }
        }
        else if (screen.Zoom != zoomTarget)
        {
            float next = Mathf.Lerp(screen.Zoom, zoomTarget, 1f - Mathf.Exp(-16f * Time.deltaTime));
            ApplyZoom(Mathf.Abs(next - zoomTarget) < 0.001f ? zoomTarget : next, zoomAnchor);
        }
        MoveCamera();
    }

    void MoveCamera()
        => screen.Cam.transform.position = new Vector3(pan.x, pan.y - Game.I.Hud.PlayAreaOffset / ScreenLayout.UiPerWorld / screen.Zoom, -10f);

    // ---------------------------------------------------------------- 땅

    static LandBook Land => Game.I.State.Land;

    void BuildLand()
    {
        screen.Cam.backgroundColor = LotView.Wild;
        foreach (var lot in Land.Lots)
        {
            var view = NewChild("Lot", transform).AddComponent<LotView>();
            view.Init(lot);
            Lots.Add(view);
        }
        Land.Changed += OnLandChanged;

        // 목장 바깥은 화면 끝까지 안개 낀 숲
        var forest = NewChild("Forest", transform).transform;
        for (int x = -16; x <= 16; x++)
        for (int y = -16; y <= 16; y++)
        {
            var cell = new Vector2Int(x, y);
            var spot = TileGrid.Center(cell);
            if ((x + y) % 2 == 0 && Mathf.Abs(spot.x) < 19f && Mathf.Abs(spot.y) < 13f && FarFromLand(cell)) LotView.Fog(forest, spot, 1.7f);
            if (Land.LotAt(cell) != null || Mathf.Abs(spot.x) > 19f || Random.value < 0.3f) continue;
            LotView.Plant(forest, spot, Random.value < 0.8f ? "wild_pine" : "wild_bush");
        }
    }

    /// 넓힐 수 있는 땅을 가리지 않도록 두 칸은 띄움
    static bool FarFromLand(Vector2Int cell)
    {
        for (int x = -2; x <= 2; x++)
        for (int y = -2; y <= 2; y++)
            if (Land.LotAt(cell + new Vector2Int(x, y)) != null) return false;
        return true;
    }

    void OnLandChanged(Lot changed)
    {
        foreach (var view in Lots)
        {
            if (view.Lot == changed && changed.State == LotState.Open) view.PlayOpen();
            view.Refresh();
        }
        if (Building) RefreshGrid();
    }

    /// 아직 열리지 않은 땅을 눌렀을 때. 그런 땅이 아니면 false
    public bool TapLand(Vector2 world)
    {
        var lot = Land.LotAt(TileGrid.CellAt(world));
        if (lot == null || lot.State == LotState.Open) return false;
        var game = Game.I;
        switch (lot.State)
        {
            case LotState.Ready:
                Land.TryOpen(lot);
                game.Sfx.Play(Sfx.Clip.Fanfare);
                game.Hud.Toast("새 땅이 열렸어요! 이제 여기에도 지을 수 있어요.");
                break;
            case LotState.Fog:
                game.Hud.Toast($"구름솜 나무가 {Land.FogStage(lot)}단계로 자라면 안개가 걷혀요!");
                break;
            case LotState.Expanding:
                game.Hud.Toast($"땅을 넓히는 중이에요. {CropData.TimeText(lot.SecondsLeft)} 남았어요!");
                break;
            default:
                if (Land.CanExpand(lot)) game.LandInfo.Show(Lots.Find(v => v.Lot == lot));
                else game.Hud.Toast("열린 땅과 붙어 있는 곳부터 넓힐 수 있어요!");
                break;
        }
        return true;
    }

    // ---------------------------------------------------------------- 건설

    public const string NoGold = "골드가 부족해요. 양에게 밥을 주고 동전을 모아 보세요!";

    /// 건설 화면에 나오는 상품들. 경작지 + GameConfig의 구조물
    public readonly List<BuildingData> Catalog = new List<BuildingData>();
    static readonly BuildingData FieldProduct = new BuildingData("경작지", "field_soil", BuildCategory.Farm, 0, 0); // 가격과 개수는 landPrices

    public int CountOf(BuildingData data)
        => data == FieldProduct ? Fields.Count : Structures.FindAll(s => s.Data == data).Count;
    public int MaxOf(BuildingData data)
    {
        if (data == FieldProduct) return Game.I.Config.landPrices.Length;
        int max = data.maxCount > 0 ? data.maxCount : Unlimited;
        return data.IsWorkshop ? Mathf.Min(max, Game.I.State.Tree.Now.workshopMax) : max;
    }
    public const int Unlimited = int.MaxValue;

    /// 아직 지을 수 없는 이유("나무 2단계", "별 3개"). 지을 수 있으면 null
    public string LockOf(BuildingData data)
    {
        var state = Game.I.State;
        if (state.Tree.Stage < data.treeStage) return $"나무 {data.treeStage}단계";
        if (!string.IsNullOrEmpty(data.dessertId) && state.Desserts.Stars(data.dessertId) < data.dessertStars) return $"도감 별 {data.dessertStars}개";
        return null;
    }

    /// 하나 더 지을 때의 가격. 더 지을 수 없으면 -1
    public int NextPrice(BuildingData data)
    {
        int count = CountOf(data);
        if (count >= MaxOf(data) || LockOf(data) != null) return -1;
        return data == FieldProduct ? Game.I.Config.landPrices[count] : data.price;
    }

    /// 배치 화면인지. 이때는 수확·심기 대신 경작지와 구조물을 놓거나 옮김
    public bool Building { get; private set; }
    /// 지금 놓으려는 상품. 옮기기만 하는 중이면 null
    public BuildingData Product { get; private set; }
    /// 이번 배치 화면에서 하나라도 설치했는지
    public bool PlacedAny { get; private set; }
    public bool CanInstall => Product != null && CanBuild(ghostCell, null, ProductSize);
    int ProductSize => Product != null ? Structure.SizeOf(Product) : 1;

    readonly Dictionary<Vector2Int, SpriteRenderer> gridTiles = new Dictionary<Vector2Int, SpriteRenderer>();
    SpriteRenderer cursor, ghost; // 놓일 칸 표시 (초록/빨강), 놓을 상품 미리보기
    Vector2Int ghostCell;
    GameObject grid;

    /// 배치 화면에서만 보이는 칸 표시
    void BuildGrid()
    {
        grid = NewChild("Build Grid", transform);
        for (int x = -10; x <= 10; x++)
        for (int y = -10; y <= 10; y++)
        {
            var cell = new Vector2Int(x, y);
            if (blocked.Contains(cell) || Land.LotAt(cell) == null) continue;
            var tile = NewTile("Cell", -3400, 0.94f);
            tile.transform.localPosition = TileGrid.Center(cell);
            tile.color = new Color(1f, 1f, 1f, 0.35f);
            gridTiles[cell] = tile;
        }
        cursor = NewTile("Cursor", 1900, 1f);
        ghost = NewSprite("Ghost", grid.transform, "field_soil", 1901);
        grid.SetActive(false);
    }

    SpriteRenderer NewTile(string name, int order, float size)
    {
        var tile = NewSprite(name, grid.transform, "tile_ground", order);
        tile.transform.localScale = Vector3.one * (TileGrid.Width / 4.42f * size); // 그림 속 마름모의 폭이 4.42
        return tile;
    }

    /// 배치 화면 열기. product가 null이면 옮기기만
    public void StartBuild(BuildingData product)
    {
        Game.I.Seeds.Close();
        Game.I.Info.Close();
        Game.I.LandInfo.Close();
        Product = product;
        PlacedAny = false;
        if (product != null)
        {
            ghost.sprite = Art.Get(product.sprite);
            ghost.transform.localScale = Vector3.one * (product == FieldProduct ? 1f : Structure.ScaleOf(product));
            var free = FreeCellNear(screen.Cam.transform.position);
            ghostCell = free ?? Vector2Int.zero;
            if (free == null) Game.I.Hud.Toast("빈자리가 모자라요. 놓인 것을 끌어 옮기거나 땅을 넓혀 주세요!");
        }
        SetBuilding(true);
    }

    public void StopBuild()
    {
        Product = null;
        SetBuilding(false);
    }

    /// [취소]/[완료]. 아무것도 설치하지 않고 취소했으면 다시 고를 수 있게 건설 화면으로
    public void LeaveBuild()
    {
        bool back = Product != null && !PlacedAny;
        StopBuild();
        if (back) Game.I.BuildShop.Open();
    }

    void SetBuilding(bool on)
    {
        Building = on;
        grid.SetActive(on);
        Game.I.Build.Show(on);
        Game.I.Hud.ShowBottom(!on);
        if (!on) return;
        RefreshGrid();
        ShowGhost();
    }

    void RefreshGrid()
    {
        foreach (var pair in gridTiles) pair.Value.enabled = CanBuild(pair.Key);
    }

    Vector2Int? FreeCellNear(Vector2 world)
    {
        Vector2Int? best = null;
        float bestDistance = float.MaxValue;
        foreach (var cell in gridTiles.Keys)
        {
            float distance = TileGrid.Distance(world, TileGrid.Center(cell));
            if (distance >= bestDistance || !CanBuild(cell, null, ProductSize)) continue;
            best = cell;
            bestDistance = distance;
        }
        return best;
    }

    void ShowCursor(Vector2Int cell, bool ok, int size = 1)
    {
        cursor.enabled = true;
        cursor.transform.localPosition = TileGrid.Center(cell, size);
        cursor.transform.localScale = Vector3.one * (TileGrid.Width / 4.42f * size);
        cursor.color = ok ? new Color(0.45f, 1f, 0.45f, 0.45f) : new Color(1f, 0.35f, 0.3f, 0.5f);
    }

    void ShowGhost()
    {
        cursor.enabled = ghost.enabled = Product != null;
        if (Product == null) return;
        bool ok = CanInstall;
        ShowCursor(ghostCell, ok, ProductSize);
        ghost.color = ok ? new Color(1f, 1f, 1f, 0.8f) : new Color(1f, 0.45f, 0.45f, 0.6f);
        ghost.transform.localPosition = Product == FieldProduct ? TileGrid.Center(ghostCell) : Structure.FootOf(Product, ghostCell);
    }

    public Vector2 GhostCenter => TileGrid.Center(ghostCell);

    public bool OnGhost(Vector2 world)
    {
        if (Product == null) return false;
        return Product == FieldProduct ? TileGrid.Distance(world, GhostCenter) <= 1f : Structure.Hit(world, Product, ghostCell, ghost.sprite);
    }

    public void MoveGhost(Vector2 world)
    {
        if (Product == null) return;
        ghostCell = TileGrid.CellAt(world);
        ShowGhost();
    }

    /// [설치]. 골드는 이때 빠져나감. 더 지을 수 있으면 이어서 놓고, 아니면 목장으로 돌아감
    public void Install()
    {
        if (Product == null) return;
        var game = Game.I;
        int price = NextPrice(Product);
        if (!CanInstall) { game.Hud.Toast("여기에는 놓을 수 없어요!"); return; }
        if (price < 0 || !game.State.TrySpend(price)) { game.Hud.Toast(NoGold); return; }

        Create(Product, ghostCell).Placed();
        PlacedAny = true;
        if (Product == FieldProduct) game.State.Quest.Report(QuestKind.Build, 1);
        AfterLayoutChanged();

        int next = NextPrice(Product);
        var free = FreeCellNear(TileGrid.Center(ghostCell));
        if (next < 0 || game.State.Gold < next || free == null)
        {
            string name = Product.name;
            StopBuild();
            game.Hud.Toast($"{name} 설치 완료!");
            return;
        }
        ghostCell = free.Value;
        ShowGhost();
    }

    Placeable Create(BuildingData data, Vector2Int cell)
    {
        var child = NewChild(data.name, transform);
        if (data == FieldProduct)
        {
            var field = child.AddComponent<Field>();
            field.Init(data, cell);
            Fields.Add(field);
            return field;
        }
        Structure structure;
        if (data.IsWorkshop)
        {
            var workshop = child.AddComponent<Workshop>();
            workshop.Attach(Game.I.State.AddWorkshop(data));
            structure = workshop;
        }
        else if (data.play != PlayKind.None) structure = child.AddComponent<Playground>();
        else structure = child.AddComponent<Structure>();
        structure.Init(data, cell);
        Structures.Add(structure);
        return structure;
    }

    /// 배치 화면에서 손가락 아래에 있는 경작지나 구조물. 겹쳐 있으면 앞에 있는 구조물
    public Placeable ItemAt(Vector2 world)
    {
        Placeable best = FieldAt(world);
        if (best != null) return best;
        // 큰 나무에 가려진 것도 바닥 칸을 누르면 집을 수 있도록 칸을 먼저 봄
        var cell = TileGrid.CellAt(world);
        best = Structures.Find(s => s.Covers(cell));
        if (best != null) return best;
        foreach (var structure in Structures)
            if (structure.Contains(world) && (best == null || structure.transform.position.y < best.transform.position.y)) best = structure;
        return best;
    }

    /// 끌고 있는 동안 놓일 칸을 보여 줌
    public void DragItem(Placeable item, Vector2 world)
    {
        var cell = TileGrid.CellAt(world);
        item.ShowAt(cell);
        ShowCursor(cell, CanBuild(cell, item), item.Size);
    }

    /// 이 칸에 놓을 수 있는지. moving: 지금 옮기는 중인 것 (자기 자리는 빈 칸으로 침)
    public bool CanBuild(Vector2Int cell, Placeable moving = null, int size = 1)
    {
        if (moving != null) size = moving.Size;
        for (int x = 0; x < size; x++)
        for (int y = 0; y < size; y++)
            if (!IsEmpty(cell + new Vector2Int(x, y), moving)) return false;
        return true;
    }

    bool IsEmpty(Vector2Int cell, Placeable moving)
        => Land.IsOpen(cell) && !blocked.Contains(cell)
           && !Fields.Exists(f => f != moving && f.Covers(cell)) && !Structures.Exists(s => s != moving && s.Covers(cell));

    /// 옮기던 것을 내려놓음. 놓을 수 없는 칸이면 원래 자리로. 심어 둔 작물은 그대로
    public void MoveItem(Placeable item, Vector2 world)
    {
        var cell = TileGrid.CellAt(world);
        if (cell != item.Cell && CanBuild(cell, item))
        {
            item.MoveTo(cell);
            item.Placed();
            AfterLayoutChanged();
        }
        else item.ShowAt(item.Cell);
        ShowGhost();
    }

    void AfterLayoutChanged()
    {
        RefreshGrid();
        // 무언가 놓인 자리에 서 있던 양은 비켜 줌
        foreach (var sheep in Flock)
            if (!CanStand(sheep.transform.position)) sheep.StepAside();
    }

    public Field FieldAt(Vector2 world)
    {
        foreach (var field in Fields)
            if (field.Contains(world, 1f)) return field;
        return null;
    }

    /// 손가락 아래의 공방. 겹쳐 있으면 앞에 있는 공방. bubble이면 완성 말풍선만 봄
    public Workshop WorkshopAt(Vector2 world, bool bubble = false)
    {
        Workshop best = null;
        foreach (var structure in Structures)
            if (structure is Workshop workshop && (bubble ? workshop.BubbleHit(world) : workshop.Contains(world)) && (best == null || workshop.Foot.y < best.Foot.y)) best = workshop;
        return best;
    }

    /// 손가락 아래의 놀이 기구
    public Playground PlaygroundAt(Vector2 world)
    {
        Playground best = null;
        foreach (var structure in Structures)
            if (structure is Playground toy && toy.Contains(world) && (best == null || toy.Foot.y < best.Foot.y)) best = toy;
        return best;
    }

    /// 비어 있는 놀이 기구 중 기분이 가장 오래 좋아지는 것. 없으면 null
    public Playground FreePlayground()
    {
        Playground best = null;
        foreach (var structure in Structures)
            if (structure is Playground toy && toy.Rider == null && (best == null || toy.Data.happySeconds > best.Data.happySeconds)) best = toy;
        return best;
    }
    public bool HasPlayground => Structures.Exists(s => s is Playground);

    /// 놀이 기구를 누르면 시무룩한 양부터, 같으면 가까운 양을 태움
    public void TapPlayground(Playground toy)
    {
        var hud = Game.I.Hud;
        if (toy.Rider != null) { hud.Toast($"{Korean.With(toy.Rider.Record.name, "이", "가")} 신나게 놀고 있어요!"); return; }
        Sheep best = null;
        foreach (var sheep in Flock)
        {
            if (sheep.Record.mood == Mood.Happy || !sheep.CanPlay) continue;
            if (best == null || sheep.Record.mood > best.Record.mood
                || sheep.Record.mood == best.Record.mood && (toy.Foot - (Vector2)sheep.transform.position).sqrMagnitude < (toy.Foot - (Vector2)best.transform.position).sqrMagnitude) best = sheep;
        }
        if (best == null) { hud.Toast("지금은 모두 기분이 좋아요!"); return; }
        best.GoPlay(toy, true);
        hud.Toast($"{Korean.With(best.Record.name, "이", "가")} {toy.Data.name}에 놀러 갔어요!");
    }

    /// 이 양의 모습. 아직 만나지 못했으면 null
    public Sheep SheepOf(SheepRecord record) => sheepOf.TryGetValue(record, out var sheep) ? sheep : null;

    // ---------------------------------------------------------------- 양

    // 목초지 안에는 네 마리까지만. 그 뒤에 온 양은 목장 여기저기에서 지냄
    static readonly Vector2[] PastureSpots = { new Vector2(-0.35f, 0.05f), new Vector2(0.35f, -0.05f), new Vector2(0f, -0.45f), new Vector2(0f, 0.35f) };

    void AddSheep(SheepRecord record)
    {
        var sheep = NewChild(record.name, transform).AddComponent<Sheep>();
        int number = sheepOf.Count;
        var spot = number < PastureSpots.Length ? PastureSpots[number]
            : PastureSpot(LandingSpot(new Vector2(Random.Range(-6f, 7f), Random.Range(-3.6f, 0.5f)), sheep));
        sheep.Init(this, record, spot);
        sheepOf[record] = sheep;
        if (record.Grazing) Flock.Add(sheep);
        else sheep.gameObject.SetActive(false);
    }

    /// 공방에 배치되거나 쉬러 가면 목장에서 사라지고, 나중에 돌아옴
    void OnSheepMoved(SheepRecord record)
    {
        var sheep = sheepOf[record];
        bool grazing = record.Grazing;
        Flock.Remove(sheep);
        if (grazing) Flock.Add(sheep);
        sheep.gameObject.SetActive(grazing);
        if (!grazing) return;
        if (!CanStand(sheep.transform.position)) sheep.StepAside();
        Game.I.Fx.Sparkles((Vector2)sheep.transform.position + new Vector2(0f, 1f), 8, 110f);
    }

    /// 목초지 안쪽 좌표(-1~1 마름모) → 월드 좌표
    public Vector2 PasturePoint(Vector2 spot)
        => Pasture + new Vector2(spot.x * 4.1f, spot.y * 2.05f) * PastureScale;

    /// 월드 좌표 → 목초지 안쪽 좌표. 울타리 바깥이면 |x| + |y| 가 1보다 큼
    public Vector2 PastureSpot(Vector2 world)
    {
        var d = (world - Pasture) / PastureScale;
        return new Vector2(d.x / 4.1f, d.y / 2.05f);
    }

    /// 목초지 안에서 양이 서 있을 수 있는 범위 (1 = 울타리)
    public const float PastureInside = 0.8f;

    /// 양이 서 있을 수 있는 자리인지: 울타리·밭·건물 위와 열리지 않은 땅은 안 됨
    public bool CanStand(Vector2 world)
    {
        if (!Land.IsOpen(TileGrid.CellAt(world))) return false;
        var spot = PastureSpot(world);
        float fence = Mathf.Abs(spot.x) + Mathf.Abs(spot.y);
        if (fence > PastureInside && fence < 1.2f) return false;
        foreach (var field in Fields)
            if (field.Contains(world, 1.3f)) return false;
        foreach (var structure in Structures)
            if (structure.Blocks(world)) return false;
        return true;
    }

    /// 이 자리에서 가장 가까운, 양을 내려놓을 수 있는 자리
    public Vector2 LandingSpot(Vector2 world, Sheep sheep)
    {
        if (IsFree(world, sheep)) return world;
        for (float r = 0.2f; r < 24f; r += 0.2f)
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12f;
                var p = world + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.5f) * r; // 바닥이 2:1로 누워 있으므로 세로는 절반
                if (IsFree(p, sheep)) return p;
            }
        return Pasture;
    }

    bool IsFree(Vector2 world, Sheep sheep)
    {
        if (!CanStand(world)) return false;
        foreach (var other in Flock)
            if (other != sheep && (PastureSpot(world) - other.Spot).magnitude < 0.3f) return false;
        return true;
    }

    /// 손가락 아래의 양. 겹쳐 있으면 앞에 있는 양
    public Sheep SheepAt(Vector2 world)
    {
        Sheep best = null;
        foreach (var sheep in Flock)
            if (sheep.Contains(world) && (best == null || sheep.transform.position.y < best.transform.position.y)) best = sheep;
        return best;
    }

    /// 가장 배고픈 양 (지금 날아가고 있는 먹이까지 계산)
    public Sheep HungriestSheep()
    {
        Sheep best = Flock[0];
        foreach (var sheep in Flock)
            if (sheep.ExpectedFullness / sheep.Need < best.ExpectedFullness / best.Need) best = sheep;
        return best;
    }

    // ---------------------------------------------------------------- 카메라

    public void Pan(Vector2 worldDelta)
    {
        StopRecentering();
        pan -= worldDelta;
        ClampPan();
        MoveCamera();
    }

    /// 땅이 화면보다 클 때 양이나 건물을 화면 끝까지 끌고 가면 그쪽으로 화면을 밀어 줌
    public void EdgeScroll(Vector2 pixel)
    {
        if (screen.Zoom <= HomeZoom && Land.OpenCount <= 4) return; // 처음 땅은 한 화면에 다 보임
        const float Band = 130f; // UI 단위
        var ui = screen.WorldToUi(screen.ScreenToWorld(pixel));
        float right = screen.Size.x / 2f - Band;
        float top = screen.Size.y / 2f - Hud.TopBarHeight - Band, bottom = -screen.Size.y / 2f + Hud.BottomHeight + Band;
        var push = new Vector2(
            Mathf.Clamp((ui.x - Mathf.Clamp(ui.x, -right, right)) / Band, -1f, 1f),
            Mathf.Clamp((ui.y - Mathf.Clamp(ui.y, bottom, top)) / Band, -1f, 1f));
        if (push != Vector2.zero) Pan(push * (-7f / screen.Zoom * Time.deltaTime));
    }

    /// 두 손가락: 손가락 움직임에 바로 붙어서 확대/축소
    public void Zoom(float factor, Vector2 anchorPixel)
    {
        StopRecentering();
        zoomTarget = ClampZoom(screen.Zoom * factor);
        ApplyZoom(zoomTarget, anchorPixel);
    }

    /// 마우스 휠: 뚝뚝 끊기지 않게 부드럽게 확대/축소
    public void ZoomSmooth(float factor, Vector2 anchorPixel)
    {
        StopRecentering();
        zoomTarget = ClampZoom(zoomTarget * factor);
        zoomAnchor = anchorPixel;
    }

    // 세로형은 화면이 좁으므로 기본 배율을 낮춰 목장 전체가 보이게 함
    const float PortraitZoom = 0.58f;
    float HomeZoom => screen.Portrait ? PortraitZoom : 1f;
    bool wasPortrait;

    float ClampZoom(float zoom) => Mathf.Clamp(zoom, Mathf.Min(Game.I.Config.zoomMin, HomeZoom), Game.I.Config.zoomMax);

    void OnScreenChanged()
    {
        if (screen.Portrait != wasPortrait) GoHome();
        wasPortrait = screen.Portrait;
        MoveCamera();
    }

    /// 원래 위치와 배율로 바로 이동
    void GoHome()
    {
        recentering = false;
        pan = Vector2.zero;
        zoomTarget = HomeZoom;
        screen.SetZoom(HomeZoom);
        MoveCamera();
    }

    /// anchorPixel 아래에 있던 땅이 확대/축소 뒤에도 같은 자리에 보이도록 카메라를 같이 옮김
    void ApplyZoom(float zoom, Vector2 anchorPixel)
    {
        var before = screen.ScreenToWorld(anchorPixel);
        screen.SetZoom(zoom);
        MoveCamera();
        pan += before - screen.ScreenToWorld(anchorPixel);
        ClampPan();
        MoveCamera();
    }

    /// 확대했을 때는 화면이 좁아진 만큼 더 멀리 옮길 수 있음 (볼 수 있는 땅의 끝은 배율과 상관없이 같음)
    void ClampPan()
    {
        var half = screen.HalfView;
        var extra = Vector2.Max(new Vector2(14.5f, 8f) - half, Vector2.zero); // 부지 16곳을 모두 볼 수 있는 범위
        float x = PanMargin + extra.x, y = PanMargin + extra.y;
        pan = new Vector2(Mathf.Clamp(pan.x, -x, x), Mathf.Clamp(pan.y, -y, y));
    }

    /// 카메라를 목장 전체가 보이는 원래 위치와 배율로 되돌림
    public void Recenter()
    {
        recentering = true;
        recenterTo = Vector2.zero;
        recenterZoom = HomeZoom;
    }

    /// 배율은 그대로 두고 이 자리가 화면 가운데에 오도록 부드럽게 옮김
    public void LookAt(Vector2 world)
    {
        recentering = true;
        recenterZoom = screen.Zoom;
        var before = pan;
        pan = world;
        ClampPan();
        recenterTo = pan;
        pan = before;
    }

    void StopRecentering()
    {
        if (!recentering) return;
        recentering = false;
        zoomTarget = screen.Zoom;
    }

    // ---------------------------------------------------------------- 도우미

    /// 말풍선·막대처럼 포토 모드에서 찍히지 않아야 하는 것들의 레이어 (유니티의 "UI" 레이어)
    public const int MarkerLayer = 5;
    public static void MarkOnly(GameObject target)
    {
        foreach (var child in target.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = MarkerLayer;
    }

    /// 아래쪽(앞)에 있는 것이 위에 그려지도록
    public static int OrderFor(float y) => -Mathf.RoundToInt(y * 100f);

    public static GameObject NewChild(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go;
    }

    public static SpriteRenderer NewSprite(string name, Transform parent, string sprite, int order)
    {
        var renderer = NewChild(name, parent).AddComponent<SpriteRenderer>();
        renderer.sprite = Art.Get(sprite);
        renderer.sortingOrder = order;
        return renderer;
    }
}

/// 월드 안에 떠 있는 작은 막대 (배고픔, 성장률)
public class WorldBar
{
    const float PixelSize = 0.1f; // "white" 그림 한 변의 월드 길이

    public readonly GameObject Root;
    readonly SpriteRenderer back, fill;
    readonly float width, height;

    public WorldBar(string name, Transform parent, float width, float height, Color color)
    {
        this.width = width;
        this.height = height;
        Root = Farm.NewChild(name, parent);
        back = Farm.NewSprite("Back", Root.transform, "white", 0);
        back.transform.localScale = new Vector3(width / PixelSize, height / PixelSize, 1f);
        back.color = Art.Outline;
        fill = Farm.NewSprite("Fill", Root.transform, "white", 0);
        fill.color = color;
        Farm.MarkOnly(Root);
    }

    public void Set(float ratio, int order)
    {
        ratio = Mathf.Clamp01(ratio);
        float inner = width - 0.1f;
        fill.transform.localScale = new Vector3(inner * ratio / PixelSize, (height - 0.1f) / PixelSize, 1f);
        fill.transform.localPosition = new Vector3(-inner * (1f - ratio) / 2f, 0f, 0f);
        back.sortingOrder = order;
        fill.sortingOrder = order + 1;
    }

    public Color Color { set => fill.color = value; }
}
