using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// 양 관리 화면: 속성별 목록, 뽑기, 강화, 공방 배치
public class SheepPage : Page
{
    public const string LastSheep = "목장에 양이 한 마리는 남아 있어야 해요!";

    int filter; // 0 = 전체, 그다음은 속성 순서
    SheepRecord selected;
    (bool, bool, bool) drawnAfford;

    SheepBook Book => Game.I.State.Sheep;
    GameConfig Config => Game.I.Config;

    protected override void Build()
    {
        BuildFrame("양 관리", "sheep_icon", new Color(0.8f, 0.86f, 1f));
        if (selected == null) selected = Book.Records.Find(r => r.owned) ?? Book.Records[0];
        drawnAfford = Afford();

        const float Margin = 32f;
        float y = HeaderHeight + 26f;
        int tabs = Config.attributes.Length + 1;
        float tabWidth = Portrait ? (Size.x - Margin * 2f - 10f * (tabs - 1)) / tabs : 158f;
        for (int i = 0; i < tabs; i++)
        {
            int index = i;
            string label = i == 0 ? "전체" : Config.attributes[i - 1].name;
            Button(label, root, i == filter ? Active : Idle, 36, Margin + i * (tabWidth + 10f), y, tabWidth, 80f, () => { filter = index; ForgetScroll(); Draw(); });
        }
        if (Portrait) y += 94f;
        const float DrawWidth = 400f;
        Label("Owned", root, $"도감 {Book.OwnedCount}/{Book.Records.Count}   목장 {Book.GrazingCount}/{Book.FlockLimit}", 38, Portrait ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight,
            Portrait ? Margin + 6f : Size.x - Margin - DrawWidth - 440f, y + 12f, 420f, 56f);
        int tickets = Game.I.State.DrawTickets;
        Button(tickets > 0 ? $"양 뽑기  뽑기권 {tickets}장" : $"양 뽑기  {Config.drawGold:N0} 골드", root, tickets > 0 || Game.I.State.Gold >= Config.drawGold ? Green : Gray, 38, Size.x - Margin - DrawWidth, y, DrawWidth, 80f, DrawSheep);
        y += 100f;

        // 가로형: 왼쪽 목록 + 오른쪽 상세 / 세로형: 위 목록 + 아래 상세
        var detail = Portrait ? new Rect(24f, Size.y - 760f - 24f, Size.x - 48f, 760f) : new Rect(Size.x - 660f, y, 636f, Size.y - y - 24f);
        float listWidth = Portrait ? Size.x : detail.x - 8f, listHeight = Portrait ? detail.y - y - 16f : Size.y - y;
        BuildList(y, listWidth, listHeight);
        BuildDetail(detail);
    }

    // ---------------------------------------------------------------- 목록

    void BuildList(float y, float width, float height)
    {
        var list = ScrollList("Sheep", false);
        Ui.Place(list.viewport, TopLeft, TopLeft, new Vector2(0f, -y), new Vector2(width, height));
        const float Margin = 24f, Space = 16f, CardHeight = 366f;
        int columns = Mathf.Max(1, Mathf.FloorToInt((width - Margin * 2f + Space) / (230f + Space)));
        float cell = (width - Margin * 2f - Space * (columns - 1)) / columns;
        int n = 0;
        foreach (var record in Book.Records)
        {
            if (filter > 0 && record.attribute != Config.attributes[filter - 1].attribute) continue;
            BuildCard(record, list.content, Margin + n % columns * (cell + Space), n / columns * (CardHeight + Space), cell, CardHeight);
            n++;
        }
        SetLength(list, Mathf.Ceil(n / (float)columns) * (CardHeight + Space));
    }

    void BuildCard(SheepRecord sheep, Transform parent, float x, float y, float width, float height)
    {
        // 바깥 테두리 = 등급 색
        var border = Picture("Sheep " + sheep.id, parent, "ui_panel", Config.RarityOf(sheep.rarity).color, x, y, width, height);
        Ui.Clickable(border, () => { selected = sheep; Draw(); });
        const float Edge = 12f;
        var card = Picture("Card", border.transform, "ui_fill", sheep == selected ? new Color(1f, 0.93f, 0.7f) : sheep.owned ? Art.Cream : new Color(0.86f, 0.83f, 0.8f),
            Edge, Edge, width - Edge * 2f, height - Edge * 2f).transform;
        float w = width - Edge * 2f;

        var attribute = Config.AttributeOf(sheep.attribute);
        Tag("Attribute", card, attribute.name, attribute.color, 10f, 10f, 96f, 40f);
        if (sheep.owned) Label("Level", card, $"Lv.{sheep.level}", 34, TextAnchor.MiddleRight, w - 112f, 8f, 100f, 46f);
        else Picture("Lock", card, "icon_lock", Color.white, w - 58f, 8f, 46f, 46f);
        SheepPicture(card, sheep, w / 2f - 70f, 54f, 140f, !sheep.owned);
        Label("Name", card, sheep.name, 34, TextAnchor.MiddleCenter, 8f, 196f, w - 16f, 46f);
        Label("Shards", card, sheep.owned ? $"강화 조각 {sheep.shards}개" : Config.RarityOf(sheep.rarity).name, 28, TextAnchor.MiddleCenter, 8f, 240f, w - 16f, 38f);
        Tag("Status", card, StatusText(sheep), StatusColor(sheep), 10f, 286f, w - 20f, 44f);
    }

