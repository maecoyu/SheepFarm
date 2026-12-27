using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// 공방의 생산 창. 위: 담당 양 / 가운데: 레시피 / 아래: 대기열
public class WorkshopPage : Page
{
    Production production;
    bool picking; // 담당 양을 고르는 중. 레시피 자리에 양 목록이 나옴
    string drawnState;
    readonly List<UiBar> bars = new List<UiBar>();
    readonly List<Text> times = new List<Text>();

    SheepBook Book => Game.I.State.Sheep;
    GameConfig Config => Game.I.Config;

    public void Open(Production target)
    {
        production = target;
        picking = false;
        Open();
    }

    protected override void Build()
    {
        if (production == null) return; // 아직 어떤 공방도 열지 않음
        drawnState = StateKey();
        var window = BuildWindow(production.Building.name, Portrait ? new Vector2(1010f, 1120f) : new Vector2(1280f, 900f));
        float width = window.sizeDelta.x, height = window.sizeDelta.y;
        BuildWorker(window, 104f, width);

        const float QueueHeight = 268f;
        float top = 316f;
        Label("Section", window, picking ? "배치할 양을 골라 주세요" : "레시피", 36, TextAnchor.MiddleLeft, 40f, top, width - 80f, 48f);
        var list = ScrollList(picking ? "Sheep List" : "Recipes", false, window);
        Ui.Place(list.viewport, TopLeft, TopLeft, new Vector2(30f, -top - 54f), new Vector2(width - 60f, height - top - 54f - QueueHeight - 10f));
        if (picking) BuildPicker(list, width - 60f);
        else BuildRecipes(list, width - 60f);
        BuildQueue(window, height - QueueHeight, width);
    }

    // ---------------------------------------------------------------- 담당 양

    void BuildWorker(RectTransform window, float y, float width)
    {
        var worker = production.Worker;
        var box = Picture("Worker", window, "ui_panel", new Color(0.9f, 0.96f, 1f), 30f, y, width - 60f, 200f);
        var slot = Picture("Worker Slot", box.transform, "badge", Color.white, 24f, 24f, 152f, 152f);
        Ui.Clickable(slot, () => Pick(!picking));
        float textWidth = width - 60f - 200f - 240f;
        if (worker == null)
        {
            Picture("Plus", slot.transform, "icon_plus", Color.white, 41f, 41f, 70f, 70f);
            Label("Name", box.transform, "담당 양이 없어요", 40, TextAnchor.MiddleLeft, 200f, 40f, textWidth, 56f);
            Label("Effect", box.transform, "빈 슬롯을 눌러 양을 배치하면 고유 능력이 적용돼요", 30, TextAnchor.UpperLeft, 200f, 100f, textWidth, 84f);
        }
        else
        {
            SheepPicture(slot.transform, worker, 22f, 26f, 108f);
            Picture("Hat", slot.transform, "chef_hat", Color.white, 44f, -14f, 74f, 66f);
            Label("Name", box.transform, $"{worker.name}  Lv.{worker.level}", 40, TextAnchor.MiddleLeft, 200f, 26f, textWidth, 56f);
            var effect = Picture("Effect", box.transform, "ui_fill", Green, 200f, 92f, textWidth, 84f);
            Label("Text", effect.transform, $"현재 적용 효과: {Book.EffectText(worker, worker.level)}", 34, TextAnchor.MiddleCenter, 14f, 6f, textWidth - 28f, 72f);
        }
        string label = picking ? "취소" : worker == null ? "양 배치" : "배치 해제";
        Button(label, box.transform, picking || worker != null ? new Color(1f, 0.8f, 0.86f) : Active, 36, width - 60f - 224f, 54f, 200f, 92f, () =>
        {
            if (!picking && production.Worker != null) { Book.Unassign(production.Worker); Draw(); }
            else Pick(!picking);
        });
    }

    void Pick(bool on)
    {
        picking = on;
        Draw();
    }

