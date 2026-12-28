using System;
using UnityEngine;
using UnityEngine.UI;

/// 모든 창의 공통 틀. 새 창을 만들 때는 반드시 이것을 상속합니다.
///  - 팝업: 뒤가 어두워지고, 오른쪽 위에 X 버튼 (바깥을 눌러도 닫힘)
///  - 전체 화면: 화면을 다 덮고, 오른쪽 위에 뒤로가기 버튼
public abstract class Window : MonoBehaviour
{
    /// 지금 열려 있는 창 (한 번에 하나만)
    public static Window Current { get; private set; }

    public bool IsOpen => Current == this;

    protected RectTransform Panel { get; private set; }

    RectTransform root, cover;
    Text goldText;
    bool fullScreen;
    float openTime;

    protected void CreatePopup(string title, Vector2 size)
    {
        CreateRoot(title, new Color(0.2f, 0.12f, 0.08f, 0.55f), Close);
        var panel = Ui.Image("Window", root, "ui_panel", Art.Cream);
        panel.raycastTarget = true; // 창 안쪽 빈 곳을 눌러도 닫히지 않게
        Panel = panel.rectTransform;
        Ui.Place(Panel, Ui.Center, Ui.Center, Vector2.zero, size);
        CreateHeader(title, -8f, new Vector2(-150f, -72f));
        CornerButton("icon_close", new Vector2(-22f, -22f), 88f);
        Finish();
    }

    protected void CreateFullScreen(string title, Color background)
    {
        fullScreen = true;
        CreateRoot(title, background, null);
        Panel = Ui.Rect("Window", root);
        Ui.Place(Panel, Ui.Center, Ui.Center, Vector2.zero, Game.I.Screen.Size);
        CreateHeader(title, -80f, new Vector2(-210f, -80f));
        CornerButton("icon_back", new Vector2(-80f, -80f), 112f);
        Finish();
    }

    void CreateRoot(string title, Color background, Action onCover)
    {
        root = Ui.Rect(title, Game.I.Screen.Frame);
        Ui.Place(root, Ui.Center, Ui.Center, Vector2.zero, Vector2.zero);
        var image = Ui.Image("Cover", root, "white", background);
        image.raycastTarget = true;
        if (onCover != null) Ui.Clickable(image, onCover);
        cover = image.rectTransform;
    }

    void CreateHeader(string title, float y, Vector2 goldRight)
    {
        var ribbon = Ui.Image("Title", Panel, "ui_panel", new Color(1f, 0.72f, 0.8f));
        Ui.Place(ribbon.rectTransform, new Vector2(0.5f, 1f), Ui.Center, new Vector2(0f, y), new Vector2(360f, 104f));
        var text = Ui.Text("Text", ribbon.transform, 54, TextAnchor.MiddleCenter, Art.Outline);
        text.text = title;
        Ui.Place(text.rectTransform, Ui.Center, Ui.Center, Vector2.zero, new Vector2(300f, 60f));

        goldText = Ui.Text("Gold", Panel, 42, TextAnchor.MiddleRight, Art.Outline);
        Ui.Place(goldText.rectTransform, Vector2.one, new Vector2(1f, 0.5f), goldRight, new Vector2(180f, 50f));
        var coin = Ui.Image("Coin", Panel, "coin", Color.white);
        Ui.Place(coin.rectTransform, Vector2.one, Ui.Center, goldRight + new Vector2(-190f, 0f), new Vector2(60f, 60f));
    }

    void CornerButton(string icon, Vector2 position, float size)
    {
        var button = Ui.Image("Close", Panel, icon, Color.white);
        Ui.Place(button.rectTransform, Vector2.one, Ui.Center, position, new Vector2(size, size));
        Ui.Clickable(button, Close);
    }

    void Finish()
    {
        Game.I.Screen.Changed += Layout;
        Layout();
        root.gameObject.SetActive(false);
    }

    void Layout()
    {
        cover.sizeDelta = Game.I.Screen.Size;
        if (fullScreen) Panel.sizeDelta = Game.I.Screen.Size;
    }

    public void Open()
    {
        if (Current != null) Current.Close();
        Game.I.Crops.Close();
        Game.I.Info.Close();
        if (Game.I.Placer.Active) Game.I.Placer.End();
        Current = this;
        openTime = 0f;
        root.gameObject.SetActive(true);
        OnOpen();
        Refresh();
    }

    public void Close()
    {
        if (!IsOpen) return;
        Current = null;
        root.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (Current == this) Current = null; // 정적 변수라 게임을 다시 시작해도 남아 있지 않도록
    }

    protected virtual void OnOpen() { }

    /// 열려 있는 동안 매 프레임 내용 갱신
    protected virtual void Refresh() => goldText.text = Game.I.State.Gold.ToString("N0");

    void Update()
    {
        if (!IsOpen) return;
        Refresh();
        openTime += Time.deltaTime;
        if (!fullScreen) Panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, Ease.OutBack(Mathf.Min(1f, openTime * 5f)));
    }
}
