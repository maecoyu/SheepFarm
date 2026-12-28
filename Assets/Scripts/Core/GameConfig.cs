using System;
using UnityEngine;

/// 게임 밸런스 수치 모음.
/// Unity의 Project 창에서 Assets/Resources/GameConfig 를 클릭하면 Inspector에서 숫자를 바꿀 수 있습니다.
[CreateAssetMenu(menuName = "솜사탕 양 목장/게임 설정", fileName = "GameConfig")]
public partial class GameConfig : ScriptableObject
{
    [Header("작물 목록 (씨앗 선택창에 이 순서대로 나옵니다)")]
    public CropData[] crops =
    {
        new CropData("딸기", "crop_strawberry", 5f, 50f, 1),
        new CropData("바닐라꽃", "crop_vanilla", 10f, 80f, 2),
        new CropData("초코콩", "crop_choco", 20f, 130f, 3),
        new CropData("소다베리", "crop_soda", 30f, 180f, 4),
    };

    [Header("밭")]
    [Tooltip("켜면 수확한 뒤 같은 작물이 자동으로 다시 심어집니다. 끄면 매번 빈 밭이 되어 직접 심어야 합니다")]
    public bool autoReplant = true;
    [Tooltip("경작지 가격. 첫 번째부터 순서대로. 줄을 추가하면 놓을 수 있는 경작지도 그만큼 늘어납니다")]
    public int[] landPrices = { 50, 100, 150, 250, 400, 600, 850, 1150, 1500 };
    [Tooltip("처음 시작할 때 가진 골드. 첫 번째 땅 가격보다 크거나 같아야 합니다")]
    public int startGold = 3000;

    [Header("땅 확장")]
    [Tooltip("첫 번째 확장부터 순서대로 드는 재화와 시간. 넓힐 수 있는 땅은 12곳이고, 줄이 모자라면 마지막 줄을 계속 씁니다")]
    public LandCost[] landExpansions =
    {
        new LandCost(300, 30f, new ItemCount("sugar_cube", 3)),
        new LandCost(600, 60f, new ItemCount("choco_chip", 5)),
        new LandCost(1000, 120f, new ItemCount("fruit_piece", 6), new ItemCount("milk_pudding", 2)),
        new LandCost(1500, 180f, new ItemCount("sugar_cube", 8), new ItemCount("choco_cookie", 2)),
        new LandCost(2200, 300f, new ItemCount("choco_chip", 8), new ItemCount("berry_tanghulu", 3)),
        new LandCost(3000, 420f, new ItemCount("tea_leaf", 8), new ItemCount("milk_pudding", 4)),
        new LandCost(4000, 600f, new ItemCount("popping_candy", 8), new ItemCount("matcha_latte", 3)),
        new LandCost(5200, 780f, new ItemCount("fruit_piece", 12), new ItemCount("soda_bingsu", 3)),
        new LandCost(6600, 960f, new ItemCount("choco_cookie", 5), new ItemCount("berry_tanghulu", 5)),
        new LandCost(8200, 1200f, new ItemCount("matcha_latte", 5), new ItemCount("soda_bingsu", 5)),
        new LandCost(10000, 1500f, new ItemCount("milk_pudding", 8), new ItemCount("choco_cookie", 8)),
        new LandCost(12000, 1800f, new ItemCount("berry_tanghulu", 8), new ItemCount("matcha_latte", 8), new ItemCount("soda_bingsu", 8)),
    };

    [Header("구름솜 나무 (첫 줄이 1단계)")]
    public TreeStage[] treeStages =
    {
        new TreeStage("새싹", 3, 0, 1, 2, 0, 0, 0f, 0),
        new TreeStage("어린나무", 4, 2, 1, 4, 2, 500, 30f, 1, new ItemCount("milk_pudding", 2), new ItemCount("choco_cookie", 2)),
        new TreeStage("몽글나무", 5, 4, 2, 6, 5, 1500, 120f, 2, new ItemCount("milk_pudding", 3), new ItemCount("berry_tanghulu", 3)),
        new TreeStage("구름나무", 6, 6, 2, 8, 9, 3500, 300f, 2, new ItemCount("choco_cookie", 5), new ItemCount("matcha_latte", 5)),
        new TreeStage("무지개나무", 8, 9, 3, 10, 14, 8000, 600f, 3, new ItemCount("berry_tanghulu", 8), new ItemCount("soda_bingsu", 8)),
        new TreeStage("별빛나무", 10, 12, 3, 12, 20, 15000, 1200f, 5, new ItemCount("matcha_latte", 10), new ItemCount("soda_bingsu", 10)),
    };