    void BuildPicker(ScrollRect list, float width)
    {
        const float Row = 138f;
        int n = 0;
        foreach (var record in Book.Records)
        {
            if (!record.owned || !Book.Suits(record, production.Building)) continue;
            var sheep = record;
            bool here = sheep.assignedBuildingId == production.Id;
            var row = Picture("Pick " + sheep.name, list.content, "ui_panel", here ? Active : Color.white, 0f, n * (Row + 12f), width, Row);
            SheepPicture(row.transform, sheep, 20f, 14f, 110f);
            Label("Name", row.transform, $"{sheep.name}  Lv.{sheep.level}", 36, TextAnchor.MiddleLeft, 146f, 18f, width - 400f, 50f);
            Label("Skill", row.transform, Book.SkillText(sheep), 30, TextAnchor.MiddleLeft, 146f, 72f, width - 400f, 44f);
            Button(here ? "배치 중" : "배치", row.transform, here ? Gray : Green, 34, width - 222f, 26f, 200f, 86f, () => Assign(sheep));
            n++;
        }
        if (n == 0)
            Label("Empty", list.content, "이 공방을 도울 수 있는 양이 아직 없어요.\n'양 관리'에서 양을 뽑아 보세요!", 34, TextAnchor.MiddleCenter, 0f, 20f, width, 120f);
        SetLength(list, Mathf.Max(140f, n * (Row + 12f)));
    }

    void Assign(SheepRecord sheep)
    {
        if (sheep.assignedBuildingId != production.Id && !Book.TryAssign(sheep, production.Id))
        {
            Game.I.Hud.Toast(SheepPage.LastSheep);
            return;
        }
        Pick(false);
    }

    // ---------------------------------------------------------------- 레시피

    void BuildRecipes(ScrollRect list, float width)
    {
        const float Row = 176f;
        int n = 0;
        foreach (string id in production.Building.recipes)
        {
            var recipe = Config.Recipe(id);
            var input = Config.Item(recipe.inputId);
            var output = Config.Item(recipe.outputId);
            int have = Game.I.State.Items.Count(input.id);
            bool enough = have >= recipe.inputCount;
            var row = Picture("Recipe " + output.name, list.content, "ui_panel", Color.white, 0f, n * (Row + 12f), width, Row);
            Picture("Icon", row.transform, output.sprite, Color.white, 22f, 22f, 132f, 132f);
            float textWidth = width - 180f - 236f;
            Label("Name", row.transform, $"{output.name}   {output.sellPrice:N0} 골드", 36, TextAnchor.MiddleLeft, 174f, 12f, textWidth, 50f);

            Picture("Input", row.transform, input.sprite, Color.white, 174f, 66f, 44f, 44f);
            var need = Label("Need", row.transform, $"{input.name} {recipe.inputCount}개 (보유 {have}개)", 30, TextAnchor.MiddleLeft, 226f, 66f, textWidth - 52f, 44f);
            if (!enough) need.color = new Color(0.85f, 0.3f, 0.25f);
            Label("Result", row.transform, $"{TimeText(recipe)}   |   {CountText(recipe)}", 30, TextAnchor.MiddleLeft, 174f, 116f, textWidth, 44f);
            Button("만들기", row.transform, enough && production.Queue.Count < production.Slots ? Green : Gray, 38, width - 222f, 40f, 200f, 96f, () => Make(recipe));
            n++;
        }
        SetLength(list, n * (Row + 12f));
    }

    static string Seconds(float seconds) => $"{seconds:0.#}초";

    /// 능력으로 달라졌으면 "10초 → 9초"
    string TimeText(RecipeData recipe)
    {
        float seconds = production.Seconds(recipe);
        return Mathf.Approximately(seconds, recipe.seconds) ? Seconds(seconds) : $"{Seconds(recipe.seconds)} → {Seconds(seconds)}";
    }

