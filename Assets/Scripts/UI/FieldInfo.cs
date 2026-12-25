using UnityEngine;
using UnityEngine.UI;

/// 자라고 있는 밭을 누르면 뜨는 작은 정보창: 작물 이름, 남은 시간, [작물 변경]
public class FieldInfo : MonoBehaviour
{
    static readonly Vector2 Size = new Vector2(440f, 270f);

    RectTransform root;
    Image icon;
    Text nameText, timeText;
    UiBar bar;
    Field field;

    public void Init()
    {
        var panel = Ui.Image("Field Info", Game.I.Screen.Frame, "ui_panel", Art.Cream);
        panel.raycastTarget = true;
        root = panel.rectTransform;
        Ui.Place(root, Ui.Center, Ui.Center, Vector2.zero, Size);

        var topLeft = new Vector2(0f, 1f);
        var left = new Vector2(0f, 0.5f);
        icon = Ui.Image("Icon", root, "sprout", Color.white);
        icon.preserveAspect = true;
        Ui.Place(icon.rectTransform, topLeft, Ui.Center, new Vector2(80f, -80f), new Vector2(104f, 104f));
        nameText = Ui.Text("Name", root, 42, TextAnchor.MiddleLeft, Art.Outline);
        Ui.Place(nameText.rectTransform, topLeft, left, new Vector2(148f, -44f), new Vector2(230f, 50f));
        timeText = Ui.Text("Time", root, 32, TextAnchor.MiddleLeft, Art.Outline);
        Ui.Place(timeText.rectTransform, topLeft, left, new Vector2(148f, -88f), new Vector2(260f, 40f));
        bar = new UiBar("Bar", root, new Color(0.62f, 0.9f, 0.5f));
        Ui.Place(bar.Root, topLeft, left, new Vector2(148f, -126f), new Vector2(256f, 28f));

        var change = Ui.TextButton("작물 변경", root, new Color(1f, 0.86f, 0.55f), 38, OnChange, out _);
        Ui.Place(change.rectTransform, new Vector2(0.5f, 0f), Ui.Center, new Vector2(0f, 62f), new Vector2(340f, 86f));
        Ui.CloseButton(root, Close);
        root.gameObject.SetActive(false);
    }

    public void Show(Field target)
    {
        field = target;
        root.gameObject.SetActive(true);
        Update();
    }

    public void Close()
    {
        field = null;
        root.gameObject.SetActive(false);
    }

    public bool Over(Vector2 pixel) => Ui.Contains(root, pixel);

    void OnChange()
    {
        var target = field;
        Close();
        if (target != null) Game.I.Seeds.OpenChange(target);
    }

    void Update()
    {
        if (field == null) return;
        if (field.Crop == null) { Close(); return; }

        icon.sprite = Art.Get(field.Crop.sprite);
        nameText.text = field.Crop.name;
        timeText.text = field.Ready ? "수확할 수 있어요!" : $"수확까지 {CropData.TimeText(field.SecondsLeft)}";
        bar.Set(field.Growth);

        // 밭 바로 위에 띄우되 화면(위·아래 UI) 밖으로 나가지 않게
        var screen = Game.I.Screen;
        var p = screen.WorldToUi(field.transform.position) + new Vector2(0f, Size.y / 2f + 95f * screen.Zoom);
        float maxX = screen.Size.x / 2f - Size.x / 2f - 30f;
        float maxY = screen.Size.y / 2f - Hud.TopBarHeight - Hud.Gap * 2f - Size.y / 2f - 20f;
        float minY = -screen.Size.y / 2f + Hud.BottomHeight + Hud.Gap * 2f + Size.y / 2f;
        root.anchoredPosition = new Vector2(Mathf.Clamp(p.x, -maxX, maxX), Mathf.Clamp(p.y, minY, maxY));
    }
}