    string StatusText(SheepRecord sheep)
        => !sheep.owned ? "미보유" : sheep.resting ? "쉬는 중" : sheep.Grazing ? "목장 방목 중" : $"{Game.I.State.Workshop(sheep.assignedBuildingId).Building.name} 배치 중";

    static Color StatusColor(SheepRecord sheep)
        => !sheep.owned ? Gray : sheep.resting ? new Color(0.8f, 0.84f, 0.98f) : sheep.assignedBuildingId == null ? new Color(0.78f, 0.92f, 0.62f) : new Color(1f, 0.84f, 0.55f);

    // ---------------------------------------------------------------- 상세

    void BuildDetail(Rect area)
    {
        var panel = Picture("Detail", root, "ui_panel", Art.Cream, area.x, area.y, area.width, area.height).transform;
        var sheep = selected;
        var rarity = Config.RarityOf(sheep.rarity);
        var attribute = Config.AttributeOf(sheep.attribute);
        float w = area.width - 60f;

        SheepPicture(panel, sheep, 34f, 22f, 190f, !sheep.owned);
        Label("Name", panel, sheep.owned ? $"{sheep.name}  Lv.{sheep.level}" : sheep.name, 44, TextAnchor.MiddleLeft, 246f, 24f, w - 216f, 60f);
        Tag("Rarity", panel, rarity.name, rarity.color, 246f, 92f, 110f, 46f);
        Tag("Attribute", panel, attribute.name, attribute.color, 368f, 92f, 120f, 46f);
        Tag("Status", panel, StatusText(sheep), StatusColor(sheep), 246f, 150f, Mathf.Min(360f, w - 216f), 48f);

        // 고유 능력: 지금 → 다음 레벨
        bool max = Book.IsMax(sheep);
        var skill = Picture("Skill", panel, "ui_panel", new Color(0.9f, 0.96f, 1f), 30f, 222f, w, 150f).transform;
        Label("Title", skill, $"고유 능력: {Book.SkillTarget(sheep)}", 32, TextAnchor.MiddleCenter, 16f, 14f, w - 32f, 46f);
        string next = Book.EffectText(sheep, sheep.level + 1);
        next = next.Substring(next.LastIndexOf(' ') + 1); // 수치만
        Label("Value", skill, Next(Book.EffectText(sheep, sheep.level), next, max), 42, TextAnchor.MiddleCenter, 16f, 66f, w - 32f, 62f);

        var topping = Config.Item(attribute.toppingId);
        Picture("Topping", panel, topping.sprite, Color.white, 36f, 388f, 50f, 50f);
        Label("Drop", panel, $"털 때마다 {topping.name} {rarity.dropCount}개, +1개 확률 {Next(Percent(Book.ExtraDropChance(sheep.level)), Percent(Book.ExtraDropChance(sheep.level + 1)), max)}", 30, TextAnchor.MiddleLeft, 98f, 390f, w - 74f, 44f);
        Picture("Coin", panel, "coin", Color.white, 36f, 446f, 50f, 50f);
        Label("Wool", panel, $"털 골드 보너스 {Next("+" + Percent(Book.WoolBonus(sheep.level)), "+" + Percent(Book.WoolBonus(sheep.level + 1)), max)}", 30, TextAnchor.MiddleLeft, 98f, 448f, w - 74f, 44f);

        if (!sheep.owned)
        {
            Label("Locked", panel, "아직 만나지 못한 양이에요.\n양 뽑기로 데려와 보세요!", 36, TextAnchor.MiddleCenter, 30f, 540f, w, 120f);
            return;
        }

        int gold = Book.UpgradeGold(sheep), shards = Book.UpgradeShards(sheep);
        bool canGold = Game.I.State.Gold >= gold, canShards = sheep.shards >= shards;
        var red = new Color(0.85f, 0.3f, 0.25f);
        if (max) Label("Cost", panel, "최고 레벨이에요!", 36, TextAnchor.MiddleCenter, 30f, 522f, w, 54f);
        else
        {
            var goldText = Label("Gold Cost", panel, $"{gold:N0} 골드", 36, TextAnchor.MiddleCenter, 30f, 522f, w / 2f, 54f);
            var shardText = Label("Shard Cost", panel, $"강화 조각 {sheep.shards}/{shards}", 36, TextAnchor.MiddleCenter, 30f + w / 2f, 522f, w / 2f, 54f);
            if (!canGold) goldText.color = red;
            if (!canShards) shardText.color = red;
        }
        float third = (w - 28f) / 3f;
        Button("강화", panel, !max && canGold && canShards ? Green : Gray, 44, 30f, 596f, third, 120f, Upgrade);
        Button(sheep.resting ? "목장에 풀기" : "쉬게 하기", panel, sheep.resting || sheep.Grazing ? new Color(0.78f, 0.9f, 1f) : Gray, 34, 44f + third, 596f, third, 120f, ToggleRest);
        bool working = sheep.assignedBuildingId != null;
        Button(working ? "배치 해제" : "공방에 배치", panel, working ? new Color(1f, 0.8f, 0.86f) : Active, 34, 58f + third * 2f, 596f, third, 120f, ToggleAssign);
    }

