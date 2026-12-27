using UnityEngine;

/// 목장 가운데의 구름솜 나무. 2×2칸을 차지하고, 단계가 오를수록 커집니다. 누르면 성장 창이 열립니다.
public class TreeHome : Structure
{
    // 그림(1024×1152) 속 나무의 폭과 높이. 단계 순서대로 (월드 단위)
    static readonly Vector2[] Bodies = { new Vector2(1.8f, 2.2f), new Vector2(2f, 2.4f), new Vector2(3.1f, 3.3f), new Vector2(4f, 4f), new Vector2(4.4f, 4.2f), new Vector2(4.4f, 4.4f) };

    static TreeBook Book => Game.I.State.Tree;
    static Vector2 Body => Bodies[Mathf.Min(Book.Stage, Bodies.Length) - 1];
    public static string SpriteOf(int stage) => "tree_" + Mathf.Clamp(stage, 1, Bodies.Length);

    SpriteRenderer shadow, bubble, icon;
    WorldBar bar;
    float nextSparkle;

    public override int Size => 2;
    protected override float BaseScale => 1f; // 규격(Docs/ArtGuide.md)에 맞춘 그림
    protected override Vector2 FootAt(Vector2Int cell) => TileGrid.Center(cell, Size);

    public override void Init(BuildingData data, Vector2Int cell)
    {
        shadow = Farm.NewSprite("Shadow", transform, "shadow", -2000);
        bubble = Farm.NewSprite("Bubble", transform, "bubble", 2000);
        bubble.transform.localScale = Vector3.one * 1.2f;
        icon = Farm.NewSprite("Icon", bubble.transform, "icon_upgrade", 2001);
        icon.transform.localPosition = new Vector3(0f, 0.62f, 0f);
        icon.transform.localScale = Vector3.one * 1.1f;
        bar = new WorldBar("Grow Bar", transform, 2.2f, 0.28f, new Color(1f, 0.62f, 0.72f));
        bar.Root.transform.localPosition = new Vector3(0f, -0.55f, 0f);
        Farm.MarkOnly(bubble.gameObject);
        base.Init(data, cell);
        ShowStage();
        Book.Grown += OnGrown;
    }

    void ShowStage()
    {
        picture.sprite = Art.Get(SpriteOf(Book.Stage));
        shadow.transform.localScale = new Vector3(Body.x * 0.85f, 1.3f, 1f);
        shadow.transform.localPosition = new Vector3(0f, -0.15f, 0f);
    }

    /// 줄기 둘레만 막음. 양이 나무 그늘에서 쉴 수 있도록
    public override bool Blocks(Vector2 world) => Mathf.Abs(world.x - Foot.x) < 0.8f && Mathf.Abs(world.y - Foot.y) < 0.35f;

    public override bool Contains(Vector2 world)
    {
        if (Covers(TileGrid.CellAt(world))) return true;
        var d = world - Foot;
        return Mathf.Abs(d.x) < Body.x * 0.45f && d.y > 0f && d.y < Body.y;
    }

    public void Tap()
    {
        if (!Finish()) Game.I.TreePage.Open();
    }

    /// 다 자랐으면 다음 단계로. 성장 창의 버튼도 이것을 씀
    public static bool Finish()
    {
        if (!Book.TryFinish()) return false;
        var now = Book.Now;
        Game.I.Sfx.Play(Sfx.Clip.Fanfare);
        Game.I.Hud.Toast($"{Korean.With(now.name, "으로", "로")} 자랐어요! 양 {now.flock}마리, 뽑기권 +{now.tickets}, 안개도 걷혔어요!");
        return true;
    }

    void OnGrown()
    {
        ShowStage();
        Placed();
        for (int i = 0; i < 6; i++)
            Game.I.Fx.Sparkles(Foot + new Vector2(Random.Range(-1.8f, 1.8f), Random.Range(0.5f, Body.y)), 8, 130f);
    }

    protected override void Update()
    {
        base.Update();
        bool building = Game.I.Farm.Building, growing = Book.State == TreeState.Growing;
        picture.color = new Color(1f, 1f, 1f, building ? 0.6f : 1f); // 배치 화면에서는 뒤의 칸이 비쳐 보이게

        // 바람에 살랑살랑. 자라는 중에는 조금 더 들썩임
        picture.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.1f) * 0.7f);
        float breath = Mathf.Sin(Time.time * (growing ? 5f : 1.7f)) * (growing ? 0.02f : 0.006f);
        picture.transform.localScale = new Vector3(1f - breath, 1f + breath, 1f);

        bar.Root.SetActive(growing);
        if (growing) bar.Set(Book.Progress, 1000);
        bool ready = Book.State == TreeState.Ready;
        bubble.enabled = icon.enabled = !building && (ready || Book.Problem(Game.I.State) == null);
        if (bubble.enabled)
        {
            icon.sprite = Art.Get(ready ? "icon_check" : "icon_upgrade");
            bubble.transform.localPosition = new Vector3(0f, Mathf.Min(Body.y, 3.1f) + 0.05f + Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 0.18f, 0f);
        }
        if (!growing && !ready || Time.time < nextSparkle) return;
        nextSparkle = Time.time + Random.Range(0.3f, 0.7f);
        Game.I.Fx.Sparkles(Foot + new Vector2(Random.Range(-0.5f, 0.5f) * Body.x, Random.Range(0.4f, Body.y)), 1, 20f);
    }
}
