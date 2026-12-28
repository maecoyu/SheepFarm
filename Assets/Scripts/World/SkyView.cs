using System.Collections.Generic;
using UnityEngine;

/// 시간대와 날씨의 "모습": 화면 전체의 색, 비·눈·나뭇잎, 밤에 켜지는 등불.
/// 포토 모드의 미리보기는 여기에만 있어서 진짜 날씨와 양의 기분에는 영향을 주지 않습니다.
[DefaultExecutionOrder(50)] // 카메라가 움직인 뒤에
public class SkyView : MonoBehaviour
{
    // 목장의 모든 것(열기구까지)보다 위에. UI는 그보다 위
    const int TintOrder = 5500;
    public const int LightOrder = 5501;
    const int ParticleOrder = 5600;
    const float FadeSpeed = 2.2f;

    /// 켜져 있는 동안은 진짜 하늘 대신 previewTime, previewWeather를 보여 줌
    public bool Previewing { get; private set; }
    DayTime previewTime;
    Weather previewWeather;

    public DayTime ShownTime => Previewing ? previewTime : Game.I.State.Sky.Time;
    public Weather ShownWeather => Previewing ? previewWeather : Game.I.State.Sky.Weather;
    /// 지금 등불의 밝기 (0~1)
    public float Light { get; private set; }
    public Color Tint => tint.color;

    /// 화면에 떠다니는 것들 한 벌. 종류가 바뀌면 옅어졌다가 새것으로 갈아탐
    class Layer
    {
        public SkyParticles data;
        public float alpha;
        public readonly List<SpriteRenderer> items = new List<SpriteRenderer>();
        public readonly List<Vector3> spots = new List<Vector3>(); // x, y는 화면 안의 위치, z는 저마다 다른 0~1
        public float clock;
    }

    readonly Layer weatherLayer = new Layer(), timeLayer = new Layer();
    static Material lightMaterial;
    Material plain;
    SpriteRenderer tint;
    Transform sky;
    Vector2 lastCamera;

    /// 빛처럼 밝게 겹쳐 그리는 재질
    public static Material LightMaterial
        => lightMaterial != null ? lightMaterial : lightMaterial = Blend(UnityEngine.Rendering.BlendMode.SrcAlpha, UnityEngine.Rendering.BlendMode.One);

    static Material Blend(UnityEngine.Rendering.BlendMode source, UnityEngine.Rendering.BlendMode destination)
    {
        var material = new Material(Resources.Load<Shader>("Shaders/SkyBlend"));
        material.SetFloat("_Src", (float)source);
        material.SetFloat("_Dst", (float)destination);
        return material;
    }

    public void Init()
    {
        tint = Farm.NewSprite("Tint", transform, "white", TintOrder);
        plain = tint.sharedMaterial;
        tint.sharedMaterial = Blend(UnityEngine.Rendering.BlendMode.DstColor, UnityEngine.Rendering.BlendMode.Zero); // 아래 그림에 색을 곱함
        sky = Farm.NewChild("Sky", transform).transform;
        tint.color = TargetTint;
        Light = Game.I.Config.DayTimeOf(ShownTime).light;
        lastCamera = Game.I.Screen.Cam.transform.position;
    }

    Color TargetTint => Game.I.Config.DayTimeOf(ShownTime).tint * Game.I.Config.WeatherOf(ShownWeather).tint;

    public void Preview(DayTime time, Weather weather)
    {
        Previewing = true;
        previewTime = time;
        previewWeather = weather;
    }

    /// 진짜 시간대와 날씨로 돌아감
    public void StopPreview() => Previewing = false;

