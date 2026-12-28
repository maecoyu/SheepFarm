using UnityEngine;

/// 헛간·가판대·나무 같은 구조물 1개. 그 자체로는 장식이고, 디저트 공방은 Workshop.
public class Structure : Placeable
{
    // 규격(Docs/ArtGuide.md)이 생기기 전의 그림이라 크기와 높이를 따로 맞춤
    public const float Scale = 0.75f;
    public static readonly Vector2 Offset = new Vector2(0f, -0.25f);

    /// 규격대로 그린 그림(놀이 기구)은 크기와 높이를 맞출 필요가 없음
    static bool Standard(BuildingData data) => data.play != PlayKind.None;
    public static float ScaleOf(BuildingData data) => Standard(data) ? 1f : Scale;
    public static int SizeOf(BuildingData data) => Mathf.Max(1, data.size);
    /// 이 칸에 놓았을 때 그림의 발이 닿는 자리
    public static Vector2 FootOf(BuildingData data, Vector2Int cell) => TileGrid.Center(cell, SizeOf(data)) + (Standard(data) ? Vector2.zero : Offset);

    protected SpriteRenderer picture;
    SpriteRenderer lamp; // 밤에 켜지는 불빛
    float popTime = 99f;

    /// 그림의 발이 닿는 자리 (양이 피해 다니는 기준)
    public Vector2 Foot => FootAt(Cell);
    protected virtual Vector2 FootAt(Vector2Int cell) => FootOf(Data, cell);
    protected virtual float BaseScale => ScaleOf(Data);
    public override int Size => SizeOf(Data);

    /// 양이 서 있을 수 없는 자리인지
    public virtual bool Blocks(Vector2 world) => Standard(Data) ? TileGrid.Distance(world, Foot) < Size : Mathf.Abs(world.x - Foot.x) < 0.9f && Mathf.Abs(world.y - Foot.y) < 0.3f;

    public virtual void Init(BuildingData data, Vector2Int cell)
    {
        Data = data;
        picture = Farm.NewSprite("Picture", transform, data.sprite, 0);
        transform.localScale = Vector3.one * BaseScale;
        if (data.light > 0f)
        {
            lamp = Farm.NewSprite("Lamp", transform, "glow", SkyView.LightOrder);
            lamp.sharedMaterial = SkyView.LightMaterial;
            lamp.transform.localPosition = new Vector3(0f, data.lightHeight / BaseScale, 0f);
            lamp.transform.localScale = Vector3.one * (data.light * 2f / lamp.sprite.bounds.size.x / BaseScale);
        }
        MoveTo(cell);
    }

    public override void ShowAt(Vector2Int cell)
    {
        var foot = FootAt(cell);
        transform.localPosition = foot;
        picture.sortingOrder = Farm.OrderFor(foot.y);
    }

    public override void Placed()
    {
        base.Placed();
        popTime = 0f;
    }

    /// 바닥 칸이나 그림의 몸통을 눌렀는지
    public virtual bool Contains(Vector2 world) => Hit(world, Data, Cell, picture.sprite);

    public static bool Hit(Vector2 world, BuildingData data, Vector2Int cell, Sprite sprite)
    {
        int cells = SizeOf(data);
        if (TileGrid.Distance(world, TileGrid.Center(cell, cells)) <= cells) return true;
        var d = world - FootOf(data, cell);
        var size = (sprite.bounds.size + new Vector3(0f, sprite.bounds.min.y)) * ScaleOf(data); // 발보다 아래에 그려진 부분은 뺌
        return Mathf.Abs(d.x) < size.x * 0.4f && d.y > 0f && d.y < size.y * 0.95f;
    }

    protected virtual void Update()
    {
        if (lamp != null)
        {
            // 촛불처럼 아주 조금 일렁임
            float bright = Game.I.Farm.Sky.Light * (0.62f + 0.05f * Mathf.Sin(Time.time * 3.1f + Foot.x * 5f));
            lamp.enabled = bright > 0.01f;
            lamp.color = new Color(1f, 0.8f, 0.45f, bright);
        }
        if (popTime > 1f) return;
        popTime += Time.deltaTime;
        float pop = popTime < 0.5f ? Mathf.Sin(popTime * 25f) * 0.12f * (1f - popTime * 2f) : 0f;
        transform.localScale = new Vector3(1f + pop, 1f - pop, 1f) * BaseScale;
    }
}
