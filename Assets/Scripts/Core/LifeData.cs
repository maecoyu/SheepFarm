using System;
using UnityEngine;

// 시간대·날씨·기분·놀이 기구·손님 주문의 "정의". 실제 목록과 숫자는 GameConfigLife.cs에 있습니다.

public enum DayTime { Day, Sunset, Night }
public enum Weather { Sunny, Cloudy, Rain, Wind, Snow }
public enum Mood { Happy, Normal, Gloomy }
public enum PlayKind { None, Swing, Seesaw, Trampoline }

/// 하늘에서 내리거나 떠다니는 것들. 크기와 속도는 기본 배율에서의 월드 단위
[Serializable]
public class SkyParticles
{
    [Tooltip("Assets/Resources/Art 폴더의 그림 파일 이름. 비워 두면 없음")]
    public string sprite;
    public int count;
    [Tooltip("1초에 움직이는 거리")]
    public Vector2 velocity;
    [Tooltip("그림의 배율 (가장 작은 것, 가장 큰 것)")]
    public Vector2 scale = Vector2.one;
    [Tooltip("두 색 사이에서 골고루")]
    public Color colorA = Color.white, colorB = Color.white;
    [Tooltip("좌우로 흔들리는 폭")]
    public float sway;
    [Tooltip("1초에 도는 각도")]
    public float spin;
    [Tooltip("움직이는 방향으로 눕힘 (빗줄기)")]
    public bool along;
    [Tooltip("깜빡임 (반딧불이)")]
    public bool twinkle;
    [Tooltip("빛처럼 밝게 겹침")]
    public bool light;
}

[Serializable]
public class DayTimeData
{
    public DayTime time;
    public string name, icon;
    [Tooltip("목장 전체에 곱해지는 색. 흰색이면 그대로")]
    public Color tint = Color.white;
    [Tooltip("등불의 밝기 (0~1)")]
    public float light;
    public SkyParticles particles = new SkyParticles();
}

[Serializable]
public class WeatherData
{
    public Weather weather;
    public string name, icon;
    [Tooltip("날씨가 바뀔 때 알려 주는 말")]
    public string news;
    [Tooltip("이 날씨가 나올 확률의 비중")]
    public float weight = 1f;
    [Tooltip("목장 전체에 곱해지는 색")]
    public Color tint = Color.white;
    public SkyParticles particles = new SkyParticles();
}

[Serializable]
public class MoodData
{
    public Mood mood;
    public string name, icon;
    public Color color;
    [Tooltip("털을 만드는 데 필요한 먹이의 배율 (0.7 = 30% 적게)")]
    public float food = 1f;
    [Tooltip("양 관리 화면에 보이는 설명")]
    public string effect;
}

/// 주문에 들어가는 디저트 하나. 개수는 min~max 사이에서 정해짐
[Serializable]
public class OrderItem
{
    public string id;
    public int min = 1, max = 1;

    public OrderItem() { }
    public OrderItem(string id, int min, int max) { this.id = id; this.min = min; this.max = max; }
}

/// 손님 주문의 틀
[Serializable]
public class OrderRecipe
{
    public OrderItem[] items = { };
    [Tooltip("바로 납품할 때의 몇 배를 받는지 (1.3 = 30% 더)")]
    public float bonus = 1.3f;
    public int crystals;
    [Tooltip("양 뽑기권 조각")]
    public int pieces;

    public OrderRecipe() { }
    public OrderRecipe(float bonus, int crystals, int pieces, params OrderItem[] items)
    { this.bonus = bonus; this.crystals = crystals; this.pieces = pieces; this.items = items; }
}

[Serializable]
public class CustomerData
{
    public string name, sprite;
    [Tooltip("주문할 때 하는 말. 이 중에서 하나")]
    public string[] lines = { };

    public CustomerData() { }
    public CustomerData(string name, string sprite, params string[] lines) { this.name = name; this.sprite = sprite; this.lines = lines; }
}
