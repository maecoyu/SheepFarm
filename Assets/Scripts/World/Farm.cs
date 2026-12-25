using System.Collections.Generic;
using UnityEngine;

/// 목장 전체: 바닥, 소품, 밭, 양, 카메라 이동과 확대/축소, 땅 개간
[DefaultExecutionOrder(-40)] // 카메라가 먼저 움직인 뒤에 연출·정보창이 위치를 잡도록
public class Farm : MonoBehaviour
{
    public static readonly Color ChocoWool = new Color(0.72f, 0.54f, 0.45f);

    // ---- 배치. 숫자를 바꾸면 위치가 바뀝니다. (화면 가운데가 0,0 / 왼쪽에 양, 오른쪽에 밭)
    static readonly Vector2 Pasture = new Vector2(-4.75f, -0.8f);
    const float PastureScale = 1.05f;
    static readonly Vector2 FieldArea = new Vector2(4.75f, -0.95f);
    public const float FieldScale = 0.7f;
    const int Rows = 3; // 밭은 Rows × Rows 칸
    const float PropScale = 0.75f;
    public const float BalloonY = 2.4f;

    public readonly List<Field> Fields = new List<Field>();
    public readonly List<Sheep> Flock = new List<Sheep>();
    public SkyBalloon Balloon { get; private set; }
    readonly List<Vector2> props = new List<Vector2>();

    ScreenLayout screen;
    const float PanMargin = 2.5f; // 기본 배율에서 카메라를 옮길 수 있는 거리
    Vector2 pan;
    bool recentering;
    float zoomTarget = 1f;  // 휠로 정한 배율. 화면이 부드럽게 따라감
    Vector2 zoomAnchor;     // 확대/축소하는 동안 제자리에 있어야 하는 화면 위치

    public void Init()
    {
        screen = Game.I.Screen;
        BuildGround();

        var pasture = NewSprite("Pasture", transform, "pasture", -3500).transform;
        pasture.localPosition = Pasture + new Vector2(0f, 0.15f) * PastureScale;
        pasture.localScale = Vector3.one * PastureScale;
        AddProp("barn", new Vector2(-7.9f, 1.1f));
        AddProp("stall", new Vector2(0.5f, 1.4f));
        AddProp("tree", new Vector2(2.5f, 1.5f));
        AddProp("tree", new Vector2(8.7f, 1.0f));
        AddProp("lollipop", new Vector2(0.2f, -3.6f));

        BuildFields();

        AddSheep("Milk Sheep", Color.white, new Vector2(-0.35f, 0.05f));
        // 초코 양 전용 그림이 나오기 전까지는 같은 양의 털만 초코색으로 물들임
        AddSheep("Choco Sheep", ChocoWool, new Vector2(0.35f, -0.05f));

        Balloon = NewChild("Balloon", transform).AddComponent<SkyBalloon>();
        Balloon.Init();
        MoveCamera();
    }

    void AddProp(string sprite, Vector2 position)
    {
        props.Add(position);
        var prop = NewSprite(sprite, transform, sprite, OrderFor(position.y)).transform;
        prop.localPosition = position;
        prop.localScale = Vector3.one * PropScale;
    }

    /// 마름모 칸을 Rows × Rows 로 깔기. 처음에는 모두 황무지
    void BuildFields()
    {
        for (int row = 0; row < Rows; row++)
        for (int col = 0; col < Rows; col++)
        {
            int depth = row + col;
            var field = NewChild($"Field {row * Rows + col + 1}", transform).AddComponent<Field>();
            var offset = new Vector2((col - row) * 2.18f, (Rows - 1 - depth) * 1.09f);
            field.transform.localPosition = FieldArea + offset * FieldScale;
            field.transform.localScale = Vector3.one * FieldScale;
            field.Init(depth);
            Fields.Add(field);
        }
    }

    void AddSheep(string name, Color wool, Vector2 spot)
    {
        var sheep = NewChild(name, transform).AddComponent<Sheep>();
        sheep.Init(this, wool, spot);
        Flock.Add(sheep);
    }

    void BuildGround()
    {
        var parent = NewChild("Ground", transform).transform;
        var light = new Color(0.78f, 0.92f, 0.67f);
        var dark = new Color(0.74f, 0.89f, 0.62f);
        // 가장 멀리 축소해도 빈 곳이 보이지 않도록 마름모 타일을 넉넉하게 깔기
        for (int row = -16; row <= 16; row++)
        for (int col = -7; col <= 7; col++)
        {
            bool odd = (row & 1) != 0;
            var tile = NewSprite("Tile", parent, "tile_ground", -4000);
            tile.color = odd ? dark : light;
            tile.transform.localPosition = new Vector3(col * 4.4f + (odd ? 2.2f : 0f), row * 1.1f, 0f);
        }
    }

