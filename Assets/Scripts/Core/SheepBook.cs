using System;
using System.Collections.Generic;
using UnityEngine;

/// 양 한 종의 현재 상태. 같은 종은 한 마리만 있으므로 종마다 하나씩
public class SheepRecord
{
    public readonly SheepData Data;
    public bool owned;
    public int level = 1;
    /// 중복으로 뽑아서 모인 강화 조각
    public int shards;
    /// 배치된 공방의 id. null이면 목장에 있거나 쉬는 중
    public string assignedBuildingId;
    /// 목장에 나오지 않고 쉬는 중
    public bool resting;
    /// 놀이 기구에서 얻은 좋은 기분이 끝나는 때 (SkyState.Clock 기준)
    public float moodBoostUntil;
    public Weather favoriteWeather => Data.ownWeather ? Data.favoriteWeather : config.AttributeOf(attribute).favoriteWeather;
    public Weather dislikedWeather => Data.ownWeather ? Data.dislikedWeather : config.AttributeOf(attribute).dislikedWeather;
    /// 놀고 와서 좋은 기분이 남은 시간(초)
    public float BoostLeft => Mathf.Max(0f, moodBoostUntil - sky.Clock);
    /// 지금 기분. 진짜 날씨와 놀이 기구로만 정해짐
    public Mood mood => BoostLeft > 0f || sky.Weather == favoriteWeather ? Mood.Happy : sky.Weather == dislikedWeather ? Mood.Gloomy : Mood.Normal;
    /// 털을 만드는 데 필요한 먹이의 배율
    public float FoodScale => config.MoodOf(mood).food;
    public bool Grazing => owned && assignedBuildingId == null && !resting;

    public string id => Data.id;
    public string name => Data.name;
    public SheepAttribute attribute => Data.attribute;
    public Rarity rarity => Data.rarity;
    public string uniqueSkill => Data.uniqueSkill;

    readonly GameConfig config;
    readonly SkyState sky;

    public SheepRecord(SheepData data, GameConfig config, SkyState sky)
    {
        Data = data;
        this.config = config;
        this.sky = sky;
    }
}

/// 양 수집·뽑기·강화·배치 규칙. 화면은 전혀 모릅니다.
public class SheepBook
{
    public readonly List<SheepRecord> Records = new List<SheepRecord>();
    public int OwnedCount => Records.FindAll(r => r.owned).Count;
    /// 목장에 풀어놓은 양의 수와, 한꺼번에 풀어놓을 수 있는 수
    public int GrazingCount => Records.FindAll(r => r.Grazing).Count;
    public int FlockLimit => tree.Now.flock;
    bool Full => GrazingCount >= FlockLimit;

    /// 새 양을 얻었을 때
    public event Action<SheepRecord> Obtained;
    /// 공방에 배치되거나, 쉬러 가거나, 목장으로 돌아왔을 때
    public event Action<SheepRecord> Moved;

    readonly GameConfig config;
    readonly TreeBook tree;

    public SheepBook(GameConfig config, TreeBook tree, SkyState sky)
    {
        this.tree = tree;
        this.config = config;
        foreach (var data in config.sheep) Records.Add(new SheepRecord(data, config, sky));
        foreach (var start in config.startSheep)
        {
            var record = Find(start.id);
            if (record == null) continue;
            record.resting = Full;
            record.owned = true;
            record.level = Mathf.Clamp(start.level, 1, config.sheepMaxLevel);
            record.shards = start.shards;
        }
    }

    public SheepRecord Find(string id) => Records.Find(r => r.id == id);

    // ---------------------------------------------------------------- 뽑기

    /// 양 한 마리를 뽑음. 이미 있는 양이면 강화 조각으로 바뀌고 isNew가 false
    public SheepRecord Draw(out bool isNew)
    {
        var record = Pick();
        isNew = !record.owned;
        if (isNew)
        {
            record.resting = Full; // 목장이 가득 찼으면 쉬는 곳으로
            record.owned = true;
            Obtained?.Invoke(record);
        }
        else record.shards += config.shardsPerDuplicate;
        return record;
    }

    SheepRecord Pick()
    {
        // 먼저 등급을 정하고, 그 등급의 양 중에서 고르게
        float total = 0f;
        var pools = new List<(float weight, List<SheepRecord> sheep)>();
        foreach (var info in config.rarities)
        {
            var sheep = Records.FindAll(r => r.rarity == info.rarity);
            if (sheep.Count == 0) continue;
            pools.Add((info.drawWeight, sheep));
            total += info.drawWeight;
        }
        float roll = UnityEngine.Random.value * total;
        foreach (var pool in pools)
        {
            roll -= pool.weight;
            if (roll < 0f) return pool.sheep[UnityEngine.Random.Range(0, pool.sheep.Count)];
        }
        var last = pools[pools.Count - 1].sheep;
        return last[last.Count - 1];
    }

    // ---------------------------------------------------------------- 능력

    /// level일 때의 고유 능력 수치(%)
    public float SkillPercent(SheepRecord sheep, int level)
    {
        var info = config.RarityOf(sheep.rarity);
        return Mathf.Min(80f, info.skillBase + info.skillPerLevel * (level - 1)); // 제작 시간이 0이 되지 않도록 80%까지만
    }

    public float SkillPercent(SheepRecord sheep) => SkillPercent(sheep, sheep.level);