    [Header("디저트 도감 (첫 줄이 별 1개)")]
    public DessertStar[] dessertStars =
    {
        new DessertStar(10, 1.1f, 1),
        new DessertStar(30, 1.25f, 2),
        new DessertStar(80, 1.45f, 3),
        new DessertStar(200, 1.7f, 5),
        new DessertStar(500, 2f, 10),
    };
    [Tooltip("모든 디저트가 별 몇 개가 되면 전체 판매가 보너스를 받는지")]
    public int dessertBonusStars = 3;
    [Tooltip("전체 판매가 보너스 (0.05 = 5%)")]
    public float dessertBonus = 0.05f;

    [Header("디저트 공방 (건설 화면의 구조물 탭에 나옵니다)")]
    public BuildingData[] workshops =
    {
        new BuildingData("밀크 공방", "shop_milk_workshop", BuildCategory.Structure, 300, 3, "milk_workshop", "milk_pudding") { light = 1.3f, lightHeight = 0.6f },
        new BuildingData("초코 베이커리", "shop_choco_bakery", BuildCategory.Structure, 500, 3, "choco_bakery", "choco_cookie") { light = 1.3f, lightHeight = 0.6f },
        new BuildingData("과일 사탕 가판대", "shop_fruit_stand", BuildCategory.Structure, 800, 3, "fruit_stand", "berry_tanghulu") { treeStage = 2, light = 1.3f, lightHeight = 0.6f },
        new BuildingData("말차 찻집", "shop_tea_house", BuildCategory.Structure, 1200, 3, "tea_house", "matcha_latte") { treeStage = 3, light = 1.3f, lightHeight = 0.6f },
        new BuildingData("소다 빙수 가게", "shop_ice_parlor", BuildCategory.Structure, 1500, 3, "ice_parlor", "soda_bingsu") { treeStage = 4, light = 1.3f, lightHeight = 0.6f },
    };
    [Tooltip("공방 하나에 한꺼번에 걸어 둘 수 있는 개수")]
    [Range(1, 6)] public int queueSlots = 4;
    [Tooltip("공방 레벨이 1 오를 때마다 줄어드는 제작 시간 (0.04 = 4%)")]
    [Range(0f, 0.08f)] public float workshopTimePerLevel = 0.04f;

    [Header("레시피")]
    public RecipeData[] recipes =
    {
        new RecipeData("milk_pudding", "sugar_cube", 3, 10f, "milk_pudding", 1, 3, 10),
        new RecipeData("choco_cookie", "choco_chip", 3, 15f, "choco_cookie", 1, 4, 15),
        new RecipeData("berry_tanghulu", "fruit_piece", 3, 12f, "berry_tanghulu", 1, 4, 12),
        new RecipeData("matcha_latte", "tea_leaf", 3, 18f, "matcha_latte", 1, 5, 18),
        new RecipeData("soda_bingsu", "popping_candy", 3, 20f, "soda_bingsu", 1, 5, 20),
    };

    [Header("부산물과 디저트")]
    public ItemData[] items =
    {
        new ItemData("sugar_cube", "각설탕", false, 0, 9),
        new ItemData("choco_chip", "초코칩", false, 0, 9),
        new ItemData("fruit_piece", "과일 조각", false, 0, 9),
        new ItemData("tea_leaf", "향긋한 찻잎", false, 0, 3),
        new ItemData("popping_candy", "팝핑 캔디", false, 0, 3),
        new ItemData("milk_pudding", "우유 푸딩", true, 60, 0),
        new ItemData("choco_cookie", "초코 쿠키", true, 90, 0),
        new ItemData("berry_tanghulu", "딸기 탕후루", true, 75, 0),
        new ItemData("matcha_latte", "말차 라떼", true, 110, 0),
        new ItemData("soda_bingsu", "소다 빙수", true, 125, 0),
    };

    [Header("구조물 (건설 화면에 이 순서대로 나옵니다. 지금은 모두 장식)")]
    public BuildingData[] structures =
    {
        new BuildingData("솜사탕 나무", "tree", BuildCategory.Structure, 80, 0),
        new BuildingData("막대사탕", "lollipop", BuildCategory.Structure, 60, 0),
        new BuildingData("별사탕 가로등", "decor_lamp", BuildCategory.Structure, 150, 0) { light = 1.9f, lightHeight = 1.35f },
        new BuildingData("간식 가판대", "stall", BuildCategory.Structure, 300, 0) { light = 1.1f, lightHeight = 0.7f },
        new BuildingData("헛간", "barn", BuildCategory.Structure, 500, 0) { light = 1.2f, lightHeight = 0.6f },
    };

