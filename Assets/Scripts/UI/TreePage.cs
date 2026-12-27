using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// 구름솜 나무의 성장 창: 지금 단계, 다음 단계에서 좋아지는 것, 필요한 별과 재화, [키우기]
public class TreePage : Page
{
    static readonly Color Pink = new Color(1f, 0.8f, 0.86f), Blue = new Color(0.78f, 0.9f, 1f), Red = new Color(0.85f, 0.2f, 0.15f);

    string drawnState;
    UiBar bar;
    Text time;

    TreeBook Tree => Game.I.State.Tree;
    GameConfig Config => Game.I.Config;

    protected override void Build()
    {
        drawnState = StateKey();
        bar = null;
        time = null;
        var window = BuildWindow("구름솜 나무", Portrait ? new Vector2(1010f, 1340f) : new Vector2(1500f, 930f));
        float width = window.sizeDelta.x;

        // 나무 그림과 이름. 가로형은 왼쪽 전체, 세로형은 위쪽
        float picture = Portrait ? 440f : 540f;
        Picture("Back", window, "ui_panel", new Color(0.87f, 0.94f, 0.72f), 40f, 104f, picture, picture);
        Picture("Tree", window, TreeHome.SpriteOf(Tree.Stage), Color.white, 56f, 116f, picture - 32f, picture - 24f);
        float side = Portrait ? 510f : 40f, sideWidth = Portrait ? width - 550f : picture;
        float y = Portrait ? 124f : 660f;
        Label("Stage", window, $"{Tree.Stage}단계  {Tree.Now.name}", 48, TextAnchor.MiddleCenter, side, y, sideWidth, 64f);
        Label("Stars", window, $"디저트 도감의 별 {Game.I.State.Desserts.TotalStars}개", 34, TextAnchor.MiddleCenter, side, y + 66f, sideWidth, 46f);
        y += 132f;
        float half = Portrait ? sideWidth : (sideWidth - 20f) / 2f;
        Button("디저트 도감", window, Pink, 40, side, y, half, 100f, () => Game.I.DessertPage.Open());
        Button("나무 옮기기", window, Blue, 40, Portrait ? side : side + half + 20f, Portrait ? y + 116f : y, half, 100f, Move);

        float x = Portrait ? 40f : 620f, w = width - x - 40f;
        y = BuildBenefits(window, x, Portrait ? 566f : 104f, w);
        BuildGrow(window, x, y + 14f, w);
    }

    // ---------------------------------------------------------------- 좋아지는 것

    float BuildBenefits(Transform window, float x, float y, float width)
    {
        var now = Tree.Now;
        var next = Tree.Next ?? now;
        var opens = new List<string>();
        foreach (var workshop in Config.workshops)
            if (workshop.treeStage == Tree.Stage + 1) opens.Add(workshop.name);
        Row("sheep_icon", "풀어놓는 양", Change(now.flock, next.flock, "마리"));
        Row("wild_bush", "안개 걷힌 땅", Change(now.lots, next.lots, "곳"));
        Row("icon_build", "종류별 공방 수", Change(now.workshopMax, next.workshopMax, "개"));
        Row("icon_upgrade", "공방 최고 레벨", Change(now.workshopLevel, next.workshopLevel, ""));
        Row("icon_star", "새로 열리는 공방", opens.Count > 0 ? string.Join(", ", opens) : "-");
        return y;

        void Row(string icon, string label, string value)
        {
            var row = Picture("Row " + label, window, "ui_fill", new Color(0.95f, 0.88f, 0.78f), x, y, width, 66f).transform;
            Picture("Icon", row, icon, Color.white, 16f, 7f, 52f, 52f);
            Label("Label", row, label, 34, TextAnchor.MiddleLeft, 84f, 8f, width * 0.45f, 50f);
            Label("Value", row, value, 36, TextAnchor.MiddleRight, width * 0.5f, 8f, width * 0.5f - 26f, 50f);
            y += 76f;
        }
    }

    static string Change(int now, int next, string unit) => now == next ? $"{now}{unit}" : $"{now} → {next}{unit}";

