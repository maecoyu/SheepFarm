using System;
using UnityEngine;
using UnityEngine.UI;

/// UI 부품을 코드로 만들 때 쓰는 도우미
public static class Ui
{
    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    /// 부모의 anchor 지점(0~1)에 맞춰 놓습니다. pivot은 자기 자신의 기준점.
    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    public static Image Image(string name, Transform parent, string sprite, Color color)
    {
        var img = Rect(name, parent).gameObject.AddComponent<Image>();
        img.sprite = Art.Get(sprite);
        img.color = color;
        img.raycastTarget = false;
        if (sprite.StartsWith("ui_")) img.type = UnityEngine.UI.Image.Type.Sliced;
        return img;
    }

    /// 글자가 칸보다 길면 최소 크기까지 줄여서 맞춤
    public static void Fit(Text text, int minSize)
    {
        text.resizeTextMaxSize = text.fontSize;
        text.resizeTextMinSize = minSize;
        text.resizeTextForBestFit = true;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
    }

    public static Text Text(string name, Transform parent, int size, TextAnchor align, Color color)
    {
        var text = Rect(name, parent).gameObject.AddComponent<Text>();
        text.font = Art.Font;
        text.fontSize = size;
        text.alignment = align;
        text.color = color;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    /// 색깔 있는 글자 버튼
    public static Image TextButton(string label, Transform parent, Color color, int fontSize, Action onClick, out Text text)
    {
        var image = Image("Button " + label, parent, "ui_panel", color);
        Clickable(image, onClick);
        text = Text("Label", image.transform, fontSize, TextAnchor.MiddleCenter, Art.Outline);
        text.text = label;
        Place(text.rectTransform, Center, Center, Vector2.zero, new Vector2(100f, fontSize + 10f));
        return image;
    }

    /// 창 오른쪽 위의 닫기(X) 버튼
    public static void CloseButton(RectTransform panel, Action onClick)
    {
        var close = Image("Close", panel, "icon_close", Color.white);
        Place(close.rectTransform, Vector2.one, Center, new Vector2(-22f, -22f), new Vector2(84f, 84f));
        Clickable(close, onClick);
    }

    public static bool Contains(RectTransform rt, Vector2 pixel)
        => rt.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rt, pixel, null);

    public static void Clickable(Image image, Action onClick)
    {
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() =>
        {
            if (Game.I != null) Game.I.Sfx.Play(Sfx.Clip.Tap); // 동작 확인 씬에는 Game이 없음
            onClick();
        });
    }
}

/// 왼쪽부터 차오르는 막대
public class UiBar
{
    public readonly RectTransform Root;
    public readonly Image Fill;
    readonly RectTransform fillRect;

    public UiBar(string name, Transform parent, Color color)
    {
        var back = Ui.Image(name, parent, "ui_fill", Art.Outline);
        Root = back.rectTransform;
        Fill = Ui.Image("Fill", Root, "ui_fill", color);
        fillRect = Fill.rectTransform;
    }

    public void Set(float ratio)
    {
        ratio = Mathf.Clamp01(ratio);
        var inner = Root.sizeDelta - new Vector2(8f, 8f);
        Fill.enabled = ratio > 0.01f;
        Ui.Place(fillRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(inner.x * ratio, inner.y));
    }
}
