using UnityEngine;

/// 칸에 놓이고, 배치 화면에서 끌어 옮길 수 있는 것 (경작지, 구조물)
public abstract class Placeable : MonoBehaviour
{
    public BuildingData Data { get; protected set; }
    public Vector2Int Cell { get; private set; }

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
        Game.I.Fx.Sparkles(TileGrid.Center(Cell), 14, 150f);
        Game.I.Sfx.Play(Sfx.Clip.Poof, 0.8f);
    }
}
