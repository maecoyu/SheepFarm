using UnityEngine;

/// 아이소메트릭(마름모) 격자. 칸 번호 ↔ 월드 좌표를 바꿔 줍니다.
/// x가 커지면 오른쪽 아래로, y가 커지면 왼쪽 아래로 한 칸씩 이동합니다.
public static class IsoGrid
{
    /// 마름모 한 칸의 가로·세로 절반 길이 (월드 단위)
    public const float HalfWidth = 1.5f, HalfHeight = 0.75f;
    /// 건설할 수 있는 땅: 가운데 칸에서 사방으로 Radius칸 (5면 11×11칸)
    public const int Radius = 5;

    static readonly Vector2Int[] Sides = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };
    public static Vector2Int[] Neighbors => Sides;

    public static Vector2 ToWorld(Vector2 cell)
        => new Vector2((cell.x - cell.y) * HalfWidth, -(cell.x + cell.y) * HalfHeight);

    public static Vector2Int ToCell(Vector2 world)
    {
        float across = world.x / HalfWidth, down = -world.y / HalfHeight;
        return new Vector2Int(Mathf.RoundToInt((down + across) / 2f), Mathf.RoundToInt((down - across) / 2f));
    }

    public static bool Inside(Vector2Int cell) => Mathf.Abs(cell.x) <= Radius && Mathf.Abs(cell.y) <= Radius;

    /// 화면 앞쪽(아래)에 있는 칸일수록 큰 값. 바닥에 깔리는 것들의 그리기 순서에 사용
    public static int Depth(Vector2Int cell) => (cell.x + cell.y + Radius * 2) * 2;
}