    [Header("디저트 장식 (도감의 별을 모으면 지을 수 있음)")]
    public BuildingData[] ornaments =
    {
        new BuildingData("우유 푸딩 장식", "decor_milk_pudding", BuildCategory.Structure, 400, 0) { dessertId = "milk_pudding", dessertStars = 3 },
        new BuildingData("초코 쿠키 장식", "decor_choco_cookie", BuildCategory.Structure, 400, 0) { dessertId = "choco_cookie", dessertStars = 3 },
        new BuildingData("딸기 탕후루 장식", "decor_berry_tanghulu", BuildCategory.Structure, 400, 0) { dessertId = "berry_tanghulu", dessertStars = 3 },
        new BuildingData("말차 라떼 장식", "decor_matcha_latte", BuildCategory.Structure, 400, 0) { dessertId = "matcha_latte", dessertStars = 3 },
        new BuildingData("소다 빙수 장식", "decor_soda_bingsu", BuildCategory.Structure, 400, 0) { dessertId = "soda_bingsu", dessertStars = 3 },
    };

    [Header("양 목록")]
    public SheepData[] sheep =
    {
        new SheepData("milk", "우유 양", SheepAttribute.Milk, Rarity.Normal, Color.white, "milk_time_reduce"),
        new SheepData("cream", "생크림 양", SheepAttribute.Milk, Rarity.Rare, new Color(1f, 0.95f, 0.78f), "milk_time_reduce"),
        new SheepData("choco", "초코 양", SheepAttribute.Choco, Rarity.Rare, new Color(0.72f, 0.54f, 0.45f), "choco_yield_up"),
        new SheepData("cocoa", "코코아 양", SheepAttribute.Choco, Rarity.Normal, new Color(0.87f, 0.73f, 0.62f), "choco_yield_up"),
        new SheepData("berry", "딸기 양", SheepAttribute.Fruit, Rarity.Epic, new Color(1f, 0.71f, 0.77f), "fruit_time_reduce"),
        new SheepData("peach", "복숭아 양", SheepAttribute.Fruit, Rarity.Normal, new Color(1f, 0.83f, 0.7f), "fruit_time_reduce"),
        new SheepData("matcha", "말차 양", SheepAttribute.Tea, Rarity.Normal, new Color(0.77f, 0.89f, 0.64f), "tea_yield_up"),
        new SheepData("earlgrey", "얼그레이 양", SheepAttribute.Tea, Rarity.Rare, new Color(0.78f, 0.74f, 0.86f), "tea_yield_up"),
        new SheepData("soda", "소다 양", SheepAttribute.Ice, Rarity.Normal, new Color(0.7f, 0.88f, 1f), "ice_time_reduce"),
        new SheepData("mint", "민트 빙수 양", SheepAttribute.Ice, Rarity.Epic, new Color(0.66f, 0.94f, 0.86f), "ice_time_reduce"),
    };
    [Tooltip("처음부터 가지고 있는 양")]
    public StartSheep[] startSheep = { new StartSheep("milk", 1, 4), new StartSheep("choco", 1, 6), new StartSheep("berry", 1, 2) };