    // ---------------------------------------------------------------- 키우기

    void BuildGrow(Transform window, float x, float y, float width)
    {
        var next = Tree.Next;
        if (next == null)
        {
            Label("Max", window, "나무가 끝까지 자랐어요!", 44, TextAnchor.MiddleCenter, x, y + 100f, width, 70f);
            return;
        }
        if (Tree.State != TreeState.Idle)
        {
            bool ready = Tree.State == TreeState.Ready;
            time = Label("Time", window, "", 40, TextAnchor.MiddleCenter, x, y + 20f, width, 60f);
            bar = new UiBar("Bar", window, new Color(1f, 0.62f, 0.72f));
            Ui.Place(bar.Root, TopLeft, TopLeft, new Vector2(x, -y - 96f), new Vector2(width, 48f));
            Button(ready ? "다 자랐어요!" : "자라는 중", window, ready ? Green : Gray, 46, x, y + 222f, width, 112f, Finish);
            return;
        }

        var state = Game.I.State;
        Label("Need", window, $"{next.name}까지 필요한 것", 36, TextAnchor.MiddleCenter, x, y, width, 50f);
        int count = next.items.Length + 2;
        const float Card = 144f, Space = 16f;
        float left = x + (width - count * (Card + Space) + Space) / 2f;
        Cost(0, "icon_star", state.Desserts.TotalStars, next.stars, $"{state.Desserts.TotalStars}/{next.stars}");
        Cost(1, "coin", state.Gold, next.gold, next.gold.ToString("N0"));
        for (int i = 0; i < next.items.Length; i++)
        {
            var need = next.items[i];
            int have = state.Items.Count(need.id);
            Cost(i + 2, Config.Item(need.id).sprite, have, need.count, $"{have}/{need.count}");
        }
        Button($"키우기  ({CropData.TimeText(next.seconds)})", window, Tree.Problem(state) == null ? Green : Gray, 46, x, y + 222f, width, 112f, Grow);

        void Cost(int index, string sprite, int have, int need, string text)
        {
            var card = Picture("Cost " + sprite, window, "ui_panel", Color.white, left + index * (Card + Space), y + 58f, Card, Card).transform;
            Picture("Icon", card, sprite, Color.white, 32f, 12f, 80f, 80f);
            var amount = Label("Amount", card, text, 32, TextAnchor.MiddleCenter, 8f, 94f, Card - 16f, 42f);
            if (have < need) amount.color = Red;
        }
    }

    void Grow()
    {
        var game = Game.I;
        string problem = Tree.TryGrow(game.State);
        if (problem == null) game.Sfx.Play(Sfx.Clip.Poof, 0.8f);
        game.Hud.Toast(problem ?? $"나무가 쑥쑥 자라기 시작했어요! ({CropData.TimeText(Tree.SecondsLeft)})");
        Draw();
    }

    /// 자라는 모습이 보이도록 창을 닫음
    void Finish()
    {
        if (Tree.State != TreeState.Ready) { Game.I.Hud.Toast("조금만 기다려 주세요!"); return; }
        Close();
        Game.I.Farm.Recenter();
        TreeHome.Finish();
    }

    void Move()
    {
        Close();
        Game.I.Farm.StartBuild(null);
        Game.I.Hud.Toast("나무를 끌어서 원하는 자리로 옮겨 주세요!");
    }

    /// 화면을 다시 그려야 하는 변화만 모은 것
    string StateKey()
    {
        var state = Game.I.State;
        return $"{Tree.Stage}/{Tree.State}/{state.Desserts.TotalStars}/{state.Items.Version}/{Tree.Next != null && state.Gold >= Tree.Next.gold}";
    }

    protected override void Refresh()
    {
        base.Refresh();
        if (drawnState != StateKey()) Draw();
        if (bar == null) return;
        bar.Set(Tree.Progress);
        time.text = Tree.State == TreeState.Ready ? "눌러서 자란 모습을 확인하세요!" : $"{CropData.TimeText(Tree.SecondsLeft)} 남았어요";
    }
}