    void LateUpdate()
    {
        var screen = Game.I.Screen;
        float dt = Time.deltaTime, k = 1f - Mathf.Exp(-FadeSpeed * 1.6f * dt);
        var camera = (Vector2)screen.Cam.transform.position;

        // 색을 곱하는 판은 언제나 화면보다 조금 크게
        tint.transform.position = camera;
        var white = tint.sprite.bounds.size;
        tint.transform.localScale = new Vector3(screen.HalfView.x * 2.2f / white.x, screen.HalfView.y * 2.2f / white.y, 1f);
        tint.color = Color.Lerp(tint.color, TargetTint, k);
        Light = Mathf.Lerp(Light, Game.I.Config.DayTimeOf(ShownTime).light, k);

        // 떠다니는 것은 확대해도 같은 크기로, 카메라를 옮기면 땅에 붙은 것처럼 함께 밀려남
        sky.position = camera;
        sky.localScale = Vector3.one / screen.Zoom;
        var shift = (camera - lastCamera) * screen.Zoom;
        lastCamera = camera;
        var half = screen.Size / 2f / ScreenLayout.UiPerWorld + Vector2.one * 1.5f;
        Animate(weatherLayer, Game.I.Config.WeatherOf(ShownWeather).particles, half, shift, dt);
        Animate(timeLayer, Game.I.Config.DayTimeOf(ShownTime).particles, half, shift, dt);
    }

    void Animate(Layer layer, SkyParticles wanted, Vector2 half, Vector2 shift, float dt)
    {
        if (layer.data != wanted)
        {
            layer.alpha -= dt * FadeSpeed;
            if (layer.alpha > 0f && layer.data != null) wanted = layer.data;
            else Fill(layer, wanted, half);
        }
        else layer.alpha = Mathf.Min(1f, layer.alpha + dt * FadeSpeed);

        var data = layer.data;
        layer.clock += dt;
        for (int i = 0; i < layer.spots.Count; i++)
        {
            var spot = layer.spots[i];
            float own = spot.z, speed = Mathf.Lerp(0.8f, 1.2f, own);
            // 화면 밖으로 나가면 반대쪽에서 다시 들어옴
            spot.x = Mathf.Repeat(spot.x + data.velocity.x * speed * dt - shift.x + half.x, half.x * 2f) - half.x;
            spot.y = Mathf.Repeat(spot.y + data.velocity.y * speed * dt - shift.y + half.y, half.y * 2f) - half.y;
            layer.spots[i] = spot;

            float phase = layer.clock * Mathf.Lerp(0.7f, 1.4f, own) + own * 40f;
            var item = layer.items[i];
            item.transform.localPosition = new Vector3(spot.x + Mathf.Sin(phase) * data.sway, spot.y + Mathf.Cos(phase * 0.8f) * data.sway * 0.5f, 0f);
            item.transform.localRotation = Quaternion.Euler(0f, 0f, data.along ? Mathf.Atan2(data.velocity.y, data.velocity.x) * Mathf.Rad2Deg + 90f : own * 360f * (data.spin != 0f ? 1f : 0f) + layer.clock * data.spin * (own < 0.5f ? 1f : -1f));
            var color = Color.Lerp(data.colorA, data.colorB, Mathf.Repeat(own * 7f, 1f));
            color.a *= layer.alpha * (data.twinkle ? Mathf.Clamp01(Mathf.Sin(phase * 1.7f) * 0.8f + 0.4f) : 1f);
            item.color = color;
        }
    }

    void Fill(Layer layer, SkyParticles data, Vector2 half)
    {
        layer.data = data;
        layer.alpha = 0f;
        layer.spots.Clear();
        int count = string.IsNullOrEmpty(data.sprite) ? 0 : data.count;
        while (layer.items.Count < count) layer.items.Add(Farm.NewSprite("Particle", sky, data.sprite, ParticleOrder));
        for (int i = 0; i < layer.items.Count; i++)
        {
            var item = layer.items[i];
            item.gameObject.SetActive(i < count);
            if (i >= count) continue;
            layer.spots.Add(new Vector3(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y), Random.value));
            item.sprite = Art.Get(data.sprite);
            item.sharedMaterial = data.light ? LightMaterial : plain;
            item.transform.localScale = Vector3.one * Random.Range(data.scale.x, data.scale.y);
        }
    }
}
