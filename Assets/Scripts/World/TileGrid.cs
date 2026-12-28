using UnityEngine;

/// 목장의 아이소메트릭 칸. 밭과 건물은 모두 이 칸에 맞춰 놓입니다.
/// 1칸 = 가로 2.56 × 세로 1.28 마름모 = 그림으로는 512 × 256 픽셀 (Docs/ArtGuide.md 참고)
public static class TileGrid
{
    public const float Width = 2.56f, Height = 1.28f;
    /// (0,0) 칸의 가운데
    static readonly Vector2 Origin = new Vector2(0f, -0.6f);

    /// x가 커지면 오른쪽 아래, y가 커지면 왼쪽 아래
    public static Vector2 Center(Vector2Int cell)
        => Origin + new Vector2((cell.x - cell.y) * Width / 2f, -(cell.x + cell.y) * Height / 2f);

    /// size×size칸을 차지하는 것의 가운데. cell은 그중 맨 뒤 칸
    public static Vector2 Center(Vector2Int cell, int size) => Center(cell) - new Vector2(0f, Height / 2f * (size - 1));

    public static Vector2Int CellAt(Vector2 world)
    {
        var d = world - Origin;
        float a = d.x / (Width / 2f), b = -d.y / (Height / 2f);
        return new Vector2Int(Mathf.RoundToInt((a + b) / 2f), Mathf.RoundToInt((b - a) / 2f));
    }

    /// 칸 가운데에서 떨어진 정도. 1이면 칸의 테두리
    public static float Distance(Vector2 world, Vector2 center)
        => Mathf.Abs(world.x - center.x) / (Width / 2f) + Mathf.Abs(world.y - center.y) / (Height / 2f);
}
