using System.Collections.Generic;
using UnityEngine;

/// 공방 한 채의 생산 대기열. 화면은 전혀 모릅니다.
public class Production
{
    public class Job
    {
        public RecipeData recipe;
        public float progress; // 0~1
        public bool done;
        public int count;      // 완성된 개수. 다 만들어졌을 때 정해짐
    }

    public readonly string Id;
    public readonly BuildingData Building;
    /// 앞에 있는 것부터 하나씩 만듦. 완성품도 받아 갈 때까지 자리를 차지함
    public readonly List<Job> Queue = new List<Job>();

    /// 담당 양. 없으면 null
    public SheepRecord Worker => state.Sheep.WorkerOf(Id);
    public Job Current => Queue.Find(j => !j.done);
    public bool HasFinished => Queue.Exists(j => j.done);
    public int Slots => config.queueSlots;
    public int Level { get; private set; } = 1;
    /// 지금 나무 단계에서 올릴 수 있는 최고 레벨
    public int MaxLevel => state.Tree.Now.workshopLevel;
    public int UpgradeGold => Building.price * Level;
    /// 레벨로 줄어든 제작 시간 (0.04 = 4%)
    public float TimeBonus => config.workshopTimePerLevel * (Level - 1);

    readonly GameConfig config;
    readonly GameState state;

    public Production(string id, BuildingData building, GameConfig config, GameState state)
    {
        Id = id;
        Building = building;
        this.config = config;
        this.state = state;
    }

    /// 담당 양이 이 레시피에 주는 효과(0.1 = 10%). 없으면 0
    float Effect(RecipeData recipe, SkillKind kind)
    {
        var worker = Worker;
        if (worker == null) return 0f;
        var skill = config.Skill(worker.uniqueSkill);
        return skill.kind == kind && skill.recipeId == recipe.id ? state.Sheep.SkillPercent(worker) / 100f : 0f;
    }

    /// 레벨을 하나 올림. 할 수 없으면 이유를, 성공하면 null을 돌려줌
    public string TryUpgrade()
    {
        if (Level >= MaxLevel) return state.Tree.Next == null ? "이미 최고 레벨이에요!" : "구름솜 나무를 키우면 레벨을 더 올릴 수 있어요!";
        if (!state.TrySpend(UpgradeGold)) return "골드가 부족해요!";
        Level++;
        return null;
    }

    /// 공방 레벨과 담당 양의 능력까지 계산한 제작 시간(초)
    public float Seconds(RecipeData recipe) => Mathf.Max(0.5f, recipe.seconds * (1f - Effect(recipe, SkillKind.TimeReduce)) * (1f - TimeBonus));

    /// 평균 완성 개수. 1.2개면 1개 + 20% 확률로 1개 더
    public float AverageCount(RecipeData recipe) => recipe.outputCount * (1f + Effect(recipe, SkillKind.YieldUp));

    int RollCount(RecipeData recipe)
    {
        float average = AverageCount(recipe) + 0.0001f;
        int sure = Mathf.FloorToInt(average);
        return sure + (Random.value < average - sure ? 1 : 0);
    }

    /// 대기열에 추가하고 재료를 씀. 할 수 없으면 이유를, 성공하면 null을 돌려줌
    public string TryAdd(RecipeData recipe)
    {
        if (Queue.Count >= Slots) return HasFinished ? "완성품을 먼저 받아 주세요!" : "대기열이 가득 찼어요!";
        if (!state.Items.TryTake(recipe.inputId, recipe.inputCount)) return Korean.With(config.Item(recipe.inputId).name, "이", "가") + " 부족해요!";
        Queue.Add(new Job { recipe = recipe });
        return null;
    }

    public void Tick(float seconds)
    {
        while (seconds > 0f)
        {
            var job = Current;
            if (job == null) return;
            float total = Seconds(job.recipe); // 도중에 양을 배치하면 남은 시간도 바로 줄어듦
            float need = (1f - job.progress) * total;
            if (seconds < need) { job.progress += seconds / total; return; }
            seconds -= need;
            job.progress = 1f;
            job.done = true;
            job.count = RollCount(job.recipe);
        }
    }

    /// 완성품을 모두 인벤토리로 옮기고, 받은 것들을 돌려줌. 경험치와 골드 보상은 부른 쪽에서
    public List<Job> Collect()
    {
        var finished = Queue.FindAll(j => j.done);
        Queue.RemoveAll(j => j.done);
        foreach (var job in finished) state.Items.Add(job.recipe.outputId, job.count);
        return finished;
    }
}