    static string Percent(float ratio) => $"{ratio * 100f:0.#}%";
    static string Next(string now, string next, bool max) => max ? now : $"{now} → {next}";

    // ---------------------------------------------------------------- 동작

    void DrawSheep()
    {
        var game = Game.I;
        if (!game.State.TryPayDraw()) { game.Hud.Toast(Farm.NoGold); return; }
        selected = Book.Draw(out bool isNew);
        game.Sfx.Play(Sfx.Clip.Fanfare, isNew ? 1.1f : 0.9f);
        game.Hud.Toast(isNew ? $"새로운 양! '{selected.name}'{Korean.Pick(selected.name, "이", "가")} {(selected.resting ? "왔어요! 목장이 가득 차서 쉬고 있어요" : "목장에 왔어요!")}" : $"'{selected.name}'{Korean.Pick(selected.name, "은", "는")} 이미 있어서 강화 조각 +{Config.shardsPerDuplicate}");
        Draw();
    }

    void Upgrade()
    {
        var game = Game.I;
        if (Book.IsMax(selected)) game.Hud.Toast("이미 최고 레벨이에요!");
        else if (selected.shards < Book.UpgradeShards(selected)) game.Hud.Toast("강화 조각이 부족해요. 같은 양을 또 뽑으면 모을 수 있어요!");
        else if (!Book.TryUpgrade(selected, game.State)) game.Hud.Toast(Farm.NoGold);
        else
        {
            game.Sfx.Play(Sfx.Clip.Fanfare, 1.2f);
            game.Hud.Toast($"{selected.name} Lv.{selected.level} 달성! {Book.SkillText(selected)}");
        }
        Draw();
    }

    /// 목장에 풀어놓거나 쉬게 함. 한꺼번에 풀어놓을 수 있는 수는 구름솜 나무가 정함
    void ToggleRest()
    {
        var game = Game.I;
        if (selected.resting)
            game.Hud.Toast(Book.TryRelease(selected) ? $"{Korean.With(selected.name, "을", "를")} 목장에 풀어놓았어요!"
                : $"지금은 {Book.FlockLimit}마리까지 풀 수 있어요. {(game.State.Tree.Next != null ? "구름솜 나무를 키워 보세요!" : "다른 양을 쉬게 해 주세요!")}");
        else if (!selected.Grazing) game.Hud.Toast("공방에서 일하는 중이에요. 먼저 배치를 해제해 주세요!");
        else game.Hud.Toast(Book.TryRest(selected) ? $"{Korean.With(selected.name, "이", "가")} 쉬러 갔어요." : LastSheep);
        Draw();
    }

    void ToggleAssign()
    {
        var game = Game.I;
        if (selected.assignedBuildingId != null)
        {
            Book.Unassign(selected);
            if (selected.resting) game.Hud.Toast("목장이 가득 차서 쉬러 갔어요.");
        }
        else
        {
            // 능력이 쓸모 있는 공방 중 빈 곳을 먼저, 없으면 첫 번째 공방의 양과 교대
            var fitting = game.State.Workshops.FindAll(w => Book.Suits(selected, w.Building));
            var target = fitting.Find(w => w.Worker == null) ?? (fitting.Count > 0 ? fitting[0] : null);
            if (target == null) game.Hud.Toast($"{Korean.With(Book.SkillTarget(selected), "을", "를")} 만드는 공방을 먼저 지어 주세요!");
            else if (!Book.TryAssign(selected, target.Id)) game.Hud.Toast(LastSheep);
            else game.Hud.Toast($"{target.Building.name}에 배치했어요! {Book.SkillText(selected)}");
        }
        Draw();
    }

    protected override void Refresh()
    {
        base.Refresh();
        // 살 수 있는지가 바뀔 때만 다시 그림. 골드가 바뀔 때마다 그리면 누르고 있던 버튼이 사라짐
        if (drawnAfford != Afford()) Draw();
    }

    (bool, bool, bool) Afford() => (Game.I.State.DrawTickets > 0, Game.I.State.Gold >= Config.drawGold, Game.I.State.Gold >= Book.UpgradeGold(selected));
}
