using System;
using UnityEngine;

/// 진짜 시간대와 날씨. 양의 기분은 이것만 봅니다. 포토 모드의 미리보기는 SkyView에 따로 있습니다.
public class SkyState
{
    public DayTime Time { get; private set; } = DayTime.Day;
    public Weather Weather { get; private set; }
    /// 게임을 시작한 뒤 흐른 시간(초). 기분 보너스가 끝나는 때를 재는 시계
    public float Clock { get; private set; }
    /// 날씨가 바뀔 때까지 남은 시간(초)
    public float SecondsLeft { get; private set; }

    public event Action WeatherChanged;

    readonly GameConfig config;

    public SkyState(GameConfig config)
    {
        this.config = config;
        SetWeather(config.startWeather);
    }

    public void Tick(float seconds)
    {
        Clock += seconds;
        SecondsLeft -= seconds;
        if (SecondsLeft <= 0f) SetWeather(PickNext());
    }

    /// 낮 → 노을 → 밤 → 낮
    public void NextTime() => Time = (DayTime)(((int)Time + 1) % 3);

    public void SetWeather(Weather weather)
    {
        Weather = weather;
        SecondsLeft = Mathf.Max(1f, UnityEngine.Random.Range(config.weatherMinSeconds, config.weatherMaxSeconds));
        WeatherChanged?.Invoke();
    }

    /// 테스트용: 목록의 다음 날씨로
    public void NextWeather()
    {
        int index = Array.FindIndex(config.weathers, w => w.weather == Weather);
        SetWeather(config.weathers[(index + 1) % config.weathers.Length].weather);
    }

    /// 지금과 다른 날씨를 비중에 따라 고름
    Weather PickNext()
    {
        float total = 0f;
        foreach (var data in config.weathers)
            if (data.weather != Weather) total += data.weight;
        float roll = UnityEngine.Random.value * total;
        var last = Weather;
        foreach (var data in config.weathers)
        {
            if (data.weather == Weather) continue;
            last = data.weather;
            roll -= data.weight;
            if (roll < 0f) break;
        }
        return last;
    }
}
