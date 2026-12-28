using System;

/// Idle: 다음 단계를 준비하는 중 / Growing: 자라는 중 / Ready: 다 자랐고 눌러서 받기만 하면 됨
public enum TreeState { Idle, Growing, Ready }

/// 구름솜 나무의 성장 규칙. 화면은 전혀 모릅니다.
/// 나무의 단계가 풀어놓을 수 있는 양의 수, 안개가 걷히는 땅, 공방의 종류·개수·레벨을 정합니다.
public class TreeBook
{
    /// 1부터 시작
    public int Stage { get; private set; } = 1;
    public TreeState State { get; private set; }
    public float SecondsLeft { get; private set; }

    public TreeStage Now => config.treeStages[Stage - 1];
    /// 다음 단계. 끝까지 자랐으면 null
    public TreeStage Next => Stage < config.treeStages.Length ? config.treeStages[Stage] : null;
    /// 자라는 정도 (0~1)
    public float Progress => State == TreeState.Ready ? 1f : State == TreeState.Growing ? 1f - SecondsLeft / Math.Max(0.01f, Next.seconds) : 0f;

    /// 한 단계 자랐을 때
    public event Action Grown;

    readonly GameConfig config;

    public TreeBook(GameConfig config) { this.config = config; }

    /// 지금 키울 수 없는 이유. 키울 수 있으면 null
    public string Problem(GameState state)
    {
        if (Next == null) return "나무가 끝까지 자랐어요!";
        if (State != TreeState.Idle) return "나무가 자라는 중이에요!";
        if (state.Desserts.TotalStars < Next.stars) return $"디저트 도감의 별이 {Next.stars}개 필요해요!";
        foreach (var need in Next.items)
            if (state.Items.Count(need.id) < need.count) return Korean.With(config.Item(need.id).name, "이", "가") + " 부족해요!";
        return state.Gold < Next.gold ? "골드가 부족해요!" : null;
    }

    /// 비용을 내고 키우기 시작. 할 수 없으면 아무것도 쓰지 않고 이유를, 성공하면 null을 돌려줌
    public string TryGrow(GameState state)
    {
        string problem = Problem(state);
        if (problem != null) return problem;
        state.TrySpend(Next.gold);
        foreach (var need in Next.items) state.Items.TryTake(need.id, need.count);
        SecondsLeft = Next.seconds;
        State = TreeState.Growing;
        return null;
    }

    public void Tick(float seconds)
    {
        if (State != TreeState.Growing) return;
        SecondsLeft -= seconds;
        if (SecondsLeft <= 0f) State = TreeState.Ready;
    }

    /// 다 자란 나무를 받아 다음 단계로
    public bool TryFinish()
    {
        if (State != TreeState.Ready) return false;
        Stage++;
        State = TreeState.Idle;
        Grown?.Invoke();
        return true;
    }
}
