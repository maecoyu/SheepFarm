using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// 양 관리 화면: 속성별 목록, 뽑기, 강화, 공방 배치, 기분과 놀러 보내기
public class SheepPage : Page
{
    public const string LastSheep = "목장에 양이 한 마리는 남아 있어야 해요!";

    int filter; // 0 = 전체, 그다음은 속성 순서
    SheepRecord selected;
    (bool, bool, bool) drawnAfford;
    int drawnMoods;
    Text moodText;

    SheepBook Book => Game.I.State.Sheep;
    GameConfig Config => Game.I.Config;

    protected override void Build()
    {
        BuildFrame("양 관리", "sheep_icon", new Color(0.8f, 0.86f, 1f));
        if (selected == null) selected = Book.Records.Find(r => r.owned) ?? Book.Records[0];
        drawnAfford = Afford();
        drawnMoods = Moods();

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
        const float Margin = 24f, Space = 16f, CardHeight = 412f;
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
        Tag("Status", card, StatusText(sheep), StatusColor(sheep), 10f, 284f, w - 20f, 42f);

        // 좋아하는 날씨와 지금 기분
        var like = Config.WeatherOf(sheep.favoriteWeather);
        if (!sheep.owned) { IconTag("Weather", card, like.icon, like.name, new Color(0.86f, 0.94f, 1f), 10f, 332f, w - 20f, 46f); return; }
        Picture("Weather", card, like.icon, Color.white, 12f, 331f, 48f, 48f);
        var mood = Config.MoodOf(sheep.mood);
        IconTag("Mood", card, mood.icon, mood.name, mood.color, 66f, 332f, w - 76f, 46f);
    }

    /// 그림과 글자가 함께 있는 꼬리표
    static void IconTag(string name, Transform parent, string icon, string label, Color color, float x, float y, float width, float height)
    {
        var tag = Picture(name, parent, "ui_fill", color, x, y, width, height).transform;
        Picture("Icon", tag, icon, Color.white, 4f, 2f, height - 4f, height - 4f);
        Label("Text", tag, label, Mathf.RoundToInt(height * 0.58f), TextAnchor.MiddleCenter, height, 0f, width - height - 4f, height);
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
        Tag("Status", panel, StatusText(sheep), StatusColor(sheep), 246f, 150f, 200f, 48f);
        var mood = Config.MoodOf(sheep.mood);
        if (sheep.owned) IconTag("Mood", panel, mood.icon, mood.name, mood.color, 454f, 150f, 152f, 48f);

        // 고유 능력: 지금 → 다음 레벨
        bool max = Book.IsMax(sheep);
        var skill = Picture("Skill", panel, "ui_panel", new Color(0.9f, 0.96f, 1f), 30f, 214f, w, 116f).transform;
        Label("Title", skill, $"고유 능력: {Book.SkillTarget(sheep)}", 32, TextAnchor.MiddleCenter, 16f, 8f, w - 32f, 42f);
        string next = Book.EffectText(sheep, sheep.level + 1);
        next = next.Substring(next.LastIndexOf(' ') + 1); // 수치만
        Label("Value", skill, Next(Book.EffectText(sheep, sheep.level), next, max), 42, TextAnchor.MiddleCenter, 16f, 50f, w - 32f, 54f);
        BuildMood(panel, sheep, mood, 30f, 340f, w);

        var topping = Config.Item(attribute.toppingId);
        Picture("Topping", panel, topping.sprite, Color.white, 36f, 452f, 46f, 46f);
        Label("Drop", panel, $"털 때마다 {topping.name} {rarity.dropCount}개, +1개 확률 {Next(Percent(Book.ExtraDropChance(sheep.level)), Percent(Book.ExtraDropChance(sheep.level + 1)), max)}", 30, TextAnchor.MiddleLeft, 98f, 453f, w - 74f, 44f);
        Picture("Coin", panel, "coin", Color.white, 36f, 502f, 46f, 46f);
        Label("Wool", panel, $"털 골드 보너스 {Next("+" + Percent(Book.WoolBonus(sheep.level)), "+" + Percent(Book.WoolBonus(sheep.level + 1)), max)}", 30, TextAnchor.MiddleLeft, 98f, 503f, w - 74f, 44f);

        if (!sheep.owned)
        {
            Label("Locked", panel, "아직 만나지 못한 양이에요.\n양 뽑기로 데려와 보세요!", 36, TextAnchor.MiddleCenter, 30f, 580f, w, 120f);
            return;
        }

        int gold = Book.UpgradeGold(sheep), shards = Book.UpgradeShards(sheep);
        bool canGold = Game.I.State.Gold >= gold, canShards = sheep.shards >= shards;
        var red = new Color(0.85f, 0.3f, 0.25f);
        if (max) Label("Cost", panel, "최고 레벨이에요!", 36, TextAnchor.MiddleCenter, 30f, 554f, w, 50f);
        else
        {
            var goldText = Label("Gold Cost", panel, $"{gold:N0} 골드", 36, TextAnchor.MiddleCenter, 30f, 554f, w / 2f, 50f);
            var shardText = Label("Shard Cost", panel, $"강화 조각 {sheep.shards}/{shards}", 36, TextAnchor.MiddleCenter, 30f + w / 2f, 554f, w / 2f, 50f);
            if (!canGold) goldText.color = red;
            if (!canShards) shardText.color = red;
        }
        float third = (w - 28f) / 3f;
        Button("강화", panel, !max && canGold && canShards ? Green : Gray, 44, 30f, 616f, third, 116f, Upgrade);
        Button(sheep.resting ? "목장에 풀기" : "쉬게 하기", panel, sheep.resting || sheep.Grazing ? new Color(0.78f, 0.9f, 1f) : Gray, 34, 44f + third, 616f, third, 116f, ToggleRest);
        bool working = sheep.assignedBuildingId != null;
        Button(working ? "배치 해제" : "공방에 배치", panel, working ? new Color(1f, 0.8f, 0.86f) : Active, 34, 58f + third * 2f, 616f, third, 116f, ToggleAssign);
    }