    [Header("양의 속성·등급·고유 능력")]
    public AttributeData[] attributes =
    {
        new AttributeData(SheepAttribute.Milk, "밀크", new Color(0.75f, 0.88f, 1f), "sugar_cube", Weather.Sunny, Weather.Rain),
        new AttributeData(SheepAttribute.Choco, "초코", new Color(0.87f, 0.7f, 0.57f), "choco_chip", Weather.Cloudy, Weather.Wind),
        new AttributeData(SheepAttribute.Fruit, "과일", new Color(1f, 0.72f, 0.77f), "fruit_piece", Weather.Wind, Weather.Snow),
        new AttributeData(SheepAttribute.Tea, "티", new Color(0.72f, 0.88f, 0.6f), "tea_leaf", Weather.Rain, Weather.Sunny),
        new AttributeData(SheepAttribute.Ice, "아이스", new Color(0.66f, 0.92f, 0.95f), "popping_candy", Weather.Snow, Weather.Sunny),
    };
    public RarityData[] rarities =
    {
        new RarityData(Rarity.Normal, "일반", new Color(0.74f, 0.78f, 0.72f), 1, 70f, 10f, 4f, 1f),
        new RarityData(Rarity.Rare, "희귀", new Color(0.47f, 0.72f, 1f), 2, 24f, 15f, 4.5f, 1.5f),
        new RarityData(Rarity.Epic, "영웅", new Color(0.8f, 0.52f, 1f), 3, 6f, 20f, 5f, 2f),
    };
    public SkillData[] skills =
    {
        new SkillData("milk_time_reduce", SkillKind.TimeReduce, "milk_pudding"),
        new SkillData("choco_yield_up", SkillKind.YieldUp, "choco_cookie"),
        new SkillData("fruit_time_reduce", SkillKind.TimeReduce, "berry_tanghulu"),
        new SkillData("tea_yield_up", SkillKind.YieldUp, "matcha_latte"),
        new SkillData("ice_time_reduce", SkillKind.TimeReduce, "soda_bingsu"),
    };

    [Header("양 뽑기와 강화")]
    [Tooltip("한 번 뽑는 데 드는 골드")]
    public int drawGold = 100;
    [Tooltip("이미 있는 양이 나왔을 때 받는 강화 조각")]
    public int shardsPerDuplicate = 3;
    public int sheepMaxLevel = 10;
    [Tooltip("Lv.1 → 2 강화에 드는 골드")]
    public int upgradeGoldBase = 100;
    [Tooltip("레벨이 오를 때마다 강화 골드가 몇 배가 되는지")]
    public float upgradeGoldGrowth = 1.7f;
    [Tooltip("Lv.1 → 2 강화에 드는 조각과, 레벨마다 늘어나는 조각")]
    public int upgradeShardsBase = 2, upgradeShardsPerLevel = 1;
    [Tooltip("레벨마다 부산물이 하나 더 나올 확률이 얼마나 오르는지 (0.05 = 5%)")]
    public float extraDropPerLevel = 0.05f;
    [Tooltip("레벨마다 털 골드가 얼마나 늘어나는지 (0.1 = 10%)")]
    public float woolBonusPerLevel = 0.1f;

    [Header("양")]
    [Tooltip("양이 걸어 다니는 속도")]
    public float sheepSpeed = 0.9f;
    [Tooltip("먹은 직후 몸이 부푸는 배율")]
    public float eatPuffScale = 1.2f;

    [Tooltip("양을 몇 초 누르고 있어야 집어 올려지는지")]
    [Range(0.1f, 1f)] public float sheepHoldSeconds = 0.18f;

    [Header("솜사탕 털 → 동전")]
    [Tooltip("양이 한 번 털 때 튀어나오는 솜사탕(동전) 개수")]
    public int puffsPerShake = 6;
    [Tooltip("동전 하나의 골드")]
    public int goldPerPuff = 5;

    [Header("성장")]
    [Tooltip("밭 한 칸 수확 시 경험치")]
    public int expPerHarvest = 2;
    [Tooltip("레벨업에 필요한 경험치 = 이 값 × 현재 레벨")]
    public int expPerLevel = 20;

    [Header("가이드 퀘스트 (한 바퀴 돌 때마다 목표가 조금씩 늘어남)")]
    public int questHarvest = 3;
    public int questFeed = 2;
    public int questGold = 100;
    [Tooltip("퀘스트 완료 보상 골드")]
    public int questRewardGold = 50;
    [Tooltip("퀘스트 완료 보상 경험치")]
    public int questRewardExp = 10;
    [Tooltip("'골드 모으기' 퀘스트를 깼을 때 주는 설탕 결정")]
    public int questRewardCrystal = 1;

    [Header("화면 확대/축소 (1 = 기본 크기)")]
    [Tooltip("가장 멀리 볼 때의 배율")]
    [Range(0.5f, 1f)] public float zoomMin = 0.7f;
    [Tooltip("가장 가까이 볼 때의 배율. 2보다 크면 그림이 흐려질 수 있습니다")]
    [Range(1f, 3f)] public float zoomMax = 2f;
    [Tooltip("마우스 휠 한 칸에 몇 배씩 커지는지")]
    [Range(1.02f, 1.5f)] public float zoomWheelStep = 1.15f;

