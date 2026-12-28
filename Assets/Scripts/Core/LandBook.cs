using System;
using System.Collections.Generic;
using UnityEngine;

/// Fog: 안개에 가려 아직 넓힐 수 없는 땅 / Locked: 숲으로 덮인 땅 / Expanding: 확장 중 / Ready: 다 됐고 눌러서 받기만 하면 됨 / Open: 쓸 수 있는 땅
public enum LotState { Fog, Locked, Expanding, Ready, Open }

/// 부지 한 곳 (3×3칸)
public class Lot
{
    /// 부지끼리의 자리 (0~3)
    public readonly Vector2Int Index;
    public LotState State;
    /// 확장이 끝날 때까지 남은 시간(초)
    public float SecondsLeft;

    /// 부지의 가운데 칸
    public Vector2Int CenterCell => LandBook.FirstCenter + Index * LandBook.LotSize;

    public Lot(Vector2Int index, LotState state) { Index = index; State = state; }
}

/// 땅 확장 규칙. 화면은 전혀 모릅니다.
/// 목장은 부지 4×4 = 16곳이고, 가운데 4곳은 처음부터 열려 있습니다.
/// 나머지 12곳은 안개에 덮여 있다가 구름솜 나무가 자랄 때마다 가까운 곳부터 걷힙니다.
public class LandBook
{
    public const int LotSize = 3, Count = 4;
    public static readonly Vector2Int FirstCenter = new Vector2Int(-5, -4);

    // 안개가 걷히는 순서: 오른쪽 → 왼쪽 → 위 → 아래, 네 귀퉁이는 나중에
    static readonly Vector2Int[] FogOrder =
    {
        new Vector2Int(2, 0), new Vector2Int(3, 1), new Vector2Int(1, 3), new Vector2Int(0, 2), new Vector2Int(1, 0), new Vector2Int(0, 1),
        new Vector2Int(3, 2), new Vector2Int(2, 3), new Vector2Int(3, 0), new Vector2Int(0, 3), new Vector2Int(0, 0), new Vector2Int(3, 3),
    };

    public readonly List<Lot> Lots = new List<Lot>();
    /// 부지의 상태가 바뀌었을 때
    public event Action<Lot> Changed;

    readonly GameConfig config;
    readonly TreeBook tree;
    int expanded; // 지금까지 시작한 확장 횟수. 비용이 순서대로 비싸짐

    public LandBook(GameConfig config, TreeBook tree)
    {
        this.tree = tree;
        this.config = config;
        for (int x = 0; x < Count; x++)
        for (int y = 0; y < Count; y++)
        {
            bool start = (x == 1 || x == 2) && (y == 1 || y == 2);
            Lots.Add(new Lot(new Vector2Int(x, y), start ? LotState.Open : LotState.Fog));
        }
        ClearFog();
        tree.Grown += ClearFog;
    }

    void ClearFog()
    {
        for (int i = 0; i < Mathf.Min(tree.Now.lots, FogOrder.Length); i++)
        {
            var lot = Lots.Find(l => l.Index == FogOrder[i]);
            if (lot.State == LotState.Fog) Set(lot, LotState.Locked);
        }
    }

    /// 나무가 몇 단계가 되면 이 땅의 안개가 걷히는지
    public int FogStage(Lot lot)
        => Array.FindIndex(config.treeStages, s => s.lots > Array.IndexOf(FogOrder, lot.Index)) + 1;

    public int OpenCount => Lots.FindAll(l => l.State == LotState.Open).Count;

    /// 이 칸이 들어 있는 부지. 목장 바깥이면 null
    public Lot LotAt(Vector2Int cell)
    {
        int x = cell.x - FirstCenter.x + 1, y = cell.y - FirstCenter.y + 1;
        if (x < 0 || y < 0 || x >= Count * LotSize || y >= Count * LotSize) return null;
        return Lots[x / LotSize * Count + y / LotSize];
    }

    public bool IsOpen(Vector2Int cell)
    {
        var lot = LotAt(cell);
        return lot != null && lot.State == LotState.Open;
    }

    /// 열린 땅과 맞닿아 있어 지금 확장할 수 있는지
    public bool CanExpand(Lot lot)
        => lot.State == LotState.Locked
           && Lots.Exists(l => l.State == LotState.Open && Mathf.Abs(l.Index.x - lot.Index.x) + Mathf.Abs(l.Index.y - lot.Index.y) == 1);

    /// 다음 확장의 비용과 시간
    public LandCost NextCost => config.landExpansions[Mathf.Min(expanded, config.landExpansions.Length - 1)];

    /// 비용을 내고 확장 시작. 할 수 없으면 아무것도 쓰지 않고 이유를, 성공하면 null을 돌려줌
    public string TryExpand(Lot lot, GameState state)
    {
        if (!CanExpand(lot)) return "열린 땅과 붙어 있는 곳부터 넓힐 수 있어요!";
        var cost = NextCost;
        foreach (var need in cost.items)
            if (state.Items.Count(need.id) < need.count) return Korean.With(config.Item(need.id).name, "이", "가") + " 부족해요!";
        if (!state.TrySpend(cost.gold)) return "골드가 부족해요!";
        foreach (var need in cost.items) state.Items.TryTake(need.id, need.count);

        expanded++;
        lot.SecondsLeft = cost.seconds;
        Set(lot, LotState.Expanding);
        return null;
    }

    public void Tick(float seconds)
    {
        foreach (var lot in Lots)
        {
            if (lot.State != LotState.Expanding) continue;
            lot.SecondsLeft -= seconds;
            if (lot.SecondsLeft <= 0f) Set(lot, LotState.Ready);
        }
    }

    /// 확장이 끝난 땅을 받아 쓸 수 있게 만듦
    public bool TryOpen(Lot lot)
    {
        if (lot.State != LotState.Ready) return false;
        Set(lot, LotState.Open);
        return true;
    }

    void Set(Lot lot, LotState state)
    {
        lot.State = state;
        Changed?.Invoke(lot);
    }
}