    /// 좋아하는 날씨, 기분의 효과, [놀러 보내기]
    void BuildMood(Transform parent, SheepRecord sheep, MoodData mood, float x, float y, float width)
    {
        moodText = null;
        var box = Picture("Mood Box", parent, "ui_panel", sheep.owned ? mood.color : new Color(0.92f, 0.9f, 0.86f), x, y, width, 104f).transform;
        bool send = sheep.owned && sheep.mood != Mood.Happy;
        float room = width - 32f - (send ? 184f : 0f);
        var like = Config.WeatherOf(sheep.favoriteWeather);
        var hate = Config.WeatherOf(sheep.dislikedWeather);
        // 자리가 넉넉하면 싫어하는 날씨까지
        bool both = room > 610f;
        Label("Like", box, "좋아하는 날씨", 28, TextAnchor.MiddleLeft, 18f, 10f, 164f, 42f);
        Picture("Like Icon", box, like.icon, Color.white, 184f, 9f, 44f, 44f);
        Label("Like Name", box, like.name, 28, TextAnchor.MiddleLeft, 234f, 10f, 66f, 42f);
        if (both)
        {
            Label("Hate", box, "싫어하는 날씨", 28, TextAnchor.MiddleLeft, 318f, 10f, 164f, 42f);
            Picture("Hate Icon", box, hate.icon, Color.white, 484f, 9f, 44f, 44f);
            Label("Hate Name", box, hate.name, 28, TextAnchor.MiddleLeft, 534f, 10f, 66f, 42f);
        }
        if (!sheep.owned) return;
        moodText = Label("Effect", box, EffectText(sheep), 28, TextAnchor.MiddleLeft, 18f, 54f, room, 40f);
        if (send) Button("놀러 보내기", box, Active, 30, width - 190f, 12f, 176f, 80f, SendToPlay);
    }

    string EffectText(SheepRecord sheep)
        => Book.MoodText(sheep) + (sheep.BoostLeft > 0f ? $" ({CropData.TimeText(sheep.BoostLeft)} 남음)" : "");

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

    /// 비어 있는 놀이 기구로 보냄. 기구가 없으면 건설 화면의 놀이 탭으로
    void SendToPlay()
    {
        var game = Game.I;
        var sheep = game.Farm.SheepOf(selected);
        if (!selected.Grazing) { game.Hud.Toast("목장에 나와 있는 양만 놀러 갈 수 있어요!"); return; }
        if (!game.Farm.HasPlayground)
        {
            game.BuildShop.OpenPlay();
            game.Hud.Toast("먼저 놀이 기구를 하나 놓아 주세요!");
            return;
        }
        if (sheep.Playing) { game.Hud.Toast("벌써 놀고 있어요!"); return; }
        var toy = game.Farm.FreePlayground();
        if (toy == null) { game.Hud.Toast("모든 놀이 기구를 다른 양이 쓰고 있어요!"); return; }
        Close();
        sheep.GoPlay(toy, true);
        game.Farm.LookAt(toy.Foot + new Vector2(0f, toy.Size)); // 기구의 가운데
        game.Hud.Toast($"{Korean.With(selected.name, "이", "가")} {toy.Data.name}에 놀러 갔어요!");
    }

    /// 모든 양의 기분을 숫자 하나로. 달라지면 다시 그림
    int Moods()
    {
        int sum = 0;
        foreach (var sheep in Book.Records) sum = unchecked(sum * 3 + (int)sheep.mood);
        return sum;
    }

    protected override void Refresh()
    {
        base.Refresh();
        // 살 수 있는지가 바뀔 때만 다시 그림. 골드가 바뀔 때마다 그리면 누르고 있던 버튼이 사라짐
        if (drawnAfford != Afford() || drawnMoods != Moods()) Draw();
        if (moodText != null && moodText.text != EffectText(selected)) moodText.text = EffectText(selected);
    }

    (bool, bool, bool) Afford() => (Game.I.State.DrawTickets > 0, Game.I.State.Gold >= Config.drawGold, Game.I.State.Gold >= Book.UpgradeGold(selected));
}
