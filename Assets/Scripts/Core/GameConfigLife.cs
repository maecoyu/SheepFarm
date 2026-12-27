using System;
using UnityEngine;

/// 게임 설정 중 시간대·날씨·기분·놀이 기구·손님 주문. Inspector에서는 GameConfig 하나에 이어서 보입니다.
public partial class GameConfig
{
    [Header("시간대 (화면의 버튼으로 바꿈)")]
    public DayTimeData[] dayTimes =
    {
        new DayTimeData { time = DayTime.Day, name = "낮", icon = "time_day" },
        new DayTimeData { time = DayTime.Sunset, name = "노을", icon = "time_sunset", tint = new Color(1f, 0.8f, 0.68f), light = 0.45f },
        new DayTimeData
        {
            time = DayTime.Night, name = "밤", icon = "time_night", tint = new Color(0.48f, 0.53f, 0.76f), light = 1f,
            particles = new SkyParticles { sprite = "glow", count = 16, velocity = new Vector2(0.15f, 0.08f), scale = new Vector2(0.12f, 0.24f), colorA = new Color(1f, 0.95f, 0.5f), colorB = new Color(0.8f, 1f, 0.6f), sway = 0.6f, twinkle = true, light = true },
        },
    };

    [Header("날씨 (저절로 바뀜)")]
    public WeatherData[] weathers =
    {
        new WeatherData
        {
            weather = Weather.Sunny, name = "맑음", icon = "weather_sunny", news = "하늘이 맑게 갰어요!", weight = 28f,
            particles = new SkyParticles { sprite = "glow", count = 9, velocity = new Vector2(0.18f, 0.05f), scale = new Vector2(0.8f, 2f), colorA = new Color(1f, 0.95f, 0.7f, 0.2f), colorB = new Color(1f, 1f, 0.9f, 0.12f), sway = 0.3f, light = true },
        },
        new WeatherData
        {
            weather = Weather.Cloudy, name = "흐림", icon = "weather_cloudy", news = "구름이 몰려왔어요!", weight = 20f, tint = new Color(0.86f, 0.89f, 0.94f),
            particles = new SkyParticles { sprite = "fog", count = 7, velocity = new Vector2(0.45f, 0f), scale = new Vector2(1.6f, 2.6f), colorA = new Color(0.25f, 0.32f, 0.42f, 0.2f), colorB = new Color(0.3f, 0.36f, 0.45f, 0.14f) },
        },
        new WeatherData
        {
            weather = Weather.Rain, name = "비", icon = "weather_rain", news = "비가 내려요!", weight = 18f, tint = new Color(0.76f, 0.83f, 0.93f),
            particles = new SkyParticles { sprite = "fx_rain", count = 170, velocity = new Vector2(-2.4f, -13f), scale = new Vector2(1.1f, 2f), colorA = new Color(0.95f, 0.98f, 1f, 0.95f), colorB = new Color(0.6f, 0.82f, 1f, 0.7f), along = true },
        },
        new WeatherData
        {
            weather = Weather.Wind, name = "바람", icon = "weather_wind", news = "바람이 살랑살랑 불어요!", weight = 18f,
            particles = new SkyParticles { sprite = "fx_leaf", count = 24, velocity = new Vector2(5.5f, -1.1f), scale = new Vector2(0.6f, 1.2f), colorA = new Color(0.5f, 0.78f, 0.42f), colorB = new Color(1f, 0.68f, 0.78f), sway = 0.8f, spin = 170f },
        },
        new WeatherData
        {
            weather = Weather.Snow, name = "눈", icon = "weather_snow", news = "눈이 내려요!", weight = 16f, tint = new Color(0.92f, 0.96f, 1f),
            particles = new SkyParticles { sprite = "fx_snow", count = 80, velocity = new Vector2(-0.35f, -1.4f), scale = new Vector2(0.3f, 0.95f), colorA = Color.white, colorB = new Color(0.93f, 0.97f, 1f, 0.8f), sway = 0.4f },
        },
    };
    public Weather startWeather = Weather.Sunny;
    [Tooltip("날씨가 바뀌기까지 걸리는 시간(초). 두 값 사이에서 정해짐")]
    public float weatherMinSeconds = 90f, weatherMaxSeconds = 150f;
    [Tooltip("날씨 버튼 아래의 [테스트] 버튼. 출시할 때는 끄세요")]
    public bool weatherTestButton = true;

