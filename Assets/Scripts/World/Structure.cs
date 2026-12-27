using UnityEngine;

/// 헛간·가판대·나무 같은 구조물 1개. 그 자체로는 장식이고, 디저트 공방은 Workshop.
public class Structure : Placeable
{
    // 규격(Docs/ArtGuide.md)이 생기기 전의 그림이라 크기와 높이를 따로 맞춤
    public const float Scale = 0.75f;
    public static readonly Vector2 Offset = new Vector2(0f, -0.25f);

    protected SpriteRenderer picture;
    float popTime = 99f;

    /// 그림의 발이 닿는 자리 (양이 피해 다니는 기준)
    public Vector2 Foot => FootAt(Cell);
    protected virtual Vector2 FootAt(Vector2Int cell) => TileGrid.Center(cell) + Offset;
    protected virtual float BaseScale => Scale;

    /// 양이 서 있을 수 없는 자리인지
    public virtual bool Blocks(Vector2 world) => Mathf.Abs(world.x - Foot.x) < 0.9f && Mathf.Abs(world.y - Foot.y) < 0.3f;

    public virtual void Init(BuildingData data, Vector2Int cell)
    {
        Data = data;
        picture = Farm.NewSprite("Picture", transform, data.sprite, 0);
        transform.localScale = Vector3.one * BaseScale;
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
    public virtual bool Contains(Vector2 world) => Hit(world, Cell, picture.sprite);

    public static bool Hit(Vector2 world, Vector2Int cell, Sprite sprite)
    {
        var center = TileGrid.Center(cell);
        if (TileGrid.Distance(world, center) <= 1f) return true;
        var d = world - center - Offset;
        var size = sprite.bounds.size * Scale;
        return Mathf.Abs(d.x) < size.x * 0.4f && d.y > 0f && d.y < size.y * 0.95f;
    }

    protected virtual void Update()
    {
        if (popTime > 1f) return;
        popTime += Time.deltaTime;
        float pop = popTime < 0.5f ? Mathf.Sin(popTime * 25f) * 0.12f * (1f - popTime * 2f) : 0f;
        transform.localScale = new Vector3(1f + pop, 1f - pop, 1f) * BaseScale;
    }
}
