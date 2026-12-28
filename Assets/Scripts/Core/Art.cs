using System.Collections.Generic;
using UnityEngine;

/// Assets/Resources/Art 폴더의 그림을 이름으로 불러옵니다.
/// 그림을 바꾸려면 같은 이름의 PNG 파일로 덮어쓰면 됩니다.
public static class Art
{
    public static readonly Color Outline = new Color(0.357f, 0.227f, 0.161f);
    public static readonly Color Cream = new Color(1f, 0.965f, 0.89f);

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static Font font;

    public static Sprite Get(string name)
    {
        if (cache.TryGetValue(name, out var sprite) && sprite != null) return sprite;
        sprite = Resources.Load<Sprite>("Art/" + name);
        if (sprite == null)
            Debug.LogError($"[솜사탕 양 목장] 그림을 찾을 수 없습니다: Assets/Resources/Art/{name}.png (Texture Type이 'Sprite (2D and UI)' 인지 확인하세요)");
        cache[name] = sprite;
        return sprite;
    }

    public static Font Font
    {
        get
        {
            if (font == null) font = Resources.Load<Font>("Fonts/Jua");
            return font;
        }
    }
}

/// 앞 글자의 받침에 맞춰 조사를 붙여 줍니다. 예: Josa.Add("경작지", "을", "를") → "경작지를"
public static class Josa
{
    public static string Add(string word, string withFinal, string withoutFinal)
    {
        char last = string.IsNullOrEmpty(word) ? '가' : word[word.Length - 1];
        bool hasFinal = last >= '가' && last <= '힣' && (last - '가') % 28 != 0;
        return word + (hasFinal ? withFinal : withoutFinal);
    }
}

public static class Ease
{
    public static float OutQuad(float t) => 1f - (1f - t) * (1f - t);
    public static float InQuad(float t) => t * t;
    public static float InOut(float t) => t * t * (3f - 2f * t);

    /// 살짝 넘쳤다가 돌아오는 튀어나옴
    public static float OutBack(float t)
    {
        float u = t - 1f;
        return 1f + 2.7f * u * u * u + 1.7f * u * u;
    }

    /// a에서 b로 가되 가운데가 height만큼 솟는 포물선
    public static Vector2 Arc(Vector2 a, Vector2 b, float height, float t)
    {
        var p = Vector2.LerpUnclamped(a, b, t);
        p.y += 4f * height * t * (1f - t);
        return p;
    }
}
