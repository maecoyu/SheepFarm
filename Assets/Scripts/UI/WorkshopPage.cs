using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// 공방의 생산 화면. 왼쪽: 대기열 / 가운데: 건물과 담당 양 / 오른쪽(세로형은 아래): 제작 목록
public class WorkshopPage : Page
{
    static readonly Color Wood = new Color(0.86f, 0.64f, 0.46f), DarkWood = new Color(0.5f, 0.33f, 0.23f), Shade = new Color(0.27f, 0.2f, 0.17f);
    static readonly Color Blue = new Color(0.55f, 0.82f, 1f), Pink = new Color(1f, 0.8f, 0.86f);

    Production production;
    bool picking; // 담당 양을 고르는 중. 제작 목록 자리에 양 목록이 나옴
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
        BuildDim(0.68f);
        BuildTopRight();

        const float ListTop = 1270f; // 세로형에서 제작 목록이 시작하는 높이
        if (Portrait)
        {
            BuildQueue(24f, 150f, ListTop - 180f);
            BuildCenter(new Rect(224f, 140f, Size.x - 248f, ListTop - 160f));
            BuildSide(new Rect(24f, ListTop, Size.x - 48f, Size.y - ListTop - 20f));
        }
        else
        {
            var side = new Rect(Size.x - 624f, HeaderHeight + 6f, 600f, Size.y - HeaderHeight - 26f);
            BuildQueue(36f, 60f, Size.y - 90f);
            BuildCenter(new Rect(256f, 36f, side.x - 280f, Size.y - 66f));
            BuildSide(side);
        }
    }

    // ---------------------------------------------------------------- 대기열

    void BuildQueue(float x, float y, float height)
    {
        const float Width = 184f, Head = 74f, Foot = 116f, Space = 14f;
        bars.Clear();
        times.Clear();
        int slots = production.Slots;
        float cell = Mathf.Min(150f, (height - Head - Foot) / slots - Space);
        var panel = Picture("Queue", root, "ui_panel", Wood, x, y, Width, Head + slots * (cell + Space) + Foot).transform;
        Picture("Icon", panel, "icon_build", Color.white, 20f, 12f, 52f, 52f);
        White(Label("Queue Title", panel, $"{production.Queue.Count}/{slots}", 40, TextAnchor.MiddleCenter, 76f, 10f, 92f, 56f));

        for (int i = 0; i < slots; i++)
        {
            var job = i < production.Queue.Count ? production.Queue[i] : null;
            bool done = job != null && job.done;
            var box = Picture("Queue " + (i + 1), panel, "ui_panel", done ? new Color(1f, 0.93f, 0.6f) : job != null ? Art.Cream : new Color(0.68f, 0.5f, 0.38f),
                (Width - cell) / 2f, Head + i * (cell + Space), cell, cell);
            if (job != null) Picture("Icon", box.transform, Config.Item(job.recipe.outputId).sprite, Color.white, cell * 0.17f, cell * 0.08f, cell * 0.66f, cell * 0.66f);
            if (done)
            {
                White(Label("Count", box.transform, $"x{job.count}", 34, TextAnchor.MiddleRight, 10f, 8f, cell - 24f, 44f));
                Ui.Clickable(box, Collect);
            }
            var bar = new UiBar("Bar", box.transform, new Color(1f, 0.75f, 0.35f));
            Ui.Place(bar.Root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(cell - 20f, 40f));
            bars.Add(bar);
            times.Add(Label("Time", box.transform, "", 30, TextAnchor.MiddleCenter, 8f, cell - 50f, cell - 16f, 44f));
        }
        Button("모두 받기", panel, production.HasFinished ? Green : Gray, 34, 14f, Head + slots * (cell + Space) + 4f, Width - 28f, 92f, Collect);
    }

    void Collect()
    {
        if (!production.HasFinished) { Game.I.Hud.Toast("아직 완성된 디저트가 없어요!"); return; }
        var names = new List<string>();
        foreach (var job in production.Queue)
        {
            string name = Config.Item(job.recipe.outputId).name;
            if (job.done && !names.Contains(name)) names.Add(name);
        }
        // 왼쪽 대기열에서 튀어나오는 것처럼
        Workshop.CollectFrom(production, Game.I.Screen.UiToWorld(new Vector2(-Size.x / 2f + 128f, Portrait ? Size.y / 2f - 420f : 60f)));
        Game.I.Hud.Toast($"{Korean.With(string.Join(", ", names), "을", "를")} 인벤토리에 넣었어요!");
        Draw();
    }

    // ---------------------------------------------------------------- 가운데: 건물과 담당 양

    void BuildCenter(Rect area)
    {
        var worker = production.Worker;
        float middle = area.center.x;
        White(Label("Title", root, $"{production.Building.name} Lv.{production.Level}", 62, TextAnchor.MiddleCenter, middle - 380f, area.y, 760f, 80f));
        BuildUpgrade(middle + 236f, area.y + 176f);
        const float PillWidth = 620f;
        var pill = Picture("Effect", root, "ui_fill", worker != null ? Green : Shade, middle - PillWidth / 2f, area.y + 92f, PillWidth, 66f);
        var effect = Label("Text", pill.transform, worker != null ? $"현재 적용 효과: {Book.EffectText(worker, worker.level)}" : "양을 배치하면 고유 능력이 적용돼요",
            36, TextAnchor.MiddleCenter, 16f, 4f, PillWidth - 32f, 58f);
        if (worker == null) effect.color = Art.Cream;

        // 건물
        float top = area.y + 180f, buttonsTop = area.yMax - 112f;
        float size = Mathf.Min(620f, buttonsTop - top - 20f);
        float pictureTop = (top + buttonsTop - size) / 2f;
        Picture("Building", root, production.Building.sprite, Color.white, middle - size / 2f, pictureTop, size, size);

        // 담당 양 슬롯. 배치하면 건물 앞에도 모자를 쓰고 서 있음
        float slotX = middle - 410f;
        var slot = Picture("Worker Slot", root, "badge", Color.white, slotX, top, 150f, 150f);
        Ui.Clickable(slot, () => Pick(!picking));
        if (worker == null)
        {
            Picture("Sheep", slot.transform, "sheep_icon", new Color(0.32f, 0.26f, 0.24f, 0.35f), 25f, 27f, 100f, 100f);
            Picture("Plus", slot.transform, "icon_plus", Color.white, 92f, 92f, 58f, 58f);
        }
        else
        {
            SheepPicture(slot.transform, worker, 22f, 26f, 106f);
            White(Label("Worker Name", root, $"{worker.name} Lv.{worker.level}", 32, TextAnchor.MiddleCenter, slotX - 45f, top + 154f, 240f, 46f));
            float stand = pictureTop + size - 200f;
            SheepPicture(root, worker, middle - size / 2f - 30f, stand, 220f);
            Picture("Hat", root, "chef_hat", Color.white, middle - size / 2f + 40f, stand - 50f, 110f, 98f);
        }

        // 다른 공방으로
        if (Game.I.State.Workshops.Count > 1)
        {
            float y = pictureTop + size / 2f - 50f;
            Arrow("Previous", area.x + 4f, y, -1);
            Arrow("Next", area.xMax - 84f, y, 1);
        }

        const float ButtonWidth = 290f;
        string label = picking ? "선택 취소" : worker == null ? "양 배치" : "양 다시 선택";
        bool two = worker != null && !picking;
        Button(label, root, Blue, 42, two ? middle - ButtonWidth - 10f : middle - ButtonWidth / 2f, buttonsTop, ButtonWidth, 104f, () => Pick(!picking));
        if (two) Button("배치 해제", root, Pink, 42, middle + 10f, buttonsTop, ButtonWidth, 104f, () => { Book.Unassign(worker); Draw(); });
    }

    /// 오른쪽 위: 공방 레벨 올리기
    void BuildUpgrade(float x, float y)
    {
        bool max = production.Level >= production.MaxLevel;
        var button = Button(max ? $"최고 Lv.{production.MaxLevel}" : $"Lv.{production.Level + 1} 강화", root, !max && Game.I.State.Gold >= production.UpgradeGold ? Green : Gray, 34, x, y, 190f, 78f, Upgrade);
        button.name = "Workshop Upgrade";
        if (!max)
        {
            Picture("Upgrade Coin", root, "coin", Color.white, x + 14f, y + 82f, 46f, 46f);
            White(Label("Upgrade Gold", root, production.UpgradeGold.ToString("N0"), 34, TextAnchor.MiddleLeft, x + 66f, y + 82f, 124f, 46f));
        }
        White(Label("Upgrade Effect", root, $"제작 시간 -{production.TimeBonus * 100f:0.#}%", 28, TextAnchor.MiddleCenter, x - 10f, y + (max ? 82f : 130f), 210f, 40f));
    }

    void Upgrade()
    {
        string problem = production.TryUpgrade();
        if (problem == null) Game.I.Sfx.Play(Sfx.Clip.Fanfare, 1.2f);
        Game.I.Hud.Toast(problem ?? $"{production.Building.name} Lv.{production.Level} 달성! 제작이 더 빨라졌어요!");
        Draw();
    }

    void Arrow(string name, float x, float y, int step)
    {
        var arrow = Picture(name, root, "icon_arrow", Color.white, x, y, 80f, 100f);
        arrow.rectTransform.pivot = Ui.Center;
        arrow.rectTransform.anchoredPosition += new Vector2(40f, -50f);
        arrow.rectTransform.localScale = new Vector3(step, 1f, 1f); // 그림은 오른쪽을 가리킴
        Ui.Clickable(arrow, () =>
        {
            var all = Game.I.State.Workshops;
            production = all[(all.IndexOf(production) + step + all.Count) % all.Count];
            picking = false;
            ForgetScroll();
            Draw();
        });
    }

    void Pick(bool on)
    {
        picking = on;
        Draw();
    }

    // ---------------------------------------------------------------- 오른쪽 목록

    void BuildSide(Rect area)
    {
        var head = Picture("List Title", root, "ui_panel", DarkWood, area.x, area.y, area.width, 72f);
        White(Label("Text", head.transform, picking ? "배치할 양 고르기" : "제작 목록", 38, TextAnchor.MiddleCenter, 20f, 6f, area.width - 40f, 58f));
        var list = ScrollList(picking ? "Sheep List" : "Recipes", false);
        Ui.Place(list.viewport, TopLeft, TopLeft, new Vector2(area.x, -area.y - 84f), new Vector2(area.width, area.height - 84f));
        if (picking) BuildPicker(list, area.width);
        else BuildRecipes(list, area.width);
    }

    void BuildPicker(ScrollRect list, float width)
    {
        const float Row = 150f;
        int n = 0;
        foreach (var record in Book.Records)
        {
            if (!record.owned || !Book.Suits(record, production.Building)) continue;
            var sheep = record;
            bool here = sheep.assignedBuildingId == production.Id;
            var row = Picture("Pick " + sheep.name, list.content, "ui_panel", here ? Active : Art.Cream, 0f, n * (Row + 12f), width, Row);
            SheepPicture(row.transform, sheep, 16f, 20f, 110f);
            Label("Name", row.transform, $"{sheep.name}  Lv.{sheep.level}", 36, TextAnchor.MiddleLeft, 138f, 22f, width - 318f, 50f);
            Label("Skill", row.transform, Book.EffectText(sheep, sheep.level), 32, TextAnchor.MiddleLeft, 138f, 78f, width - 318f, 46f);
            Button(here ? "배치 중" : "배치", row.transform, here ? Gray : Green, 36, width - 172f, 30f, 154f, 90f, () => Assign(sheep));
            n++;
        }
        if (n == 0)
            White(Label("Empty", list.content, "이 공방을 도울 수 있는 양이 아직 없어요.\n'양 관리'에서 양을 뽑아 보세요!", 34, TextAnchor.MiddleCenter, 0f, 20f, width, 120f));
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

    void BuildRecipes(ScrollRect list, float width)
    {
        const float Row = 268f, Paper = 176f, X = Paper + 38f;
        float w = width - X - 20f;
        int n = 0;
        foreach (string id in production.Building.recipes)
        {
            var recipe = Config.Recipe(id);
            var input = Config.Item(recipe.inputId);
            var output = Config.Item(recipe.outputId);
            int have = Game.I.State.Items.Count(input.id);
            int free = production.Slots - production.Queue.Count;
            int most = Mathf.Min(free, have / recipe.inputCount); // 지금 한꺼번에 걸 수 있는 개수
            var card = Picture("Recipe " + output.name, list.content, "ui_panel", Wood, 0f, n * (Row + 14f), width, Row).transform;

            // 왼쪽: 완성품 그림, 가진 개수, 제작 시간
            var paper = Picture("Paper", card, "ui_panel", Art.Cream, 18f, 18f, Paper, Paper).transform;
            Picture("Icon", paper, output.sprite, Color.white, 22f, 14f, 132f, 132f);
            Tag("Owned", paper, Game.I.State.Items.Count(output.id).ToString("N0"), Color.white, Paper - 86f, Paper - 56f, 74f, 44f);
            var clock = Picture("Clock", card, "ui_fill", DarkWood, 18f, Paper + 28f, Paper, 46f).transform;
            Label("Time Text", clock, TimeText(recipe), 32, TextAnchor.MiddleCenter, 8f, 2f, Paper - 16f, 42f).color = Color.white;

            // 오른쪽: 이름, 재료(보유/필요), 판매 가격, 완성 개수, 버튼
            var plate = Picture("Plate", card, "ui_fill", DarkWood, X, 18f, w, 54f).transform;
            Label("Name", plate, output.name, 36, TextAnchor.MiddleCenter, 12f, 2f, w - 24f, 50f).color = Color.white;
            Picture("Input", card, input.sprite, Color.white, X + 4f, 80f, 54f, 54f);
            var need = Label("Need", card, $"{have}/{recipe.inputCount}", 36, TextAnchor.MiddleLeft, X + 66f, 82f, w / 2f - 70f, 50f);
            if (have < recipe.inputCount) need.color = new Color(0.75f, 0.12f, 0.1f);
            else White(need);
            Picture("Coin", card, "coin", Color.white, X + w / 2f + 4f, 82f, 50f, 50f);
            White(Label("Price", card, Game.I.State.Desserts.Price(output).ToString("N0"), 36, TextAnchor.MiddleLeft, X + w / 2f + 62f, 82f, w / 2f - 66f, 50f));
            Label("Result", card, CountText(recipe), 28, TextAnchor.MiddleLeft, X + 6f, 136f, w - 12f, 38f);
            float main = w * 0.66f;
            Button("제작하기", card, most > 0 ? Green : Gray, 38, X, 178f, main, 74f, () => Make(recipe, 1));
            Button($"x{most}", card, most > 0 ? Green : Gray, 38, X + main + 10f, 178f, w - main - 10f, 74f, () => Make(recipe, Mathf.Max(1, most)));
            n++;
        }
        SetLength(list, n * (Row + 14f));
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

    void Make(RecipeData recipe, int count)
    {
        for (int i = 0; i < count; i++)
        {
            string problem = production.TryAdd(recipe);
            if (problem == null) continue;
            Game.I.Hud.Toast(problem);
            break;
        }
        Draw();
    }

    /// 화면을 다시 그려야 하는 변화만 모은 것 (시간이 흐르는 것은 막대와 글자만 바꿈)
    string StateKey()
        => $"{production.Queue.Count}/{production.Queue.FindAll(j => j.done).Count}/{Game.I.State.Items.Version}/{production.Worker?.id}/{production.Worker?.level}/{production.Level}/{Game.I.State.Gold >= production.UpgradeGold}";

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
            times[i].color = working ? Color.white : Art.Outline; // 막대 위에서만 흰 글자
            times[i].text = job == null ? "" : job.done ? "완성!"
                : working ? $"{Mathf.CeilToInt((1f - job.progress) * production.Seconds(job.recipe))}초" : "대기";
        }
    }
}