    /// "제작 시간 -10%" / "생산량 +10%"
    public string EffectText(SheepRecord sheep, int level)
    {
        var skill = config.Skill(sheep.uniqueSkill);
        string percent = SkillPercent(sheep, level).ToString("0.#");
        return skill.kind == SkillKind.TimeReduce ? $"제작 시간 -{percent}%" : $"생산량 +{percent}%";
    }

    /// "우유 푸딩 제작 시간 -10%"
    public string SkillText(SheepRecord sheep) => $"{SkillTarget(sheep)} {EffectText(sheep, sheep.level)}";

    /// 고유 능력이 도와주는 디저트의 이름
    public string SkillTarget(SheepRecord sheep) => config.Item(config.Recipe(config.Skill(sheep.uniqueSkill).recipeId).outputId).name;

    /// 부산물이 하나 더 나올 확률 (0~1)
    public float ExtraDropChance(int level) => config.extraDropPerLevel * (level - 1);
    /// 털 골드 보너스 (0.1 = +10%)
    public float WoolBonus(int level) => config.woolBonusPerLevel * (level - 1);

    /// "기분 좋음! 먹이 요구량 -30%"
    public string MoodText(SheepRecord sheep)
    {
        var info = config.MoodOf(sheep.mood);
        int less = Mathf.RoundToInt((1f - info.food) * 100f);
        return less == 0 ? $"{info.effect} 먹이 요구량 그대로" : $"{info.effect} 먹이 요구량 {(less > 0 ? "-" : "+")}{Mathf.Abs(less)}%";
    }

    /// 이번에 떨어질 부산물 개수
    public int RollDrops(SheepRecord sheep)
        => config.RarityOf(sheep.rarity).dropCount + (UnityEngine.Random.value < ExtraDropChance(sheep.level) ? 1 : 0);

    // ---------------------------------------------------------------- 강화

    public bool IsMax(SheepRecord sheep) => sheep.level >= config.sheepMaxLevel;

    /// 다음 레벨까지 드는 골드. 레벨마다 upgradeGoldGrowth배씩 비싸짐
    public int UpgradeGold(SheepRecord sheep)
        => Mathf.RoundToInt(config.upgradeGoldBase * config.RarityOf(sheep.rarity).upgradeCostScale * Mathf.Pow(config.upgradeGoldGrowth, sheep.level - 1) / 10f) * 10;

    public int UpgradeShards(SheepRecord sheep) => config.upgradeShardsBase + config.upgradeShardsPerLevel * (sheep.level - 1);

    /// 강화는 항상 성공. 재료가 모자라거나 최대 레벨이면 아무 일도 하지 않고 false
    public bool TryUpgrade(SheepRecord sheep, GameState state)
    {
        if (!sheep.owned || IsMax(sheep)) return false;
        int shards = UpgradeShards(sheep);
        if (sheep.shards < shards || !state.TrySpend(UpgradeGold(sheep))) return false;
        sheep.shards -= shards;
        sheep.level++;
        return true;
    }

    // ---------------------------------------------------------------- 배치

    public SheepRecord WorkerOf(string buildingId) => Records.Find(r => r.assignedBuildingId == buildingId);

    /// 이 양의 능력이 이 건물에서 쓸모가 있는지
    public bool Suits(SheepRecord sheep, BuildingData building)
        => building.recipes != null && Array.IndexOf(building.recipes, config.Skill(sheep.uniqueSkill).recipeId) >= 0;

    /// 공방에 배치. 먼저 있던 양은 목장으로 돌아옴. 목장에는 밥을 먹을 양이 적어도 한 마리 남아야 함
    public bool TryAssign(SheepRecord sheep, string buildingId)
    {
        if (!sheep.owned || sheep.assignedBuildingId == buildingId) return false;
        var before = WorkerOf(buildingId);
        bool wasGrazing = sheep.Grazing;
        if (wasGrazing && before == null && GrazingCount <= 1) return false;

        // 돌아오는 양이 먼저 목장에 도착해야 목장이 비는 순간이 없음
        if (before != null)
        {
            before.resting = !wasGrazing && Full; // 목장에서 온 양과 교대하면 그 자리로
            before.assignedBuildingId = null;
            Moved?.Invoke(before);
        }
        sheep.resting = false;
        sheep.assignedBuildingId = buildingId;
        Moved?.Invoke(sheep);
        return true;
    }

    /// 쉬는 양을 목장에 풀어놓음. 목장이 가득 찼으면 false
    public bool TryRelease(SheepRecord sheep)
    {
        if (!sheep.owned || !sheep.resting || Full) return false;
        sheep.resting = false;
        Moved?.Invoke(sheep);
        return true;
    }

    /// 목장의 양을 쉬게 함. 마지막 한 마리면 false
    public bool TryRest(SheepRecord sheep)
    {
        if (!sheep.Grazing || GrazingCount <= 1) return false;
        sheep.resting = true;
        Moved?.Invoke(sheep);
        return true;
    }

    /// 배치 해제. 목장에 자리가 없으면 쉬러 감
    public void Unassign(SheepRecord sheep)
    {
        if (sheep.assignedBuildingId == null) return;
        sheep.resting = Full;
        sheep.assignedBuildingId = null;
        Moved?.Invoke(sheep);
    }
}
