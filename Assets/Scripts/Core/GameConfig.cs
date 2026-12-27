using System;
using UnityEngine;

/// 게임 밸런스 수치 모음.
/// Unity의 Project 창에서 Assets/Resources/GameConfig 를 클릭하면 Inspector에서 숫자를 바꿀 수 있습니다.
[CreateAssetMenu(menuName = "솜사탕 양 목장/게임 설정", fileName = "GameConfig")]
public class GameConfig : ScriptableObject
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
    public int startGold = 100;

    [Header("구조물 (건설 화면에 이 순서대로 나옵니다. 지금은 모두 장식)")]
    public BuildingData[] structures =
    {
        new BuildingData("솜사탕 나무", "tree", BuildCategory.Structure, 80, 10),
        new BuildingData("막대사탕", "lollipop", BuildCategory.Structure, 60, 10),
        new BuildingData("간식 가판대", "stall", BuildCategory.Structure, 300, 3),
        new BuildingData("헛간", "barn", BuildCategory.Structure, 500, 2),
    };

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
}

/// 건설 화면의 탭
public enum BuildCategory { Farm, Structure }

[Serializable]
public class BuildingData
{
    [Tooltip("화면에 보이는 이름")]
    public string name;
    [Tooltip("Assets/Resources/Art 폴더의 그림 파일 이름")]
    public string sprite;
    [Tooltip("건설 화면의 어느 탭에 나오는지 (Farm = 농사, Structure = 구조물)")]
    public BuildCategory category;
    [Tooltip("하나를 짓는 데 드는 골드")]
    public int price;
    [Tooltip("최대 몇 개까지 지을 수 있는지 (처음부터 놓여 있는 것도 포함)")]
    public int maxCount;

    public BuildingData() { }

    public BuildingData(string name, string sprite, BuildCategory category, int price, int maxCount)
    {
        this.name = name;
        this.sprite = sprite;
        this.category = category;
        this.price = price;
        this.maxCount = maxCount;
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