    [Header("양의 기분 (좋아하는·싫어하는 날씨는 위의 속성 목록에)")]
    public MoodData[] moods =
    {
        new MoodData { mood = Mood.Happy, name = "좋음", icon = "mood_happy", color = new Color(1f, 0.9f, 0.6f), food = 0.7f, effect = "기분 좋음!" },
        new MoodData { mood = Mood.Normal, name = "보통", icon = "mood_normal", color = new Color(0.94f, 0.9f, 0.82f), food = 1f, effect = "평온해요." },
        new MoodData { mood = Mood.Gloomy, name = "시무룩", icon = "mood_gloomy", color = new Color(0.82f, 0.87f, 0.94f), food = 1f, effect = "시무룩해요." },
    };

    [Header("놀이 기구 (건설 화면의 놀이 기구 탭)")]
    public BuildingData[] playgrounds =
    {
        new BuildingData("솜사탕 트램펄린", "play_trampoline", BuildCategory.Play, 500, 0) { play = PlayKind.Trampoline, playSeconds = 5f, happySeconds = 120f },
        new BuildingData("마시멜로 시소", "play_seesaw", BuildCategory.Play, 900, 0) { play = PlayKind.Seesaw, size = 2, playSeconds = 6f, happySeconds = 180f },
        new BuildingData("구름 그네", "play_swing", BuildCategory.Play, 1500, 0) { play = PlayKind.Swing, size = 2, playSeconds = 7f, happySeconds = 300f },
    };

    [Header("손님 주문판")]
    [Tooltip("한꺼번에 걸려 있는 주문의 수")]
    [Range(1, 4)] public int orderSlots = 4;
    [Tooltip("납품한 뒤 새 손님이 오기까지, 새로고침을 다시 누를 수 있기까지의 시간(초)")]
    public float orderNextSeconds = 8f, orderRefreshSeconds = 15f;
    [Tooltip("양 뽑기권 한 장이 되는 조각의 수")]
    public int piecesPerTicket = 5;
    public CustomerData[] customers =
    {
        new CustomerData("토끼 손님", "customer_rabbit", "달콤한 게 먹고 싶어요!", "오늘은 소풍 가는 날이에요."),
        new CustomerData("곰 손님", "customer_bear", "배가 많이 고파요…", "친구와 나눠 먹을 거예요."),
        new CustomerData("고양이 손님", "customer_cat", "예쁘게 담아 주세요.", "낮잠 자고 먹을 거예요."),
        new CustomerData("여우 손님", "customer_fox", "소문 듣고 왔어요!", "선물할 거예요. 부탁해요!"),
        new CustomerData("오리 손님", "customer_duck", "아이들이 기다려요!", "늘 먹던 걸로 주세요."),
    };
    [Tooltip("주문의 종류. 지금 만들 수 있는 디저트로만 된 것 중에서 나옴")]
    public OrderRecipe[] orderRecipes =
    {
        new OrderRecipe(1.3f, 1, 0, new OrderItem("milk_pudding", 2, 4)),
        new OrderRecipe(1.3f, 1, 0, new OrderItem("choco_cookie", 2, 4)),
        new OrderRecipe(1.4f, 1, 1, new OrderItem("milk_pudding", 1, 2), new OrderItem("choco_cookie", 1, 2)),
        new OrderRecipe(1.5f, 1, 1, new OrderItem("milk_pudding", 2, 3), new OrderItem("choco_cookie", 2, 3)),
        new OrderRecipe(1.3f, 1, 0, new OrderItem("berry_tanghulu", 2, 4)),
        new OrderRecipe(1.4f, 1, 1, new OrderItem("berry_tanghulu", 1, 3), new OrderItem("milk_pudding", 1, 2)),
        new OrderRecipe(1.4f, 1, 1, new OrderItem("berry_tanghulu", 1, 3), new OrderItem("choco_cookie", 1, 2)),
        new OrderRecipe(1.3f, 2, 0, new OrderItem("matcha_latte", 2, 4)),
        new OrderRecipe(1.4f, 2, 1, new OrderItem("matcha_latte", 1, 3), new OrderItem("choco_cookie", 1, 3)),
        new OrderRecipe(1.5f, 2, 1, new OrderItem("matcha_latte", 1, 3), new OrderItem("berry_tanghulu", 1, 3)),
        new OrderRecipe(1.3f, 2, 0, new OrderItem("soda_bingsu", 2, 4)),
        new OrderRecipe(1.5f, 2, 1, new OrderItem("soda_bingsu", 1, 3), new OrderItem("milk_pudding", 1, 3)),
        new OrderRecipe(1.5f, 3, 1, new OrderItem("soda_bingsu", 2, 3), new OrderItem("matcha_latte", 2, 3)),
    };

    public DayTimeData DayTimeOf(DayTime time) => Find(dayTimes, d => d.time == time, time.ToString());
    public WeatherData WeatherOf(Weather weather) => Find(weathers, w => w.weather == weather, weather.ToString());
    public MoodData MoodOf(Mood mood) => Find(moods, m => m.mood == mood, mood.ToString());
}
