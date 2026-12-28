using System;
using UnityEngine;

// 게임에 나오는 것들의 "정의"만 모아 둔 파일. 실제 목록과 숫자는 GameConfig에 있습니다.
// 새 양·부산물·레시피·공방을 넣을 때 코드를 고칠 필요 없이 GameConfig의 목록에 줄만 추가하면 됩니다.
// 서로를 가리킬 때는 id를 씁니다.

/// 양의 5속성
public enum SheepAttribute { Milk, Choco, Fruit, Tea, Ice }

public enum Rarity { Normal, Rare, Epic }

/// 고유 능력의 종류
public enum SkillKind { TimeReduce, YieldUp }

/// 속성 하나: 이름, 색, 양이 몸을 털 때 떨어지는 부산물
[Serializable]
public class AttributeData
{
    public SheepAttribute attribute;
    public string name;
    public Color color;
    [Tooltip("이 속성의 양이 떨어뜨리는 부산물의 id")]
    public string toppingId;
    [Tooltip("이 속성의 양이 좋아하는 날씨와 시무룩해지는 날씨")]
    public Weather favoriteWeather, dislikedWeather;

    public AttributeData() { }
    public AttributeData(SheepAttribute attribute, string name, Color color, string toppingId, Weather favorite, Weather disliked)
    {
        this.attribute = attribute; this.name = name; this.color = color; this.toppingId = toppingId;
        favoriteWeather = favorite; dislikedWeather = disliked;
    }
}

/// 등급 하나
[Serializable]
public class RarityData
{
    public Rarity rarity;
    public string name;
    public Color color;
    [Tooltip("양이 몸을 한 번 털 때 떨어지는 부산물 개수")]
    public int dropCount;
    [Tooltip("뽑기에서 나올 확률의 비중")]
    public float drawWeight;
    [Tooltip("Lv.1일 때 고유 능력 수치 (%)")]
    public float skillBase;
    [Tooltip("레벨이 1 오를 때마다 늘어나는 고유 능력 수치 (%)")]
    public float skillPerLevel;
    [Tooltip("강화 골드 배율")]
    public float upgradeCostScale;

    public RarityData() { }
    public RarityData(Rarity rarity, string name, Color color, int dropCount, float drawWeight, float skillBase, float skillPerLevel, float upgradeCostScale)
    {
        this.rarity = rarity; this.name = name; this.color = color; this.dropCount = dropCount; this.drawWeight = drawWeight;
        this.skillBase = skillBase; this.skillPerLevel = skillPerLevel; this.upgradeCostScale = upgradeCostScale;
    }
}

/// 고유 능력: 어떤 레시피에 어떤 효과를 주는지. 수치는 등급과 레벨로 정해짐
[Serializable]
public class SkillData
{
    public string id;
    public SkillKind kind;
    [Tooltip("효과를 받는 레시피의 id")]
    public string recipeId;

    public SkillData() { }
    public SkillData(string id, SkillKind kind, string recipeId) { this.id = id; this.kind = kind; this.recipeId = recipeId; }
}

/// 양의 종류 하나 (레벨·조각처럼 변하는 값은 SheepRecord에)
[Serializable]
public class SheepData
{
    public string id;
    public string name;
    public SheepAttribute attribute;
    public Rarity rarity;
    [Tooltip("털 색")]
    public Color wool;
    [Tooltip("고유 능력의 id")]
    public string uniqueSkill;
    [Tooltip("켜면 속성의 날씨 대신 아래의 날씨를 씀")]
    public bool ownWeather;
    public Weather favoriteWeather, dislikedWeather;

    public SheepData() { }
    public SheepData(string id, string name, SheepAttribute attribute, Rarity rarity, Color wool, string uniqueSkill)
    { this.id = id; this.name = name; this.attribute = attribute; this.rarity = rarity; this.wool = wool; this.uniqueSkill = uniqueSkill; }
}

/// 인벤토리에 들어가는 것: 부산물 또는 디저트
[Serializable]
public class ItemData
{
    public string id;
    public string name;
    [Tooltip("Assets/Resources/Art 폴더의 그림 파일 이름")]
    public string sprite;
    [Tooltip("켜면 디저트(팔 수 있음), 끄면 부산물")]
    public bool dessert;
    [Tooltip("하나를 팔 때 받는 골드")]
    public int sellPrice;
    [Tooltip("게임을 시작할 때 가지고 있는 개수")]
    public int startCount;