    /// "완성 1개" 또는 "완성 1개 + 20% 확률로 1개 더"
    string CountText(RecipeData recipe)
    {
        float average = production.AverageCount(recipe) + 0.0001f;
        int sure = Mathf.FloorToInt(average);
        int chance = Mathf.RoundToInt((average - sure) * 100f);
        return chance == 0 ? $"완성 {sure}개" : $"완성 {sure}개 + {chance}% 확률로 1개 더";
    }

    void Make(RecipeData recipe)
    {
        string problem = production.TryAdd(recipe);
        if (problem != null) { Game.I.Hud.Toast(problem); return; }
        Draw();
    }

    // ---------------------------------------------------------------- 대기열

    void BuildQueue(RectTransform window, float y, float width)
    {
        bars.Clear();
        times.Clear();
        Label("Queue Title", window, $"생산 대기열 {production.Queue.Count}/{production.Slots}", 36, TextAnchor.MiddleLeft, 40f, y, width - 80f, 48f);
        const float Space = 14f, CollectWidth = 220f;
        int slots = production.Slots;
        float cell = Mathf.Min(150f, (width - 60f - CollectWidth - Space * slots) / slots);
        for (int i = 0; i < slots; i++)
        {
            float x = 30f + i * (cell + Space);
            var job = i < production.Queue.Count ? production.Queue[i] : null;
            bool done = job != null && job.done;
            var box = Picture("Queue " + (i + 1), window, "ui_panel", done ? new Color(1f, 0.93f, 0.6f) : job != null ? Color.white : new Color(0.93f, 0.88f, 0.8f), x, y + 54f, cell, cell);
            if (job != null) Picture("Icon", box.transform, Config.Item(job.recipe.outputId).sprite, done ? Color.white : new Color(1f, 1f, 1f, 0.75f), cell * 0.17f, cell * 0.17f, cell * 0.66f, cell * 0.66f);
            if (done) Label("Count", box.transform, $"x{job.count}", 34, TextAnchor.LowerRight, 10f, cell - 56f, cell - 22f, 48f);
            times.Add(Label("Time", window, "", 26, TextAnchor.MiddleCenter, x, y + 54f + cell, cell, 36f));

            var bar = new UiBar("Bar", box.transform, new Color(1f, 0.75f, 0.35f));
            Ui.Place(bar.Root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(cell - 24f, 24f));
            bars.Add(bar);
        }
        Button("모두 받기", window, production.HasFinished ? Green : Gray, 38, width - 30f - CollectWidth, y + 74f, CollectWidth, 110f, Collect);
        Refresh();
    }

    void Collect()
    {
        var workshop = Game.I.Farm.Structures.Find(s => s is Workshop w && w.Production == production);
        if (production.HasFinished) Workshop.CollectFrom(production, workshop.transform.position + new Vector3(0f, 2f));
        else Game.I.Hud.Toast("아직 완성된 디저트가 없어요!");
        Draw();
    }

    /// 창을 다시 그려야 하는 변화만 모은 것 (시간이 흐르는 것은 막대와 글자만 바꿈)
    string StateKey()
        => $"{production.Queue.Count}/{production.Queue.FindAll(j => j.done).Count}/{Game.I.State.Items.Version}/{production.Worker?.id}/{production.Worker?.level}";

    protected override void Refresh()
    {
        base.Refresh();
        if (production == null) return;
        if (drawnState != StateKey()) { Draw(); return; }
        var current = production.Current;
        for (int i = 0; i < bars.Count; i++)
        {
            var job = i < production.Queue.Count ? production.Queue[i] : null;
            bool working = job != null && job == current;
            bars[i].Root.gameObject.SetActive(working);
            if (working) bars[i].Set(job.progress);
            times[i].text = job == null ? "" : job.done ? "완성!"
                : working ? $"{Mathf.CeilToInt((1f - job.progress) * production.Seconds(job.recipe))}초" : "대기";
        }
    }
}
