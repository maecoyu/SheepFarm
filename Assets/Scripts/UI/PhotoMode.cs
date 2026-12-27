using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// 포토 모드: 게임 UI를 모두 숨기고 목장만 보여 줌. 아래의 바에서 시간대와 날씨를 미리 볼 수 있음.
/// 미리보기는 SkyView의 모습만 바꾸므로 진짜 날씨와 양의 기분은 그대로 흘러갑니다.
public class PhotoMode : MonoBehaviour
{
    const float Cell = 108f, Pad = 18f;
    static readonly Color Bar = new Color(1f, 0.97f, 0.9f, 0.62f), Chosen = new Color(1f, 0.8f, 0.86f, 0.95f), Other = new Color(1f, 1f, 1f, 0.5f);

    public bool IsOpen { get; private set; }
    public bool BarShown => bar.gameObject.activeInHierarchy;

    ScreenLayout screen;
    RectTransform root, bar;
    CanvasGroup game; // 게임 UI 전체
    readonly List<(Image image, DayTime time)> times = new List<(Image, DayTime)>();
    readonly List<(Image image, Weather weather)> weathers = new List<(Image, Weather)>();
    Image hide, exit;
    DayTime time;
    Weather weather;

    public void Init()
    {
        screen = Game.I.Screen;
        game = screen.Frame.gameObject.AddComponent<CanvasGroup>();
        root = Ui.Rect("Photo Mode", screen.Frame.parent); // 게임 UI를 숨겨도 남아 있도록 틀 바깥에
        var panel = Ui.Image("Photo Bar", root, "ui_panel", Bar);
        panel.raycastTarget = true;
        bar = panel.rectTransform;
        foreach (var data in Game.I.Config.dayTimes)
        {
            var value = data.time;
            times.Add((Choice(data.name, data.icon, () => { time = value; Apply(); }), value));
        }
        foreach (var data in Game.I.Config.weathers)
        {
            var value = data.weather;
            weathers.Add((Choice(data.name, data.icon, () => { weather = value; Apply(); }), value));
        }
        hide = Ui.TextButton("바 숨기기", bar, new Color(1f, 1f, 1f, 0.75f), 34, () => ShowBar(false), out _);
        exit = Ui.TextButton("나가기", bar, new Color(1f, 0.8f, 0.86f, 0.9f), 34, Close, out _);
        screen.Changed += Layout;
        Layout();
        root.gameObject.SetActive(false);
    }

    Image Choice(string label, string icon, System.Action onClick)
    {
        var image = Ui.Image("Photo " + label, bar, "ui_fill", Other);
        Ui.Clickable(image, onClick);
        var picture = Ui.Image("Icon", image.transform, icon, Color.white);
        Ui.Place(picture.rectTransform, Ui.Center, Ui.Center, new Vector2(0f, 15f), new Vector2(64f, 64f));
        var text = Ui.Text("Label", image.transform, 26, TextAnchor.MiddleCenter, Art.Outline);
        text.text = label;
        Ui.Place(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(Cell, 32f));
        return image;
    }

    void Layout()
    {
        var frame = screen.Frame;
        Ui.Place(root, Vector2.zero, Vector2.zero, frame.anchoredPosition, frame.sizeDelta);

        // 가로형은 한 줄. 세로형은 두 줄: 시간대와 버튼 / 날씨
        bool two = screen.Portrait;
        const float ButtonWidth = 190f, Between = 36f;
        float timesWidth = times.Count * (Cell + 8f), weathersWidth = weathers.Count * (Cell + 8f), buttonsWidth = ButtonWidth * 2f + 10f;
        float width = Pad * 2f + (two ? Mathf.Max(timesWidth + Between + buttonsWidth, weathersWidth) : timesWidth + weathersWidth + buttonsWidth + Between * 2f);
        var bottom = new Vector2(0.5f, 0f);
        Ui.Place(bar, bottom, bottom, new Vector2(0f, Hud.Gap), new Vector2(width, Pad * 2f + Cell * (two ? 2f : 1f) + (two ? 10f : 0f)));

        for (int i = 0; i < times.Count; i++) Put(times[i].image, Pad + i * (Cell + 8f), Pad, Cell);
        float x = two ? (width - weathersWidth + 8f) / 2f : Pad + timesWidth + Between;
        for (int i = 0; i < weathers.Count; i++) Put(weathers[i].image, x + i * (Cell + 8f), two ? Pad + Cell + 10f : Pad, Cell);
        Put(hide, width - Pad - buttonsWidth, Pad, ButtonWidth);
        Put(exit, width - Pad - ButtonWidth, Pad, ButtonWidth);
    }

    static void Put(Image image, float x, float y, float width)
        => Ui.Place(image.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, Cell));

    public void Open()
    {
        if (IsOpen) return;
        var all = Game.I;
        if (all.Farm.Building) all.Farm.StopBuild();
        all.Seeds.Close();
        all.Info.Close();
        all.LandInfo.Close();
        all.ClosePages();
        IsOpen = true;
        // 처음에는 지금 하늘 그대로
        time = all.State.Sky.Time;
        weather = all.State.Sky.Weather;
        ShowGame(false);
        root.gameObject.SetActive(true);
        ShowBar(true);
        Apply();
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        root.gameObject.SetActive(false);
        ShowGame(true);
        Game.I.Farm.Sky.StopPreview();
    }

    /// 게임 UI와, 목장 위의 말풍선·막대
    void ShowGame(bool show)
    {
        game.alpha = show ? 1f : 0f;
        game.interactable = game.blocksRaycasts = show;
        int markers = 1 << Farm.MarkerLayer;
        screen.Cam.cullingMask = show ? screen.Cam.cullingMask | markers : screen.Cam.cullingMask & ~markers;
    }

    public void ShowBar(bool show) => bar.gameObject.SetActive(show);

    void Apply()
    {
        Game.I.Farm.Sky.Preview(time, weather);
        foreach (var (image, value) in times) image.color = value == time ? Chosen : Other;
        foreach (var (image, value) in weathers) image.color = value == weather ? Chosen : Other;
    }

    public bool Over(Vector2 pixel) => !screen.InFrame(pixel) || Ui.Contains(bar, pixel);
}