    public ItemData() { }
    public ItemData(string id, string name, bool dessert, int sellPrice, int startCount)
    { this.id = id; this.name = name; sprite = "item_" + id; this.dessert = dessert; this.sellPrice = sellPrice; this.startCount = startCount; }
}

[Serializable]
public class RecipeData
{
    public string id;
    [Tooltip("재료 부산물의 id와 개수")]
    public string inputId;
    public int inputCount;
    [Tooltip("만드는 데 걸리는 시간(초)")]
    public float seconds;
    [Tooltip("완성되는 디저트의 id와 개수")]
    public string outputId;
    public int outputCount;
    [Tooltip("받을 때의 보상")]
    public int exp, gold;

    public RecipeData() { }
    public RecipeData(string id, string inputId, int inputCount, float seconds, string outputId, int outputCount, int exp, int gold)
    {
        this.id = id; this.inputId = inputId; this.inputCount = inputCount; this.seconds = seconds;
        this.outputId = outputId; this.outputCount = outputCount; this.exp = exp; this.gold = gold;
    }
}

/// 재료 한 가지와 개수
[Serializable]
public class ItemCount
{
    [Tooltip("부산물이나 디저트의 id")]
    public string id;
    public int count;

    public ItemCount() { }
    public ItemCount(string id, int count) { this.id = id; this.count = count; }
}

/// 땅을 한 번 넓히는 데 드는 재화와 시간
[Serializable]
public class LandCost
{
    public int gold;
    public ItemCount[] items = { };
    [Tooltip("확장이 끝날 때까지 기다리는 시간(초)")]
    public float seconds;

    public LandCost() { }
    public LandCost(int gold, float seconds, params ItemCount[] items) { this.gold = gold; this.seconds = seconds; this.items = items; }
}

/// 구름솜 나무의 한 단계. 비용은 이 단계로 자라는 데 드는 것
[Serializable]
public class TreeStage
{
    public string name;
    [Tooltip("목장에 한꺼번에 풀어놓을 수 있는 양의 수")]
    public int flock;
    [Tooltip("안개가 걷혀 넓힐 수 있는 땅의 수 (처음부터 센 합계. 모두 12곳)")]
    public int lots;
    [Tooltip("같은 공방을 몇 개까지 지을 수 있는지")]
    public int workshopMax;
    [Tooltip("공방을 몇 레벨까지 올릴 수 있는지")]
    public int workshopLevel;
    [Tooltip("이 단계로 자라는 데 필요한 디저트 도감의 별 합계 (쓰이지는 않음)")]
    public int stars;
    public int gold;
    public ItemCount[] items = { };
    [Tooltip("자라는 데 걸리는 시간(초)")]
    public float seconds;
    [Tooltip("다 자라면 받는 양 뽑기권")]
    public int tickets;

    public TreeStage() { }
    public TreeStage(string name, int flock, int lots, int workshopMax, int workshopLevel, int stars, int gold, float seconds, int tickets, params ItemCount[] items)
    {
        this.name = name; this.flock = flock; this.lots = lots; this.workshopMax = workshopMax; this.workshopLevel = workshopLevel;
        this.stars = stars; this.gold = gold; this.seconds = seconds; this.tickets = tickets; this.items = items;
    }
}

/// 디저트 도감의 별 하나
[Serializable]
public class DessertStar
{
    [Tooltip("지금까지 납품한 개수가 이만큼 되면 별을 받음")]
    public int delivered;
    [Tooltip("이 별부터의 판매가 배율 (1.5 = 1.5배)")]
    public float price;
    [Tooltip("별을 받을 때 주는 크리스탈")]
    public int crystals;

    public DessertStar() { }
    public DessertStar(int delivered, float price, int crystals) { this.delivered = delivered; this.price = price; this.crystals = crystals; }
}

/// 처음부터 가지고 있는 양
[Serializable]
public class StartSheep
{
    public string id;
    public int level = 1, shards;

    public StartSheep() { }
    public StartSheep(string id, int level, int shards) { this.id = id; this.level = level; this.shards = shards; }
}
