using UnityEngine;

/// 칸에 놓이고, 배치 화면에서 끌어 옮길 수 있는 것 (경작지, 구조물)
public abstract class Placeable : MonoBehaviour
{
    public BuildingData Data { get; protected set; }
    /// 놓인 칸. 여러 칸을 차지하면 그중 맨 뒤 칸
    public Vector2Int Cell { get; private set; }
    /// 가로세로 몇 칸을 차지하는지
    public virtual int Size => 1;

    public bool Covers(Vector2Int cell)
        => cell.x >= Cell.x && cell.y >= Cell.y && cell.x < Cell.x + Size && cell.y < Cell.y + Size;

    public void MoveTo(Vector2Int cell)
    {
        Cell = cell;
        ShowAt(cell);
    }

    /// 옮기는 동안 잠깐 다른 칸에 보여 줌 (자리는 아직 바뀌지 않음)
    public abstract void ShowAt(Vector2Int cell);

    /// 땅에 놓인 순간의 연출
    public virtual void Placed()
    {
        Game.I.Fx.Sparkles(TileGrid.Center(Cell, Size), 14 * Size, 150f * Size);
        Game.I.Sfx.Play(Sfx.Clip.Poof, 0.8f);
    }
}