    [Header("별사탕 열기구")]
    [Tooltip("열기구가 다시 나타나기까지 최소 시간(초)")]
    public float balloonMinInterval = 20f;
    [Tooltip("열기구가 다시 나타나기까지 최대 시간(초)")]
    public float balloonMaxInterval = 30f;
    [Tooltip("열기구가 화면을 가로지르는 시간(초)")]
    public float balloonCrossSeconds = 10f;
    [Tooltip("열기구를 터치했을 때 받는 골드")]
    public int balloonGold = 50;

    // ---------------------------------------------------------------- id로 찾기

    public ItemData Item(string id) => Find(items, i => i.id == id, id);
    public RecipeData Recipe(string id) => Find(recipes, r => r.id == id, id);
    public SkillData Skill(string id) => Find(skills, s => s.id == id, id);
    public AttributeData AttributeOf(SheepAttribute attribute) => Find(attributes, a => a.attribute == attribute, attribute.ToString());
    public RarityData RarityOf(Rarity rarity) => Find(rarities, r => r.rarity == rarity, rarity.ToString());

    static T Find<T>(T[] list, Predicate<T> match, string id) where T : class
        => Array.Find(list, match) ?? throw new ArgumentException($"GameConfig에 '{id}'이(가) 없습니다. id의 철자를 확인하세요.");
}

/// 건설 화면의 탭
public enum BuildCategory { Farm, Structure, Play }

[Serializable]
public class BuildingData
{
    [Tooltip("화면에 보이는 이름")]
    public string name;
    [Tooltip("Assets/Resources/Art 폴더의 그림 파일 이름")]
    public string sprite;
    [Tooltip("건설 화면의 어느 탭에 나오는지 (Farm = 농사, Structure = 구조물, Play = 놀이 기구)")]
    public BuildCategory category;
    [Tooltip("하나를 짓는 데 드는 골드")]
    public int price;
    [Tooltip("최대 몇 개까지 지을 수 있는지. 0이면 제한 없음. 공방은 구름솜 나무의 단계에 따라 더 적을 수 있음")]
    public int maxCount;
    [Tooltip("공방일 때만: 고유한 id와, 만들 수 있는 레시피의 id 목록")]
    public string id;
    public string[] recipes;
    [Tooltip("구름솜 나무가 이 단계가 되면 지을 수 있음")]
    public int treeStage;
    [Tooltip("디저트 도감에서 이 디저트의 별이 dessertStars개가 되면 지을 수 있음. 비워 두면 조건 없음")]
    public string dessertId;
    public int dessertStars;
    [Tooltip("가로세로 몇 칸을 차지하는지. 0이나 1이면 한 칸")]
    public int size = 1;
    [Tooltip("밤에 켜지는 불빛의 크기와 높이 (월드 단위). 0이면 불빛 없음")]
    public float light, lightHeight;
    [Tooltip("놀이 기구일 때만: 움직이는 방식, 노는 시간(초), 기분이 좋게 유지되는 시간(초)")]
    public PlayKind play;
    public float playSeconds, happySeconds;

    public bool IsWorkshop => recipes != null && recipes.Length > 0;

    public BuildingData() { }

    public BuildingData(string name, string sprite, BuildCategory category, int price, int maxCount, string id = null, params string[] recipes)
    {
        this.name = name;
        this.sprite = sprite;
        this.category = category;
        this.price = price;
        this.maxCount = maxCount;
        this.id = id;
        this.recipes = recipes;
    }
}

[Serializable]
public class CropData
{
    [Tooltip("화면에 보이는 이름")]
    public string name;
    [Tooltip("Assets/Resources/Art 폴더의 그림 파일 이름")]
    public string sprite;
    [Tooltip("다 자라는 데 걸리는 시간(초)")]
    public float growSeconds;
    [Tooltip("밭 한 칸을 수확했을 때 양의 배고픔 게이지가 차는 양 (100이면 배부름)")]
    public float food;
    [Tooltip("이 작물을 심을 수 있게 되는 레벨")]
    public int unlockLevel;

    public CropData() { }

    public CropData(string name, string sprite, float growSeconds, float food, int unlockLevel)
    {
        this.name = name;
        this.sprite = sprite;
        this.growSeconds = growSeconds;
        this.food = food;
        this.unlockLevel = unlockLevel;
    }

    /// "45초", "3분 20초"
    public static string TimeText(float seconds)
    {
        int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
        if (total < 60) return $"{total}초";
        return total % 60 == 0 ? $"{total / 60}분" : $"{total / 60}분 {total % 60}초";
    }
}