    void Update()
    {
        if (recentering)
        {
            float k = 1f - Mathf.Exp(-10f * Time.deltaTime);
            pan = Vector2.Lerp(pan, Vector2.zero, k);
            screen.SetZoom(Mathf.Lerp(screen.Zoom, 1f, k));
            if (pan.sqrMagnitude < 0.0001f && Mathf.Abs(screen.Zoom - 1f) < 0.001f)
            {
                pan = Vector2.zero;
                screen.SetZoom(1f);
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

    // ---------------------------------------------------------------- 밭 & 개간

    /// 개간할 땅을 고르는 중인지
    public bool Reclaiming { get; private set; }
    public int OwnedFields => Fields.FindAll(f => f.State != FieldState.Wild).Count;

    /// 다음 땅의 가격. 모두 개간했으면 -1
    public int NextLandPrice
    {
        get
        {
            var prices = Game.I.Config.landPrices;
            int owned = OwnedFields;
            if (owned >= Fields.Count) return -1;
            // 가격표가 밭 개수보다 짧으면 마지막 가격을 계속 사용
            return prices.Length == 0 ? 0 : prices[Mathf.Min(owned, prices.Length - 1)];
        }
    }

    public void StartReclaim()
    {
        Reclaiming = true;
        Recenter();
        Game.I.Hud.ShowReclaimGuide(true);
    }

    public void StopReclaim()
    {
        Reclaiming = false;
        Game.I.Hud.ShowReclaimGuide(false);
    }

    /// 고른 땅을 개간. 골드는 이때 빠져나가고, 이어서 무엇을 심을지 물어봄
    public void ReclaimField(Field field)
    {
        int price = NextLandPrice;
        StopReclaim();
        if (price < 0 || !Game.I.State.TrySpend(price)) return;
        field.Reclaim();
        Game.I.Seeds.OpenPlant(field);
    }

    public Field FieldAt(Vector2 world)
    {
        foreach (var field in Fields)
            if (field.Contains(world, 1f)) return field;
        return null;
    }

    // ---------------------------------------------------------------- 양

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

    /// 양이 서 있을 수 있는 자리인지: 울타리·밭·건물 위와 목장 바깥은 안 됨
    public bool CanStand(Vector2 world)
    {
        if (world != ClampToFarm(world)) return false;
        var spot = PastureSpot(world);
        float fence = Mathf.Abs(spot.x) + Mathf.Abs(spot.y);
        if (fence > PastureInside && fence < 1.2f) return false;
        var d = (world - FieldArea) / FieldScale;
        if (Mathf.Abs(d.x) / 2.1f + Mathf.Abs(d.y) / 1.05f < Rows + 0.4f) return false;
        foreach (var prop in props)
            if (Mathf.Abs(world.x - prop.x) < 0.9f && Mathf.Abs(world.y - prop.y) < 0.3f) return false;
        return true;
    }

    static Vector2 ClampToFarm(Vector2 world) => new Vector2(Mathf.Clamp(world.x, -8.8f, 8.8f), Mathf.Clamp(world.y, -3.9f, 2.6f));

    /// 이 자리에서 가장 가까운, 양을 내려놓을 수 있는 자리
    public Vector2 LandingSpot(Vector2 world, Sheep sheep)
    {
        world = ClampToFarm(world);
        if (IsFree(world, sheep)) return world;
        for (float r = 0.2f; r < 9f; r += 0.2f)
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
            if (sheep.ExpectedFullness < best.ExpectedFullness) best = sheep;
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

    /// 확대한 채로 양을 화면 끝까지 끌고 가면 그쪽으로 화면을 밀어 줌
    public void EdgeScroll(Vector2 pixel)
    {
        if (screen.Zoom <= 1f) return;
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

    static float ClampZoom(float zoom) => Mathf.Clamp(zoom, Game.I.Config.zoomMin, Game.I.Config.zoomMax);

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

    /// 확대했을 때는 화면이 좁아진 만큼 더 멀리 옮길 수 있음 (볼 수 있는 땅의 끝은 기본 배율과 같음)
    void ClampPan()
    {
        var half = screen.HalfView;
        var extra = Vector2.Max(half * screen.Zoom - half, Vector2.zero);
        float x = PanMargin + extra.x, y = PanMargin + extra.y;
        pan = new Vector2(Mathf.Clamp(pan.x, -x, x), Mathf.Clamp(pan.y, -y, y));
    }

    /// 카메라를 목장 전체가 보이는 원래 위치와 배율로 되돌림
    public void Recenter() => recentering = true;

    void StopRecentering()
    {
        if (!recentering) return;
        recentering = false;
        zoomTarget = screen.Zoom;
    }

    // ---------------------------------------------------------------- 도우미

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
